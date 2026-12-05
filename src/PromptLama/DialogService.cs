using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Layout;
using Avalonia.Media;

namespace PromptLama;

internal static class DialogService
{
    public static async Task ShowAsync(Window owner, string message, string title)
        => await OpenAsync(owner, title, message, false);

    public static Task<bool> ConfirmAsync(Window owner, string message, string title)
        => OpenAsync(owner, title, message, true);

    private static Task<bool> OpenAsync(Window owner, string title, string message, bool confirm)
    {
        var dialog = CreateWindow(title, out var body);
        var content = new StackPanel { Spacing = 20, Margin = new Thickness(24) };
        content.Children.Add(new TextBlock { Text = title, FontSize = 20, FontWeight = FontWeight.Bold, Foreground = ThemeManager.BrushFor("#1B1B16"), TextWrapping = TextWrapping.Wrap });
        content.Children.Add(new SelectableTextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Foreground = ThemeManager.BrushFor("#5A5A4E"), MaxHeight = 320 });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 10 };
        if (confirm)
        {
            var cancel = new Button { Content = "Anuluj", IsCancel = true };
            cancel.Click += (_, _) => dialog.Close(false);
            buttons.Children.Add(cancel);
        }
        var accept = new Button { Content = confirm ? "Usuń" : "OK", IsDefault = true };
        accept.Classes.Add("primary");
        accept.Click += (_, _) => dialog.Close(true);
        buttons.Children.Add(accept);
        content.Children.Add(buttons);
        body.Children.Add(content);
        return dialog.ShowDialog<bool>(owner);
    }

    public static async Task<string?> PromptAsync(Window owner, string title, string value)
    {
        var dialog = CreateWindow(title, out var body);
        var input = new TextBox { Text = value, MaxLength = 120 };
        var panel = new StackPanel { Margin = new Thickness(24), Spacing = 16 };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 20, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(input);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 10 };
        var cancel = new Button { Content = "Anuluj", IsCancel = true };
        cancel.Click += (_, _) => dialog.Close(null);
        var save = new Button { Content = "Zapisz", IsDefault = true };
        save.Classes.Add("primary");
        save.Click += (_, _) => dialog.Close(input.Text);
        buttons.Children.Add(cancel);
        buttons.Children.Add(save);
        panel.Children.Add(buttons);
        body.Children.Add(panel);
        dialog.Opened += (_, _) => { input.Focus(); input.SelectAll(); };
        return await dialog.ShowDialog<string?>(owner);
    }

    /// <summary>
    /// Tworzy okno dialogowe z własnym paskiem tytułu, spójnym z resztą aplikacji.
    /// Zawartość należy dodać do zwróconego panelu.
    /// </summary>
    private static Window CreateWindow(string title, out Panel body)
    {
        var dialog = new Window
        {
            Title = title,
            Icon = ThemeManager.WindowIcon,
            Width = 480,
            SizeToContent = SizeToContent.Height,
            MaxHeight = 620,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = ThemeManager.BrushFor("#FAFAF5"),
            ShowInTaskbar = false,
            WindowDecorations = WindowDecorations.BorderOnly,
            ExtendClientAreaToDecorationsHint = true,
            ExtendClientAreaTitleBarHeightHint = 32
        };
        dialog.Classes.Set("modern", ThemeManager.IsModern);
        dialog.Classes.Set("retro", !ThemeManager.IsModern);

        var host = new Panel();
        body = host;

        var titleBar = new Grid
        {
            Height = 38,
            Margin = dialog.WindowDecorationMargin,
            ColumnDefinitions = new ColumnDefinitions("*,Auto")
        };

        var dragArea = new Border { Background = Brushes.Transparent };
        WindowDecorationProperties.SetElementRole(dragArea, Avalonia.Input.WindowDecorationsElementRole.TitleBar);
        titleBar.Children.Add(dragArea);

        var brand = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16, 0, 0, 0),
            Spacing = 0,
            IsHitTestVisible = false
        };
        brand.Children.Add(new TextBlock { Text = "Prompt", FontSize = 15, FontWeight = FontWeight.Bold, Foreground = ThemeManager.BrushFor("#1B1B16"), VerticalAlignment = VerticalAlignment.Center });
        brand.Children.Add(new TextBlock { Text = "Lama", FontSize = 15, FontWeight = FontWeight.Bold, Foreground = ThemeManager.BrushFor("#7CB342"), VerticalAlignment = VerticalAlignment.Center });
        titleBar.Children.Add(brand);

        var close = new Button { Content = "✕", Width = 34, Height = 26, Padding = new Thickness(0), FontSize = 13, Margin = new Thickness(0, 0, 8, 0) };
        close.Classes.Add("caption");
        close.Click += (_, _) => dialog.Close(false);
        ToolTip.SetTip(close, "Zamknij");
        Grid.SetColumn(close, 1);
        titleBar.Children.Add(close);

        var layout = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        layout.Children.Add(titleBar);
        Grid.SetRow(host, 1);
        layout.Children.Add(host);
        dialog.Content = layout;

        return dialog;
    }
}
