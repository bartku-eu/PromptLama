using Avalonia;

namespace PromptLama;

/// <summary>
/// Wylicza rozmiar i pozycję okna w DIP tak, aby zmieściło się w obszarze roboczym
/// aktualnego ekranu (z uwzględnieniem skalowania DPI, np. 150% na Surface Go 2).
/// </summary>
internal static class WindowBounds
{
    public const double ScreenMarginDip = 8;

    public static (double Width, double Height, PixelPoint Position) FitToWorkArea(
        double desiredWidth,
        double desiredHeight,
        double minWidth,
        double minHeight,
        PixelRect workingArea,
        double scaling)
    {
        if (scaling <= 0) scaling = 1;
        if (workingArea.Width <= 0 || workingArea.Height <= 0)
            return (Math.Max(desiredWidth, minWidth), Math.Max(desiredHeight, minHeight), default);

        var workDipWidth = workingArea.Width / scaling;
        var workDipHeight = workingArea.Height / scaling;
        var margin = Math.Min(ScreenMarginDip, Math.Min(workDipWidth, workDipHeight) / 8);
        var maxWidth = Math.Max(1, workDipWidth - margin * 2);
        var maxHeight = Math.Max(1, workDipHeight - margin * 2);
        var effectiveMinWidth = Math.Min(Math.Max(1, minWidth), maxWidth);
        var effectiveMinHeight = Math.Min(Math.Max(1, minHeight), maxHeight);

        var width = Math.Clamp(desiredWidth > 0 ? desiredWidth : effectiveMinWidth, effectiveMinWidth, maxWidth);
        var height = Math.Clamp(desiredHeight > 0 ? desiredHeight : effectiveMinHeight, effectiveMinHeight, maxHeight);

        var pixelWidth = (int)Math.Round(width * scaling);
        var pixelHeight = (int)Math.Round(height * scaling);
        var x = workingArea.X + Math.Max(0, (workingArea.Width - pixelWidth) / 2);
        var y = workingArea.Y + Math.Max(0, (workingArea.Height - pixelHeight) / 2);

        return (width, height, new PixelPoint(x, y));
    }
}
