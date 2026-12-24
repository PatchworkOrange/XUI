namespace XUI.Showcase;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (!args.Contains("--smoke", StringComparer.OrdinalIgnoreCase))
        {
            Application.Run(new ShowcaseForm());
            return 0;
        }

        // Allow automated checks to report a failing exit code without a modal exception dialog.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            using var form = new ShowcaseForm();
            form.Show();
            form.RunSmokeChecks();
            form.Close();
            return 0;
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "XUI.Showcase.error.log"), ex.ToString());
            return 1;
        }
    }
}
