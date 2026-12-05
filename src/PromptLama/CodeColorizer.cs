using System.Text.RegularExpressions;
using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;

namespace PromptLama;

internal sealed class CodeColorizer : DocumentColorizingTransformer
{
    private static readonly Regex Tokens = new(
        "(?<comment>//.*|/\\*.*?\\*/|<!--.*?-->)|(?<text>\"(?:\\\\.|[^\"\\\\])*\"|'(?:\\\\.|[^'\\\\])*'|`[^`]*`)|(?<number>\\b\\d+(?:\\.\\d+)?\\b)|(?<keyword>\\b(?:using|namespace|class|public|private|protected|static|void|async|await|return|new|var|string|int|bool|true|false|null|if|else|for|foreach|while|try|catch|throw|const|let|function|import|from|def|print|select|where|insert|update|delete|create|div|span|body|color|background|display|margin|padding)\\b)",
        RegexOptions.Compiled, TimeSpan.FromMilliseconds(100));

    protected override void ColorizeLine(DocumentLine line)
    {
        try
        {
            foreach (Match match in Tokens.Matches(CurrentContext.Document.GetText(line)))
            {
                var color = match.Groups["comment"].Success ? "#779E82"
                    : match.Groups["text"].Success ? "#DC997E"
                    : match.Groups["number"].Success ? "#B79FE6" : "#79BED3";
                ChangeLinePart(line.Offset + match.Index, line.Offset + match.Index + match.Length,
                    element => element.TextRunProperties.SetForegroundBrush(Brush.Parse(color)));
            }
        }
        catch (RegexMatchTimeoutException) { /* Very long generated lines remain readable without highlighting. */ }
    }
}

