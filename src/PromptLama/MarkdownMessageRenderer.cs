using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Markdig;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MarkdownBlock = Markdig.Syntax.Block;
using MarkdownTable = Markdig.Extensions.Tables.Table;
using MarkdownTableRow = Markdig.Extensions.Tables.TableRow;
using Inline = Avalonia.Controls.Documents.Inline;

namespace PromptLama;

internal sealed class MarkdownMessageRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables().UseEmphasisExtras(EmphasisExtraOptions.Strikethrough).UseAutoLinks().DisableHtml().Build();
    private readonly Func<string, string, Border> _createCodeBlock;
    private readonly IBrush _text, _heading, _line, _accent, _surface;

    private MarkdownMessageRenderer(bool privateMode, Func<string, string, Border> createCodeBlock)
    {
        _createCodeBlock = createCodeBlock;
        _text = ThemeManager.BrushFor("#2A2A24");
        _heading = ThemeManager.BrushFor("#1B1B16");
        _line = ThemeManager.BrushFor("#E4E2D8");
        _accent = ThemeManager.BrushFor("#5E8C2C");
        _surface = ThemeManager.BrushFor("#F3F2EA");
    }

    public static Control Create(string markdown, bool privateMode, Func<string, string, Border> createCodeBlock)
    {
        var renderer = new MarkdownMessageRenderer(privateMode, createCodeBlock);
        var stack = new StackPanel { Spacing = 3, HorizontalAlignment = HorizontalAlignment.Stretch };
        renderer.AddBlocks(stack, Markdown.Parse(markdown, Pipeline));
        return stack;
    }

    private void AddBlocks(StackPanel destination, ContainerBlock source)
    {
        // Keep consecutive prose in one selectable control so selections can cross paragraphs/headings/lists.
        SelectableTextBlock? prose = null;
        foreach (var block in source)
        {
            if (block is ListBlock complexList && HasComplexListContent(complexList))
            {
                prose = null;
                destination.Children.Add(RenderComplexList(complexList));
                continue;
            }
            if (block is HeadingBlock or ParagraphBlock or ListBlock)
            {
                if (prose is null)
                {
                    prose = NewText();
                    destination.Children.Add(prose);
                }
                else { prose.Inlines!.Add(new LineBreak()); prose.Inlines.Add(new LineBreak()); }
                AddProseBlock(prose.Inlines!, block);
                continue;
            }
            prose = null;
            switch (block)
            {
                case CodeBlock code:
                    var language = code is FencedCodeBlock fenced ? fenced.Info ?? string.Empty : string.Empty;
                    destination.Children.Add(_createCodeBlock(language, code.Lines.ToString().TrimEnd('\r', '\n')));
                    break;
                case QuoteBlock quote:
                    var quoted = new StackPanel();
                    AddBlocks(quoted, quote);
                    destination.Children.Add(new Border
                    {
                        BorderBrush = _line, BorderThickness = new Thickness(3, 0, 0, 0), Padding = new Thickness(13, 8, 9, 8),
                        Margin = new Thickness(0, 6, 0, 12), Background = _surface, Child = quoted
                    });
                    break;
                case ThematicBreakBlock:
                    destination.Children.Add(new Border { Background = _line, Height = 1, Margin = new Thickness(0, 12) });
                    break;
                case MarkdownTable table:
                    destination.Children.Add(RenderTable(table));
                    break;
                case ContainerBlock container:
                    AddBlocks(destination, container);
                    break;
                case LeafBlock leaf:
                    var text = NewText();
                    text.Text = leaf.Lines.ToString();
                    destination.Children.Add(text);
                    break;
            }
        }
    }

    private static bool HasComplexListContent(ContainerBlock container) => container.Any(block =>
        block is CodeBlock or QuoteBlock or MarkdownTable or ThematicBreakBlock ||
        block is ContainerBlock nested && HasComplexListContent(nested));

    private Control RenderComplexList(ListBlock list)
    {
        var result = new StackPanel { Spacing = 6, Margin = new Thickness(0, 2, 0, 10) };
        var number = int.TryParse(list.OrderedStart, out var start) ? Math.Max(1, start) : 1;
        foreach (var item in list.OfType<ListItemBlock>())
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            row.Children.Add(new SelectableTextBlock
            {
                Text = list.IsOrdered ? $"{number++}." : "•", Foreground = _text,
                FontSize = 14, Margin = new Thickness(2, 0, 9, 0), MinWidth = 12
            });
            var content = new StackPanel();
            AddBlocks(content, item);
            Grid.SetColumn(content, 1);
            row.Children.Add(content);
            result.Children.Add(row);
        }
        return result;
    }

    private SelectableTextBlock NewText() => new()
    {
        TextWrapping = TextWrapping.Wrap, Foreground = _text, FontSize = 14, LineHeight = 22,
        FontFamily = new FontFamily(ThemeManager.IsModern ? "Segoe UI" : "Cascadia Mono,Consolas,DejaVu Sans Mono,monospace"),
        HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 0, 0, 8), Inlines = new InlineCollection()
    };

    private void AddProseBlock(InlineCollection destination, MarkdownBlock block, int indent = 0)
    {
        switch (block)
        {
            case HeadingBlock heading:
                var span = new Span { FontSize = heading.Level switch { 1 => 24, 2 => 21, 3 => 18, 4 => 16, _ => 14 }, FontWeight = FontWeight.SemiBold, Foreground = _heading };
                AddInlines(span.Inlines, heading.Inline);
                destination.Add(span);
                break;
            case ParagraphBlock paragraph:
                AddInlines(destination, paragraph.Inline);
                break;
            case ListBlock list:
                var number = int.TryParse(list.OrderedStart, out var start) ? Math.Max(1, start) : 1;
                var first = true;
                foreach (var item in list.OfType<ListItemBlock>())
                {
                    if (!first) destination.Add(new LineBreak());
                    first = false;
                    destination.Add(new Run(new string(' ', indent * 3) + (list.IsOrdered ? $"{number++}. " : "• ")));
                    var firstPart = true;
                    foreach (var child in item)
                    {
                        if (!firstPart || child is ListBlock) destination.Add(new LineBreak());
                        AddProseBlock(destination, child, indent + 1);
                        firstPart = false;
                    }
                }
                break;
        }
    }

    private Control RenderTable(MarkdownTable table)
    {
        var grid = new Grid { Margin = new Thickness(0, 6, 0, 14) };
        var columnCount = table.ColumnDefinitions.Count;
        for (var c = 0; c < columnCount; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        var rowIndex = 0;
        foreach (var row in table.OfType<MarkdownTableRow>())
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var columnIndex = 0;
            foreach (var cell in row.OfType<Markdig.Extensions.Tables.TableCell>())
            {
                var cellContent = new StackPanel();
                AddBlocks(cellContent, cell);
                if (row.IsHeader)
                    foreach (var text in cellContent.Children.OfType<SelectableTextBlock>()) text.FontWeight = FontWeight.SemiBold;
                if (columnIndex < table.ColumnDefinitions.Count)
                    foreach (var text in cellContent.Children.OfType<SelectableTextBlock>())
                        text.TextAlignment = table.ColumnDefinitions[columnIndex].Alignment?.ToString() switch
                        { "Center" => TextAlignment.Center, "Right" => TextAlignment.Right, _ => TextAlignment.Left };
                var border = new Border { Child = cellContent, BorderBrush = _line, BorderThickness = new Thickness(0.5), Padding = new Thickness(8, 6), Background = row.IsHeader ? _surface : Brushes.Transparent };
                Grid.SetRow(border, rowIndex);
                Grid.SetColumn(border, columnIndex++);
                grid.Children.Add(border);
            }
            rowIndex++;
        }
        return grid;
    }

    private void AddInlines(InlineCollection destination, ContainerInline? source)
    {
        if (source is null) return;
        foreach (var inline in source)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    destination.Add(new Run(literal.Content.ToString()));
                    break;
                case EmphasisInline emphasis:
                    var span = new Span();
                    if (emphasis.DelimiterChar == '~') span.TextDecorations = TextDecorations.Strikethrough;
                    else
                    {
                        if (emphasis.DelimiterCount >= 2) span.FontWeight = FontWeight.Bold;
                        if (emphasis.DelimiterCount == 1 || emphasis.DelimiterCount >= 3) span.FontStyle = FontStyle.Italic;
                    }
                    AddInlines(span.Inlines, emphasis);
                    destination.Add(span);
                    break;
                case CodeInline code:
                    destination.Add(new Run(code.Content) { FontFamily = new FontFamily("Cascadia Code,Consolas,DejaVu Sans Mono,monospace"), FontSize = 12.5, Foreground = _accent, Background = _surface });
                    break;
                case LinkInline link:
                    var label = PlainInlineText(link);
                    AddLink(destination, string.IsNullOrWhiteSpace(label) ? link.Url ?? "Link" : (link.IsImage ? Loc.T("Markdown.ImagePrefix") : "") + label, link.GetDynamicUrl?.Invoke() ?? link.Url);
                    break;
                case AutolinkInline link:
                    AddLink(destination, link.Url, link.IsEmail ? "mailto:" + link.Url : link.Url);
                    break;
                case LineBreakInline lineBreak:
                    destination.Add(lineBreak.IsHard ? new LineBreak() : new Run(" "));
                    break;
                case HtmlEntityInline entity:
                    destination.Add(new Run(entity.Transcoded.ToString()));
                    break;
                case ContainerInline container:
                    AddInlines(destination, container);
                    break;
            }
        }
    }

    private void AddLink(InlineCollection destination, string label, string? address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https" or "mailto"))
        {
            destination.Add(new Run(label));
            return;
        }
        // Images are represented as links; model-supplied Markdown never fetches remote images automatically.
        var link = new HyperlinkButton { Content = label, NavigateUri = uri, Foreground = _accent, Padding = new Thickness(0), FontSize = 14 };
        ToolTip.SetTip(link, uri.AbsoluteUri);
        destination.Add(new InlineUIContainer(link));
    }

    private static string PlainInlineText(ContainerInline container)
        => string.Concat(container.Select(inline => inline switch
        {
            LiteralInline literal => literal.Content.ToString(), CodeInline code => code.Content,
            ContainerInline nested => PlainInlineText(nested), _ => string.Empty
        }));
}

