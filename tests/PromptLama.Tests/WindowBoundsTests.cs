using Avalonia;
using PromptLama;
using Xunit;

namespace PromptLama.Tests;

public class WindowBoundsTests
{
    [Fact]
    public void SurfaceGo2_150Percent_ClampsOversizedWindow()
    {
        // 1920x1280 px @150% => 1280x853 DIP; work area ~1280x800 DIP.
        var workArea = new PixelRect(0, 0, 1920, 1200);
        var result = WindowBounds.FitToWorkArea(1440, 920, 900, 600, workArea, 1.5);

        Assert.True(result.Width <= 1280);
        Assert.True(result.Height <= 800);
        Assert.True(result.Position.X >= 0);
        Assert.True(result.Position.Y >= 0);
        Assert.True(result.Position.X + result.Width * 1.5 <= workArea.Width + 1);
        Assert.True(result.Position.Y + result.Height * 1.5 <= workArea.Height + 1);
    }

    [Fact]
    public void LargeScreen_KeepsDesiredSize()
    {
        var workArea = new PixelRect(0, 0, 1920, 1040);
        var result = WindowBounds.FitToWorkArea(1440, 920, 900, 600, workArea, 1.0);
        Assert.Equal(1440, result.Width);
        Assert.Equal(920, result.Height);
    }

    [Fact]
    public void SavedOversizedSize_IsClamped()
    {
        var workArea = new PixelRect(0, 0, 1280, 800);
        var result = WindowBounds.FitToWorkArea(1600, 1000, 900, 600, workArea, 1.0);
        Assert.True(result.Width < 1280);
        Assert.True(result.Height < 800);
    }

    [Fact]
    public void SmallerScreen_OverridesMinimumSize()
    {
        var workArea = new PixelRect(0, 0, 800, 600);
        var result = WindowBounds.FitToWorkArea(1440, 920, 900, 600, workArea, 1.0);
        Assert.True(result.Width <= 800);
        Assert.True(result.Height <= 600);
    }

    [Fact]
    public void CenteredInWorkArea()
    {
        var workArea = new PixelRect(100, 50, 1280, 800);
        var result = WindowBounds.FitToWorkArea(800, 600, 400, 300, workArea, 1.0);
        Assert.Equal(340, result.Position.X);
        Assert.Equal(150, result.Position.Y);
    }
}
