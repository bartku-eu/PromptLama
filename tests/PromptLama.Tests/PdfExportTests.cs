using PromptLama;
using Xunit;

namespace PromptLama.Tests;

public class PdfExportTests
{
    [Fact]
    public void ExportMarkdownToPdf_CreatesPdfFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"promptlama-pdf-{Guid.NewGuid():N}.pdf");
        try
        {
            PdfExportService.ExportMarkdownToPdf("# Test\n\nTo jest **test** z polskimi znakami: ąćęłńóśźż.\n\n- punkt 1\n- punkt 2\n\n```csharp\nvar x = 1;\n```", path);
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 500);
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
