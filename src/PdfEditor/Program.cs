using Velopack;

namespace PdfEditor;

/// <summary>Entry point. Velopack must run first: the installer and updater start the app with special arguments.</summary>
public static class Program
{
    [STAThread]
    public static void Main()
    {
        // Handles install, update and uninstall hooks (and exits for those), and applies a downloaded update
        // that wasn't applied when the app last closed. The hooks keep the Open with entry pointing at this copy.
        VelopackApp.Build()
            .OnAfterInstallFastCallback(_ => PdfEditor.Services.OpenWithRegistration.RegisterThisApp())
            .OnAfterUpdateFastCallback(_ => PdfEditor.Services.OpenWithRegistration.RegisterThisApp())
            .OnBeforeUninstallFastCallback(_ => PdfEditor.Services.OpenWithRegistration.UnregisterThisApp())
            .Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
