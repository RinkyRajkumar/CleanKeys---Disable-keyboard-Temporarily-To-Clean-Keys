namespace CleanKeys;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        MainForm? mainForm = null;

        try
        {
            mainForm = new MainForm();
            Application.Run(mainForm);
        }
        finally
        {
            mainForm?.Dispose();
        }
    }
}
