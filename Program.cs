namespace DuoCastColors;

internal static class Program
{
    /// <summary>
    /// No arguments: open the window.
    /// --apply: write the last saved effect and brightness into the mic, then exit (for use at login).
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Any(a => a.Equals("--apply", StringComparison.OrdinalIgnoreCase)))
            return ApplySaved();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            DebugLog.Write("UI thread exception: " + e.Exception);
            MessageBox.Show("Something went wrong:\n\n" + e.Exception.Message + "\n\nDetails were written to\n" + DebugLog.FilePath,
                "DuoCast Colors", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => DebugLog.Write("Unhandled exception (fatal): " + e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => { DebugLog.Write("Unobserved task exception: " + e.Exception); e.SetObserved(); };
        DebugLog.Write($"Start, version {Application.ProductVersion}, {Environment.OSVersion}");

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
        return 0;
    }

    private static int ApplySaved()
    {
        if (!SettingsStore.Exists) return 2;
        var settings = SettingsStore.Load().Current;
        // The mic may still be starting up right after login or a replug: try for up to ~30 s.
        for (int attempt = 0; attempt < 15; attempt++)
        {
            using var mic = DuoCast.TryOpen();
            if (mic != null)
            {
                try
                {
                    mic.SetBrightness(settings.Brightness);
                    mic.Upload(Effects.Build(settings));
                    return 0;
                }
                catch (IOException) { }
            }
            Thread.Sleep(2000);
        }
        return 1;
    }
}
