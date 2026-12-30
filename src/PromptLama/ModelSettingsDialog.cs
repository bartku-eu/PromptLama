using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Layout;
using Avalonia.Media;

namespace PromptLama;

internal static class ModelSettingsDialog
{
    public static async Task<GenerationOptions?> ShowAsync(Window owner, string modelName, GenerationOptions? current, GenerationOptions inherited)
    {
        var dialog = new Window
        {
            Title = Loc.T("ModelSettings.Title", modelName),
            Width = 460,
            SizeToContent = SizeToContent.Height,
            MaxHeight = 720,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = ThemeManager.BrushFor("#FAFAF5"),
            ShowInTaskbar = false,
            WindowDecorations = WindowDecorations.BorderOnly,
            ExtendClientAreaToDecorationsHint = true,
            ExtendClientAreaTitleBarHeightHint = 32,
            Icon = ThemeManager.WindowIcon
        };
        dialog.Classes.Set("modern", ThemeManager.IsModern);
        dialog.Classes.Set("retro", !ThemeManager.IsModern);
        dialog.Classes.Set("noir", ThemeManager.IsNoir);

        TextBox Field(object? value, string placeholder)
        {
            var box = new TextBox { Text = value is null ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty, PlaceholderText = placeholder };
            return box;
        }

        var ctx = Field(current?.NumCtx, Loc.T("ModelSettings.AutoField", inherited.NumCtx?.ToString() ?? "Ollama"));
        var temp = Field(current?.Temperature, Loc.T("ModelSettings.AutoField", inherited.Temperature?.ToString(CultureInfo.InvariantCulture) ?? "Ollama"));
        var topP = Field(current?.TopP, Loc.T("ModelSettings.AutoField", inherited.TopP?.ToString(CultureInfo.InvariantCulture) ?? "Ollama"));
        var topK = Field(current?.TopK, Loc.T("ModelSettings.AutoField", inherited.TopK?.ToString() ?? "Ollama"));
        var seed = Field(current?.Seed, Loc.T("ModelSettings.AutoField", inherited.Seed?.ToString() ?? "Ollama"));
        var repeat = Field(current?.RepeatPenalty, Loc.T("ModelSettings.AutoField", inherited.RepeatPenalty?.ToString(CultureInfo.InvariantCulture) ?? "Ollama"));
        var predict = Field(current?.NumPredict, Loc.T("ModelSettings.AutoField", inherited.NumPredict?.ToString() ?? "Ollama"));

        StackPanel Row(string label, Control field)
        {
            var panel = new StackPanel { Spacing = 4 };
            panel.Children.Add(new TextBlock { Text = label, FontSize = 12, Foreground = ThemeManager.BrushFor("#6F6F63") });
            panel.Children.Add(field);
            return panel;
        }

        var form = new StackPanel { Margin = new Thickness(24), Spacing = 12 };
        form.Children.Add(new TextBlock { Text = modelName, FontSize = 18, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap });
        form.Children.Add(new TextBlock
        {
            Text = Loc.T("ModelSettings.Intro"),
            FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = ThemeManager.BrushFor("#5A5A4E")
        });
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto"), ColumnSpacing = 12, RowSpacing = 10 };
        void Add(Control control, int row, int col) { Grid.SetRow(control, row); Grid.SetColumn(control, col); grid.Children.Add(control); }
        Add(Row(Loc.T("ModelSettings.NumCtx"), ctx), 0, 0); Add(Row(Loc.T("ModelSettings.Temperature"), temp), 0, 1);
        Add(Row("top_p", topP), 1, 0); Add(Row("top_k", topK), 1, 1);
        Add(Row("seed", seed), 2, 0); Add(Row("repeat_penalty", repeat), 2, 1);
        Add(Row(Loc.T("ModelSettings.NumPredict"), predict), 3, 0);
        form.Children.Add(grid);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var clear = new Button { Content = Loc.T("ModelSettings.ClearOverrides") };
        clear.Click += (_, _) => dialog.Close(new GenerationOptions());
        var cancel = new Button { Content = Loc.T("Common.Cancel"), IsCancel = true };
        cancel.Click += (_, _) => dialog.Close(null);
        var save = new Button { Content = Loc.T("Common.Save"), IsDefault = true };
        save.Classes.Add("primary");
        save.Click += (_, _) =>
        {
            if (!TryParseInt(ctx.Text, out var numCtx) || !TryParseDouble(temp.Text, out var temperature) ||
                !TryParseDouble(topP.Text, out var topProbability) || !TryParseInt(topK.Text, out var topKValue) ||
                !TryParseInt(seed.Text, out var seedValue) || !TryParseDouble(repeat.Text, out var repeatPenalty) ||
                !TryParseInt(predict.Text, out var numPredict))
            {
                return;
            }
            if (numCtx is <= 0 || topKValue is <= 0 || numPredict is <= 0)
            {
                ctx.BorderBrush = ThemeManager.BrushFor("#B04637");
                return;
            }
            dialog.Close(new GenerationOptions
            {
                NumCtx = numCtx, Temperature = temperature, TopP = topProbability, TopK = topKValue,
                Seed = seedValue, RepeatPenalty = repeatPenalty, NumPredict = numPredict
            });
        };
        buttons.Children.Add(clear);
        buttons.Children.Add(cancel);
        buttons.Children.Add(save);
        form.Children.Add(buttons);
        dialog.Content = form;
        dialog.Opened += (_, _) => ctx.Focus();
        return await dialog.ShowDialog<GenerationOptions?>(owner);
    }

    private static bool TryParseInt(string? text, out int? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)) { value = parsed; return true; }
        return false;
    }

    private static bool TryParseDouble(string? text, out double? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)) { value = parsed; return true; }
        return false;
    }
}
