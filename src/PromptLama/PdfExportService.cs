using System.Text;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace PromptLama;

/// <summary>
/// Minimalny, przenośny renderer Markdown → PDF (PDFsharp, fonty Space Mono z zasobów aplikacji).
/// Obsługuje nagłówki, akapity, listy, cytaty i bloki kodu z zawijaniem wierszy.
/// </summary>
internal static class PdfExportService
{
    private sealed class SpaceMonoResolver : IFontResolver
    {
        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
            new(isBold ? "SpaceMono#Bold" : "SpaceMono#Regular");

        public byte[]? GetFont(string faceName)
        {
            var file = faceName.EndsWith("#Bold", StringComparison.Ordinal) ? "SpaceMono-Bold.ttf" : "SpaceMono-Regular.ttf";
            var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", file);
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
    }

    public static void ExportMarkdownToPdf(string markdown, string outputPath)
    {
        if (GlobalFontSettings.FontResolver is null)
            GlobalFontSettings.FontResolver = new SpaceMonoResolver();

        using var document = new PdfDocument();
        document.Info.Title = "PromptLama";
        document.Info.Creator = "PromptLama";
        var fontRegular = new XFont("SpaceMono", 10);
        var fontBold = new XFont("SpaceMono", 10, XFontStyleEx.Bold);
        var fontHeading1 = new XFont("SpaceMono", 17, XFontStyleEx.Bold);
        var fontHeading2 = new XFont("SpaceMono", 13, XFontStyleEx.Bold);
        var fontCode = new XFont("SpaceMono", 8);
        const double margin = 48;
        var pageWidthUnit = XUnit.FromMillimeter(210);
        var pageHeightUnit = XUnit.FromMillimeter(297);
        var pageWidth = pageWidthUnit.Point;
        var pageHeight = pageHeightUnit.Point;
        var contentWidth = pageWidth - margin * 2;
        var y = margin;
        PdfPage page = document.AddPage();
        page.Width = pageWidthUnit;
        page.Height = pageHeightUnit;
        XGraphics? gfx = XGraphics.FromPdfPage(page);
        var lineHeight = fontRegular.GetHeight() + 3;

        void NewPage()
        {
            gfx?.Dispose();
            page = document.AddPage();
            page.Width = pageWidthUnit;
            page.Height = pageHeightUnit;
            gfx = XGraphics.FromPdfPage(page);
            y = margin;
        }

        void EnsureSpace(double needed)
        {
            if (y + needed > pageHeight - margin) NewPage();
        }

        void DrawWrapped(string text, XFont font, double indent = 0, bool code = false)
        {
            if (string.IsNullOrWhiteSpace(text)) { y += lineHeight * 0.55; return; }
            var maxWidth = contentWidth - indent;
            var line = new StringBuilder();
            foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var candidate = line.Length == 0 ? word : $"{line} {word}";
                if (gfx!.MeasureString(candidate, font).Width > maxWidth && line.Length > 0)
                {
                    EnsureSpace(lineHeight);
                    gfx.DrawString(line.ToString(), font, XBrushes.Black, margin + indent, y, XStringFormats.TopLeft);
                    y += code ? lineHeight * 0.9 : lineHeight;
                    line.Clear().Append(word);
                }
                else line.Clear().Append(candidate);
            }
            if (line.Length > 0)
            {
                EnsureSpace(lineHeight);
                gfx!.DrawString(line.ToString(), font, XBrushes.Black, margin + indent, y, XStringFormats.TopLeft);
                y += code ? lineHeight * 0.9 : lineHeight;
            }
        }

        var inCode = false;
        foreach (var raw in markdown.Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inCode = !inCode;
                y += 4;
                continue;
            }
            if (inCode)
            {
                DrawWrapped(line, fontCode, 14, code: true);
                continue;
            }
            if (string.IsNullOrWhiteSpace(line)) { y += lineHeight * 0.55; continue; }
            if (line.StartsWith("### ", StringComparison.Ordinal)) { DrawWrapped(StripMarkdown(line[4..]), fontBold); }
            else if (line.StartsWith("## ", StringComparison.Ordinal)) { y += 5; DrawWrapped(StripMarkdown(line[3..]), fontHeading2); y += 3; }
            else if (line.StartsWith("# ", StringComparison.Ordinal)) { DrawWrapped(StripMarkdown(line[2..]), fontHeading1); y += 6; }
            else if (line.StartsWith("> ", StringComparison.Ordinal)) { DrawWrapped(StripMarkdown(line[2..]), fontRegular, 18); }
            else if (line.Trim() == "---") { EnsureSpace(12); gfx!.DrawLine(XPens.LightGray, margin, y + 4, pageWidth - margin, y + 4); y += 12; }
            else if (line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal))
                DrawWrapped("• " + StripMarkdown(line[2..]), fontRegular, 12);
            else DrawWrapped(StripMarkdown(line), fontRegular);
        }
        gfx?.Dispose();
        document.Save(outputPath);
    }

    private static string StripMarkdown(string value)
    {
        var text = value.Replace("**", string.Empty).Replace("__", string.Empty).Replace("`", string.Empty);
        text = text.Replace("*", string.Empty).Replace("_", " ");
        // Usuń proste linki [opis](url) -> opis (url).
        text = System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\]]+)\]\(([^)]+)\)", "$1 ($2)");
        return text.Trim();
    }
}
