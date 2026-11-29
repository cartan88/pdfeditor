using Microsoft.Win32;
using PdfEditor.Services;

namespace PdfEditor.Tests;

/// <summary>
/// The installed app's Open with entry. Everything is written under a throwaway key in HKCU\Software\PdfEditor.Tests,
/// deleted afterwards; the user's real file associations are never touched, and Explorer isn't notified.
/// </summary>
public sealed class OpenWithRegistrationTests : IDisposable
{
    private const string Exe = @"C:\Users\someone\AppData\Local\PdfEditorApp\current\PdfEditor.exe";
    private readonly string _scratch = $@"Software\PdfEditor.Tests\{Guid.NewGuid():N}";
    private string Classes => _scratch + @"\Classes";
    private OpenWithRegistration Registration => new(Registry.CurrentUser, Classes, notifyShell: false);

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_scratch, throwOnMissingSubKey: false);
        using var parent = Registry.CurrentUser.OpenSubKey(@"Software\PdfEditor.Tests");
        if (parent is { SubKeyCount: 0, ValueCount: 0 })
        {
            parent.Dispose();
            Registry.CurrentUser.DeleteSubKey(@"Software\PdfEditor.Tests", throwOnMissingSubKey: false);
        }
    }

    private object? Value(string key, string name = "")
    {
        using var k = Registry.CurrentUser.OpenSubKey($@"{Classes}\{key}");
        return k?.GetValue(name);
    }

    private bool HasValue(string key, string name)
    {
        using var k = Registry.CurrentUser.OpenSubKey($@"{Classes}\{key}");
        return k?.GetValueNames().Contains(name) == true;
    }

    [Fact]
    public void RegistersAnOpenWithEntryForPdfs()
    {
        Registration.Register(Exe);

        Assert.Equal($"\"{Exe}\" \"%1\"", Registration.RegisteredCommand());
        Assert.True(HasValue(@".pdf\OpenWithProgids", OpenWithRegistration.ProgId)); // listed under Open with for .pdf
        Assert.Equal("PDF Editor", Value($@"{OpenWithRegistration.ProgId}\Application", "ApplicationName"));
        Assert.Equal($"\"{Exe}\",0", Value($@"{OpenWithRegistration.ProgId}\DefaultIcon"));
        Assert.Null(Value(@".pdf")); // the default app for .pdf is left alone
    }

    [Fact]
    public void RepointsTheGenericPdfEditorExeEntryAtTheInstalledCopy()
    {
        // Reported: Open with › PdfEditor.exe ran a portable build in the project folder, which can't update itself.
        using (var cmd = Registry.CurrentUser.CreateSubKey($@"{Classes}\Applications\PdfEditor.exe\shell\open\command"))
            cmd.SetValue("", "\"C:\\Misc\\PDF Editor\\publish-standalone\\PdfEditor.exe\" \"%1\"");

        Registration.Register(Exe);

        Assert.Equal($"\"{Exe}\" \"%1\"", Value(@"Applications\PdfEditor.exe\shell\open\command"));
        Assert.Equal("PDF Editor", Value(@"Applications\PdfEditor.exe", "FriendlyAppName"));
        Assert.True(HasValue(@"Applications\PdfEditor.exe\SupportedTypes", ".pdf"));
    }

    [Fact]
    public void RegisteringAgainOnUpdateIsHarmless()
    {
        Registration.Register(Exe);
        Registration.Register(Exe);
        Assert.Equal($"\"{Exe}\" \"%1\"", Registration.RegisteredCommand());
        using var progIds = Registry.CurrentUser.OpenSubKey($@"{Classes}\.pdf\OpenWithProgids")!;
        Assert.Single(progIds.GetValueNames(), n => n == OpenWithRegistration.ProgId);
    }

    [Fact]
    public void UninstallingRemovesOnlyItsOwnEntries()
    {
        using (var other = Registry.CurrentUser.CreateSubKey($@"{Classes}\.pdf\OpenWithProgids"))
            other.SetValue("Acrobat.Document.DC", Array.Empty<byte>(), RegistryValueKind.None);
        Registration.Register(Exe);

        Registration.Unregister(Exe);

        Assert.Null(Registration.RegisteredCommand());
        Assert.False(HasValue(@".pdf\OpenWithProgids", OpenWithRegistration.ProgId));
        Assert.True(HasValue(@".pdf\OpenWithProgids", "Acrobat.Document.DC")); // other apps' entries stay
        Assert.Null(Value(@"Applications\PdfEditor.exe\shell\open\command"));
    }

    [Fact]
    public void UninstallingLeavesAGenericEntryThatPointsElsewhere()
    {
        Registration.Register(Exe);
        const string other = "\"D:\\Tools\\PdfEditor.exe\" \"%1\""; // the user chose another copy since
        using (var cmd = Registry.CurrentUser.CreateSubKey($@"{Classes}\Applications\PdfEditor.exe\shell\open\command"))
            cmd.SetValue("", other);

        Registration.Unregister(Exe);

        Assert.Equal(other, Value(@"Applications\PdfEditor.exe\shell\open\command"));
    }
}
