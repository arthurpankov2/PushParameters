using System.Diagnostics;
using System.Reflection;

namespace PushParameters.Setup
{
    /// <summary>Copies / removes the embedded add-in files. No UI here, so it can run silently for tests.</summary>
    internal sealed class Installer
    {
        public const string ManifestName = "PushParameters.addin";
        public const string SubFolder = "PushParameters";
        private static readonly string[] DllFiles = { "PushParameters.dll", "PushParameters.deps.json" };

        /// <summary>Revit 2025 per-user add-in folder (or a test override).</summary>
        public string AddinsDir { get; }
        public string ManifestPath => Path.Combine(AddinsDir, ManifestName);
        public string DllDir => Path.Combine(AddinsDir, SubFolder);
        public string DllPath => Path.Combine(DllDir, DllFiles[0]);

        public Installer(string? targetDirOverride)
        {
            AddinsDir = targetDirOverride ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Autodesk", "Revit", "Addins", "2025");
        }

        public static string PackageVersion =>
            Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "?";

        public bool IsInstalled => File.Exists(ManifestPath) || File.Exists(DllPath);

        public string? InstalledVersion
        {
            get
            {
                if (!File.Exists(DllPath)) return null;
                var v = FileVersionInfo.GetVersionInfo(DllPath);
                return $"{v.FileMajorPart}.{v.FileMinorPart}.{v.FileBuildPart}";
            }
        }

        public static bool IsRevit2025Running()
        {
            foreach (Process p in Process.GetProcessesByName("Revit"))
            {
                try
                {
                    string? path = p.MainModule?.FileName;
                    if (path == null || path.Contains("Revit 2025", StringComparison.OrdinalIgnoreCase)) return true;
                }
                catch
                {
                    return true; // cannot inspect: assume it may be Revit 2025
                }
                finally { p.Dispose(); }
            }
            return false;
        }

        public void Install()
        {
            Directory.CreateDirectory(DllDir);
            foreach (string f in DllFiles) WriteResource(f, Path.Combine(DllDir, f));
            WriteResource(ManifestName, ManifestPath);   // manifest last: Revit only sees a complete install
        }

        public void Uninstall()
        {
            if (File.Exists(ManifestPath)) File.Delete(ManifestPath); // manifest first: Revit stops loading it
            foreach (string f in DllFiles)
            {
                string p = Path.Combine(DllDir, f);
                if (File.Exists(p)) File.Delete(p);
            }
            // Remove the subfolder only when nothing else is in it.
            if (Directory.Exists(DllDir) && !Directory.EnumerateFileSystemEntries(DllDir).Any())
                Directory.Delete(DllDir);
        }

        private static void WriteResource(string name, string destination)
        {
            using Stream src = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload." + name)
                ?? throw new InvalidOperationException($"Embedded file {name} is missing from the installer.");
            string tmp = destination + ".tmp";
            using (FileStream dst = File.Create(tmp)) src.CopyTo(dst);
            File.Move(tmp, destination, overwrite: true);
        }
    }
}
