namespace WinFormsInvoiceGenerator;
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            using var form = new SampleForm();
            if (args.Contains("--self-test"))
            {
                Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "Assets"));
                form.Shown += async (_, _) =>
                {
                    try
                    {
                        await form.RunChecks();
                        File.WriteAllText(Path.Combine(form.OutputFolder, "test-result.txt"), "PASS");
                    }
                    catch (Exception ex)
                    {
                        File.WriteAllText(Path.Combine(form.OutputFolder, "test-result.txt"), ex.ToString());
                        Environment.ExitCode = 1;
                    }
                    finally
                    {
                        form.Close();
                    }
                };
            }

            Application.Run(form);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "WinFormsInvoiceGenerator-startup-error.txt"), ex.ToString());
            Environment.ExitCode = 1;
        }
    }
}
