namespace FilePort;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        try
        {
            if (args.Length == 1 && args[0].Equals("--register", StringComparison.OrdinalIgnoreCase))
            {
                FileAssociation.Register();
                MessageBox.Show(
                    "FilePort is registered to open .prism files for your Windows account.\n\n"
                    + "If Windows keeps another default app, choose FilePort in Settings > Apps > Default apps.",
                    "FilePort",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return 0;
            }

            if (args.Length > 0)
            {
                Application.Run(new FilePortForm(args[0]));
                return 0;
            }

            Application.Run(new FilePortForm());
            return 0;
        }
        catch (Exception error)
        {
            MessageBox.Show(
                error.Message,
                "FilePort could not open the file",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 1;
        }
    }
}
