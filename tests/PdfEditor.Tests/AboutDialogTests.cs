using System.Windows.Controls;
using PdfEditor.Dialogs;
using PdfEditor.Services;
using PdfEditor.Tests.Infrastructure;

namespace PdfEditor.Tests;

/// <summary>The About dialog, built without being shown.</summary>
public class AboutDialogTests
{
    private static string Text(AboutDialog dlg, string name) => ((TextBlock)dlg.FindName(name)).Text;
    private static string Button(AboutDialog dlg, string name) => (string)((Button)dlg.FindName(name)).Content;

    [Fact]
    public Task ShowsTheVersionAndComponents() => Ui.Run(() =>
    {
        var dlg = new AboutDialog(installed: true, autoCheck: true, readyVersion: null);
        Assert.Equal($"Version {AppUpdater.CurrentVersion}", Text(dlg, "VersionText"));
        Assert.Matches(@"^\d+\.\d+\.\d+$", AppUpdater.CurrentVersion); // PdfEditor's own version, not the test runner's
        Assert.StartsWith("PDFsharp 6.", Text(dlg, "PdfSharpText"));
        Assert.StartsWith("Velopack ", Text(dlg, "VelopackText"));
        Assert.NotNull(((System.Windows.Controls.Image)dlg.FindName("AppIcon")).Source);

        var details = dlg.DetailsText();
        Assert.Contains($"PDF Editor {AppUpdater.CurrentVersion} (installed)", details);
        Assert.Contains("Windows", details);
        Assert.Contains(".NET", details);
    });

    [Theory]
    [InlineData(true, true, null, "Updates are automatic", "Check now", AboutDialog.Action.CheckForUpdates)]
    [InlineData(true, true, "9.9.9", "Version 9.9.9 is ready", "Restart now", AboutDialog.Action.RestartToUpdate)]
    [InlineData(true, false, null, "Automatic update checks are off", "Check now", AboutDialog.Action.CheckForUpdates)]
    [InlineData(false, true, null, "This copy doesn't update itself", "Get the installer", AboutDialog.Action.None)]
    public Task UpdateCardMatchesTheUpdateState(bool installed, bool autoCheck, string? ready, string title, string button, AboutDialog.Action action) => Ui.Run(() =>
    {
        var dlg = new AboutDialog(installed, autoCheck, ready);
        Assert.Equal(title, Text(dlg, "UpdateTitle"));
        Assert.Equal(button, Button(dlg, "UpdateAction"));
        Assert.Equal(action, (AboutDialog.Action)typeof(AboutDialog).GetField("_cardAction",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(dlg)!);
        Assert.Equal(AboutDialog.Action.None, dlg.RequestedAction); // nothing happens until a button is clicked
    });

    private static bool Enabled(AboutDialog dlg, string name) => ((System.Windows.UIElement)dlg.FindName(name)).IsEnabled;

    [Fact]
    public Task CheckNowShowsProgressAndTheResultInTheDialog() => Ui.Run(async () =>
    {
        // Reported: "Check now" seemed to do nothing. It closed the dialog and reported back only seconds later.
        var reply = new TaskCompletionSource<string?>();
        var dlg = new AboutDialog(installed: true, autoCheck: true, readyVersion: null) { CheckForUpdates = () => reply.Task };

        var check = dlg.CheckHereAsync();
        Assert.Equal("Checking…", Button(dlg, "UpdateAction"));
        Assert.False(Enabled(dlg, "UpdateAction"));

        reply.SetResult(null);
        await check;
        Assert.Equal("You have the latest version", Text(dlg, "UpdateTitle"));
        Assert.Equal("Check again", Button(dlg, "UpdateAction"));
        Assert.True(Enabled(dlg, "UpdateAction"));
        Assert.Equal(AboutDialog.Action.None, dlg.RequestedAction); // the dialog stays open
    });

    [Fact]
    public Task CheckNowOffersARestartWhenAnUpdateIsFound() => Ui.Run(async () =>
    {
        var dlg = new AboutDialog(installed: true, autoCheck: false, readyVersion: null) { CheckForUpdates = () => Task.FromResult<string?>("9.9.9") };
        await dlg.CheckHereAsync();
        Assert.Equal("Version 9.9.9 is ready", Text(dlg, "UpdateTitle"));
        Assert.Equal("Restart now", Button(dlg, "UpdateAction"));
    });

    [Fact]
    public Task CheckNowExplainsAFailedCheck() => Ui.Run(async () =>
    {
        var dlg = new AboutDialog(installed: true, autoCheck: true, readyVersion: null)
        {
            CheckForUpdates = () => Task.FromException<string?>(new System.Net.Http.HttpRequestException("No such host is known.")),
        };
        await dlg.CheckHereAsync();
        Assert.Equal("Couldn't check for updates", Text(dlg, "UpdateTitle"));
        Assert.Contains("No such host is known.", Text(dlg, "UpdateDetail"));
        Assert.Equal("Try again", Button(dlg, "UpdateAction"));
        Assert.True(Enabled(dlg, "UpdateAction"));
    });
}
