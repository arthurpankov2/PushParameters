namespace PushParameters.Setup
{
    internal static class Program
    {
        /// <summary>
        /// No arguments: show the setup window.
        /// Hidden test options: --target-dir &lt;folder&gt; (use instead of %APPDATA%\Autodesk\Revit\Addins\2025),
        /// --install / --uninstall (run silently; exit code 0 = ok, 1 = error).
        /// </summary>
        [STAThread]
        private static int Main(string[] args)
        {
            string? targetDir = null;
            string? silent = null;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--target-dir" when i + 1 < args.Length: targetDir = Path.GetFullPath(args[++i]); break;
                    case "--install": silent = "install"; break;
                    case "--uninstall": silent = "uninstall"; break;
                }
            }

            var installer = new Installer(targetDir);

            if (silent != null)
            {
                try
                {
                    if (silent == "install") installer.Install(); else installer.Uninstall();
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex.Message);
                    return 1;
                }
            }

            ApplicationConfiguration.Initialize();
            Application.Run(new SetupForm(installer));
            return 0;
        }
    }
}
