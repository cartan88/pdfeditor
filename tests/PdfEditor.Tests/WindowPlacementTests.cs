using System.Windows;
using PdfEditor.Controls;

namespace PdfEditor.Tests;

/// <summary>Keeping the main window (and its title bar) inside the screen's usable area.</summary>
public class WindowPlacementTests
{
    [Fact]
    public void TooTallForALaptopScreenIsShrunkAndMovedDown()
    {
        // Reported: 1280×900 centred on a 1440×900 screen whose taskbar leaves 852 px put the title bar 24 px above the top.
        var work = new Rect(0, 0, 1440, 852);
        var centred = new Rect((1440 - 1280) / 2.0, (852 - 900) / 2.0, 1280, 900);
        Assert.Equal(new Rect(80, 0, 1280, 852), WindowPlacement.Fit(centred, work));
    }

    [Fact]
    public void AWindowThatFitsIsLeftAlone()
    {
        var work = new Rect(0, 0, 1920, 1032);
        var window = new Rect(320, 66, 1280, 900);
        Assert.Equal(window, WindowPlacement.Fit(window, work));
    }

    [Fact]
    public void AWindowPartlyOffScreenIsMovedBackOn()
    {
        var work = new Rect(0, 0, 1920, 1032);
        Assert.Equal(new Rect(640, 132, 1280, 900), WindowPlacement.Fit(new Rect(900, 400, 1280, 900), work)); // off the right and bottom
        Assert.Equal(new Rect(0, 0, 1280, 900), WindowPlacement.Fit(new Rect(-200, -50, 1280, 900), work));  // off the left and top
    }

    [Fact]
    public void WorksOnASecondMonitorAndAPortraitScreen()
    {
        // A portrait monitor to the right of the main one: narrower than the window, with the taskbar at the bottom.
        var portrait = new Rect(1920, 0, 1080, 1872);
        Assert.Equal(new Rect(1920, 486, 1080, 900), WindowPlacement.Fit(new Rect(1820, 486, 1280, 900), portrait));
        // A monitor above the main one has negative coordinates.
        var above = new Rect(0, -1080, 1920, 1032);
        Assert.Equal(new Rect(320, -1014, 1280, 900), WindowPlacement.Fit(new Rect(320, -1014, 1280, 900), above));
    }
}
