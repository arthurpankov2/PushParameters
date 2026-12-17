namespace PushParameters.Setup
{
    /// <summary>Small setup window: Install / Repair, Uninstall, Close.</summary>
    internal sealed class SetupForm : Form
    {
        private const string Caption = "Push Parameters Setup";
        private readonly Installer _installer;
        private readonly Label _status = new() { AutoSize = false, Dock = DockStyle.Fill, Padding = new Padding(4) };
        private readonly Button _install = new() { Width = 110, Height = 30 };
        private readonly Button _uninstall = new() { Text = "Uninstall", Width = 110, Height = 30 };
        private readonly Button _close = new() { Text = "Close", Width = 110, Height = 30, DialogResult = DialogResult.Cancel };

        public SetupForm(Installer installer)
        {
            _installer = installer;
            Text = $"{Caption} v{Installer.PackageVersion}";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(500, 230);
            Font = new Font("Segoe UI", 9.5f);
            CancelButton = _close;

            var title = new Label
            {
                Text = "Push Parameters for Revit 2025",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                Dock = DockStyle.Top, Height = 40, Padding = new Padding(4, 8, 4, 0),
            };
            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(4),
            };
            buttons.Controls.AddRange(new Control[] { _close, _uninstall, _install });
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 0) };
            body.Controls.Add(_status);

            Controls.Add(body);
            Controls.Add(buttons);
            Controls.Add(title);

            _install.Click += (_, _) => Run(install: true);
            _uninstall.Click += (_, _) => Run(install: false);
            RefreshState();
        }

        private void RefreshState()
        {
            bool installed = _installer.IsInstalled;
            string where = $"Folder: {_installer.AddinsDir}";
            _status.Text = installed
                ? $"Push Parameters {_installer.InstalledVersion ?? "(unknown version)"} is installed for this Windows user.\n" +
                  $"Repair reinstalls v{Installer.PackageVersion}; Uninstall removes it.\n\n{where}"
                : $"Installs the AWP > Conduit Tools > Push button in Revit 2025 for this Windows user only. " +
                  $"No administrator rights needed.\n\n{where}";
            _install.Text = installed ? "Repair" : "Install";
            _uninstall.Enabled = installed;
        }

        private void Run(bool install)
        {
            if (Installer.IsRevit2025Running())
            {
                var answer = MessageBox.Show(this,
                    "Revit 2025 is running.\n\n" +
                    "If Push Parameters is already loaded in Revit, its file is locked and this step may fail: " +
                    "then save your work, close Revit 2025 and run this setup again.\n" +
                    "Either way, Revit 2025 must be restarted to see the change.\n\nContinue?",
                    Caption, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
                if (answer != DialogResult.OK) return;
            }

            try
            {
                if (install)
                {
                    _installer.Install();
                    MessageBox.Show(this,
                        "Push Parameters is installed.\n\n" +
                        "Restart Revit 2025. When Revit asks about the add-in, choose \"Always Load\".\n" +
                        "Then find it on the AWP tab > Conduit Tools > Push.",
                        Caption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    _installer.Uninstall();
                    MessageBox.Show(this,
                        "Push Parameters is removed. Restart Revit 2025 to remove the button.",
                        Caption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this,
                    "A file is in use or cannot be written. Close Revit 2025 and try again.\n\nDetails: " + ex.Message,
                    Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Setup failed: " + ex.Message, Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            RefreshState();
        }
    }
}
