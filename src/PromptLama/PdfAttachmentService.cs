using System.Buffers.Binary;
using System.Diagnostics;
using Docnet.Core;
using Docnet.Core.Models;
using TesseractOCR;
using TesseractEngineMode = TesseractOCR.Enums.EngineMode;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace PromptLama;

internal static class PdfAttachmentService
{
    private static readonly SemaphoreSlim PdfLock = new(1, 1);

    public static async Task<string> ExtractPdfTextAsync(string path, CancellationToken cancellationToken)
    {
        // PDFium is a process-wide native engine. Keep PDF work serialized across concurrent chats.
        await PdfLock.WaitAsync(cancellationToken);
        try { return await Task.Run(() => ExtractPdfText(path, cancellationToken), cancellationToken); }
        finally { PdfLock.Release(); }
    }

    private static string ExtractPdfText(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var document = PdfDocument.Open(path);
        var pages = document.GetPages()
            .Select(page => ContentOrderTextExtractor.GetText(page))
            .ToList();
        var pagesNeedingOcr = pages
            .Select((text, index) => (text, index))
            .Where(page => page.text.Count(char.IsLetterOrDigit) < 25)
            .Select(page => page.index)
            .ToArray();
        if (pagesNeedingOcr.Length == 0)
            return string.Join(Environment.NewLine + Environment.NewLine, pages);

        using var renderDocument = DocLib.Instance.GetDocReader(path, new PageDimensions(1800, 2400));
        using var engine = OperatingSystem.IsWindows() ? new Engine(Path.Combine(AppContext.BaseDirectory, "tessdata"), TesseractOCR.Enums.Language.Polish, TesseractEngineMode.Default) : null;
        foreach (var pageIndex in pagesNeedingOcr)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var renderedPage = renderDocument.GetPageReader(pageIndex);
            var imageBytes = renderedPage.GetImage(RenderFlags.RenderAnnotations);
            var bitmapBytes = CreateBmp(imageBytes, renderedPage.GetPageWidth(), renderedPage.GetPageHeight());
            var recognizedText = engine is null
                ? RecognizeWithLinuxTesseractAsync(bitmapBytes, cancellationToken).GetAwaiter().GetResult()
                : RecognizeWithWindowsTesseract(engine, bitmapBytes);
            if (!string.IsNullOrWhiteSpace(recognizedText)) pages[pageIndex] = recognizedText;
        }

        return string.Join(Environment.NewLine + Environment.NewLine, pages);
    }

    private static byte[] CreateBmp(byte[] bgraPixels, int width, int height)
    {
        var pixelBytes = checked(width * height * 4);
        if (bgraPixels.Length < pixelBytes)
            throw new InvalidDataException("Nie udało się przygotować obrazu strony PDF do OCR.");

        var bmp = new byte[checked(54 + pixelBytes)];
        bmp[0] = (byte)'B';
        bmp[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(2, 4), bmp.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(10, 4), 54);
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(14, 4), 40);
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(18, 4), width);
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(22, 4), -height);
        BinaryPrimitives.WriteInt16LittleEndian(bmp.AsSpan(26, 2), 1);
        BinaryPrimitives.WriteInt16LittleEndian(bmp.AsSpan(28, 2), 32);
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(34, 4), pixelBytes);
        // PDF pages may have a transparent background. OCR requires it flattened
        // onto white; dropping alpha would turn the empty areas black.
        var gray = new byte[checked(width * height)];
        var histogram = new int[256];
        var pixel = 0;
        for (var offset = 0; offset < pixelBytes; offset += 4, pixel++)
        {
            var alpha = bgraPixels[offset + 3];
            var blue = (bgraPixels[offset + 0] * alpha + 255 * (255 - alpha) + 127) / 255;
            var green = (bgraPixels[offset + 1] * alpha + 255 * (255 - alpha) + 127) / 255;
            var red = (bgraPixels[offset + 2] * alpha + 255 * (255 - alpha) + 127) / 255;
            var luminance = (byte)((77 * red + 150 * green + 29 * blue) >> 8);
            gray[pixel] = luminance;
            histogram[luminance]++;
        }

        // Otsu: automatyczny próg binaryzacji poprawia czytelność skanów i pisma odręcznego.
        var total = gray.Length;
        long sum = 0;
        for (var i = 0; i < 256; i++) sum += (long)i * histogram[i];
        long sumB = 0;
        var weightB = 0;
        double maxBetween = 0;
        var threshold = 160;
        for (var i = 0; i < 256; i++)
        {
            weightB += histogram[i];
            if (weightB == 0) continue;
            var weightF = total - weightB;
            if (weightF == 0) break;
            sumB += (long)i * histogram[i];
            var meanB = sumB / (double)weightB;
            var meanF = (sum - sumB) / weightF;
            var between = weightB * (double)weightF * (meanB - meanF) * (meanB - meanF);
            if (between > maxBetween) { maxBetween = between; threshold = i; }
        }
        // Jeśli większość strony jest ciemna (jasny tekst na ciemnym tle), odwróć kolory.
        long dark = 0;
        for (var i = 0; i <= threshold; i++) dark += histogram[i];
        var invert = dark > total / 2;

        for (var index = 0; index < gray.Length; index++)
        {
            var value = gray[index] <= threshold ? 0 : 255;
            if (invert) value = 255 - value;
            var offset = 54 + index * 4;
            bmp[offset] = bmp[offset + 1] = bmp[offset + 2] = (byte)value;
            bmp[offset + 3] = 255;
        }
        return bmp;
    }


    private static string? RecognizeWithWindowsTesseract(Engine engine, byte[] bitmap)
    {
        using var image = TesseractOCR.Pix.Image.LoadFromMemory(bitmap);
        using var page = engine.Process(image);
        return page.Text?.Trim();
    }

    private static async Task<string> RecognizeWithLinuxTesseractAsync(byte[] bitmap, CancellationToken token)
    {
        var temporaryPath = Path.Combine(Path.GetTempPath(), $"promptly-ocr-{Guid.NewGuid():N}.bmp");
        try
        {
            await File.WriteAllBytesAsync(temporaryPath, bitmap, token);
            var start = new ProcessStartInfo("tesseract")
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
                CreateNoWindow = true
            };
            start.ArgumentList.Add(temporaryPath);
            start.ArgumentList.Add("stdout");
            start.ArgumentList.Add("-l");
            start.ArgumentList.Add("pol");
            start.Environment["TESSDATA_PREFIX"] = Path.Combine(AppContext.BaseDirectory, "tessdata");
            using var process = new Process { StartInfo = start };
            try { process.Start(); }
            catch (System.ComponentModel.Win32Exception exception)
            {
                throw new InvalidOperationException("OCR na Linuxie wymaga Tesseract. Debian: sudo apt install tesseract-ocr; Fedora: sudo dnf install tesseract.", exception);
            }
            var output = process.StandardOutput.ReadToEndAsync(token);
            var error = process.StandardError.ReadToEndAsync(token);
            try { await process.WaitForExitAsync(token); }
            catch (OperationCanceledException)
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { /* The OCR process may have just exited. */ }
                throw;
            }
            var text = await output;
            var details = await error;
            if (process.ExitCode != 0) throw new InvalidOperationException($"Tesseract nie odczytał strony PDF: {details.Trim()}");
            return text.Trim();
        }
        finally
        {
            try { File.Delete(temporaryPath); }
            catch (IOException) { }
        }
    }
}

