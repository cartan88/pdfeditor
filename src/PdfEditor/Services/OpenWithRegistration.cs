using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PdfEditor.Services;

/// <summary>
/// Lists the installed app as "PDF Editor" in Explorer's Open with menu for PDFs (per user, no admin rights).
/// It never changes the default PDF app. Installed copies register on install, on every update and at startup,
/// and unregister on uninstall, so Open with always runs the copy that updates itself
/// (%LOCALAPPDATA%\PdfEditorApp\current\PdfEditor.exe, a path that stays the same across versions).
/// </summary>
public sealed class OpenWithRegistration
{
    public const string ProgId = "PdfEditorApp.Pdf";
    private const string FriendlyName = "PDF Editor";

    private readonly RegistryKey _root;
    private readonly string _classes;
    private readonly bool _notifyShell;

    /// <param name="root">Registry hive (tests use a scratch key so real file associations are never touched).</param>
    /// <param name="classesPath">Path of the Classes key under <paramref name="root"/>.</param>
    public OpenWithRegistration(RegistryKey root, string classesPath, bool notifyShell)
    {
        _root = root;
        _classes = classesPath;
        _notifyShell = notifyShell;
    }

    /// <summary>The current user's real registration (HKCU\Software\Classes).</summary>
    public static OpenWithRegistration ForCurrentUser() => new(Registry.CurrentUser, @"Software\Classes", notifyShell: true);

    /// <summary>
    /// Adds (or refreshes) the Open with entry for <paramref name="exePath"/>. Also repoints the generic
    /// "PdfEditor.exe" application entry, which Explorer's recently-used Open with list resolves by file name; it
    /// may still point at a portable or development copy that can't update itself.
    /// </summary>
    public void Register(string exePath)
    {
        string command = $"\"{exePath}\" \"%1\"";
        string icon = $"\"{exePath}\",0";

        using (var progId = _root.CreateSubKey($@"{_classes}\{ProgId}"))
        {
            progId.SetValue("", "PDF Document");
            progId.SetValue("FriendlyTypeName", "PDF Document");
            using (var app = progId.CreateSubKey("Application")) app.SetValue("ApplicationName", FriendlyName);
            using (var di = progId.CreateSubKey("DefaultIcon")) di.SetValue("", icon);
            using (var cmd = progId.CreateSubKey(@"shell\open\command")) cmd.SetValue("", command);
        }
        using (var progIds = _root.CreateSubKey($@"{_classes}\.pdf\OpenWithProgids"))
            progIds.SetValue(ProgId, Array.Empty<byte>(), RegistryValueKind.None);

        using (var app = _root.CreateSubKey($@"{_classes}\Applications\PdfEditor.exe"))
        {
            app.SetValue("FriendlyAppName", FriendlyName);
            using (var types = app.CreateSubKey("SupportedTypes")) types.SetValue(".pdf", "");
            using (var di = app.CreateSubKey("DefaultIcon")) di.SetValue("", icon);
            using (var cmd = app.CreateSubKey(@"shell\open\command")) cmd.SetValue("", command);
        }
        NotifyShell();
    }

    /// <summary>Removes the entries added by <see cref="Register"/> for <paramref name="exePath"/>.</summary>
    public void Unregister(string exePath)
    {
        _root.DeleteSubKeyTree($@"{_classes}\{ProgId}", throwOnMissingSubKey: false);
        using (var progIds = _root.OpenSubKey($@"{_classes}\.pdf\OpenWithProgids", writable: true))
            progIds?.DeleteValue(ProgId, throwOnMissingValue: false);

        // Only remove the generic entry if it is still ours: the user may have pointed it at another copy since.
        string appKey = $@"{_classes}\Applications\PdfEditor.exe";
        string? command;
        using (var cmd = _root.OpenSubKey($@"{appKey}\shell\open\command")) command = cmd?.GetValue("") as string;
        if (command != null && command.Contains(exePath, StringComparison.OrdinalIgnoreCase))
            _root.DeleteSubKeyTree(appKey, throwOnMissingSubKey: false);
        NotifyShell();
    }

    /// <summary>The command Open with runs for "PDF Editor", or null if not registered.</summary>
    public string? RegisteredCommand()
    {
        using var cmd = _root.OpenSubKey($@"{_classes}\{ProgId}\shell\open\command");
        return cmd?.GetValue("") as string;
    }

    /// <summary>Registers this process's exe; failures are ignored (Open with is a convenience).</summary>
    public static void RegisterThisApp()
    {
        try
        {
            if (Environment.ProcessPath is { } exe) ForCurrentUser().Register(exe);
        }
        catch (Exception)
        {
            // e.g. a locked-down registry: the app works the same without the Open with entry
        }
    }

    public static void UnregisterThisApp()
    {
        try
        {
            if (Environment.ProcessPath is { } exe) ForCurrentUser().Unregister(exe);
        }
        catch (Exception)
        {
            // nothing more to do while uninstalling
        }
    }

    private void NotifyShell()
    {
        // Tell Explorer that file associations changed so the Open with menu updates without signing out.
        if (_notifyShell) SHChangeNotify(0x08000000 /* SHCNE_ASSOCCHANGED */, 0 /* SHCNF_IDLIST */, IntPtr.Zero, IntPtr.Zero);
    }

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int eventId, int flags, IntPtr item1, IntPtr item2);
}
