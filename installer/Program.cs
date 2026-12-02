using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace LaunchKitInstaller
{
    internal sealed class AppItem
    {
        public string id { get; set; }
        public string name { get; set; }
    }

    internal sealed class InstallerForm : Form
    {
        private readonly List<AppItem> apps;
        private readonly ListBox appList = new ListBox();
        private readonly Label status = new Label();
        private readonly ProgressBar progress = new ProgressBar();
        private readonly Button installButton = new Button();

        public InstallerForm(List<AppItem> selectedApps)
        {
            apps = selectedApps;
            Text = "LaunchKit Installer — Test Build";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            ClientSize = new Size(620, 520);
            MinimumSize = new Size(560, 480);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.FromArgb(247, 250, 253);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var title = new Label {
                Text = "Your apps are ready",
                Font = new Font("Segoe UI Semibold", 22F),
                ForeColor = Color.FromArgb(11, 24, 41),
                AutoSize = true,
                Location = new Point(28, 24)
            };
            var subtitle = new Label {
                Text = "LaunchKit will install the latest versions without opening a terminal.",
                ForeColor = Color.FromArgb(82, 98, 118),
                AutoSize = true,
                Location = new Point(31, 70)
            };
            var warning = new Label {
                Text = "Unsigned test build — only run this file if you downloaded it from your LaunchKit site.",
                ForeColor = Color.FromArgb(135, 84, 20),
                BackColor = Color.FromArgb(255, 246, 224),
                BorderStyle = BorderStyle.FixedSingle,
                AutoSize = false,
                Location = new Point(32, 104),
                Size = new Size(556, 42),
                Padding = new Padding(10, 10, 8, 8)
            };

            appList.Location = new Point(32, 166);
            appList.Size = new Size(556, 210);
            appList.BorderStyle = BorderStyle.FixedSingle;
            appList.BackColor = Color.White;
            appList.IntegralHeight = false;
            foreach (var app in apps) appList.Items.Add(app.name);

            status.Text = apps.Count == 0 ? "No apps were included in this installer." : apps.Count + (apps.Count == 1 ? " app selected" : " apps selected");
            status.ForeColor = Color.FromArgb(82, 98, 118);
            status.AutoSize = false;
            status.Location = new Point(32, 394);
            status.Size = new Size(556, 24);

            progress.Location = new Point(32, 424);
            progress.Size = new Size(378, 34);
            progress.Minimum = 0;
            progress.Maximum = Math.Max(1, apps.Count);

            installButton.Text = "Install selected apps";
            installButton.Location = new Point(424, 424);
            installButton.Size = new Size(164, 36);
            installButton.FlatStyle = FlatStyle.Flat;
            installButton.FlatAppearance.BorderSize = 0;
            installButton.BackColor = Color.FromArgb(23, 119, 255);
            installButton.ForeColor = Color.White;
            installButton.Font = new Font("Segoe UI Semibold", 10F);
            installButton.Enabled = apps.Count > 0;
            installButton.Click += async (sender, args) => await InstallApps();

            var note = new Label {
                Text = "Keep this window open. Windows may ask for permission during individual installs.",
                ForeColor = Color.FromArgb(102, 117, 138),
                AutoSize = true,
                Location = new Point(32, 478)
            };

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(warning);
            Controls.Add(appList);
            Controls.Add(status);
            Controls.Add(progress);
            Controls.Add(installButton);
            Controls.Add(note);
        }

        private async Task InstallApps()
        {
            installButton.Enabled = false;
            progress.Value = 0;
            if (!await CommandSucceeds("--version"))
            {
                MessageBox.Show("LaunchKit needs Microsoft App Installer (winget), which normally comes with Windows 10 and 11. Install App Installer from the Microsoft Store, then try again.", "LaunchKit needs App Installer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                installButton.Enabled = true;
                return;
            }

            var failures = new List<string>();
            var skipped = new List<string>();
            var installed = new List<string>();
            for (var index = 0; index < apps.Count; index++)
            {
                var app = apps[index];
                appList.SelectedIndex = index;
                status.Text = "Checking " + app.name + " — " + (index + 1) + " of " + apps.Count;
                var isAlreadyInstalled = await CommandSucceeds("list --id \"" + app.id.Replace("\"", "") + "\" --exact --accept-source-agreements --disable-interactivity");
                if (isAlreadyInstalled)
                {
                    skipped.Add(app.name);
                    appList.Items[index] = app.name + " — already installed";
                    status.Text = app.name + " is already installed — skipping";
                    progress.Value = index + 1;
                    await Task.Delay(350);
                    continue;
                }

                status.Text = "Installing " + app.name + " — " + (index + 1) + " of " + apps.Count;
                var arguments = "install --id \"" + app.id.Replace("\"", "") + "\" --exact --silent --accept-package-agreements --accept-source-agreements --disable-interactivity";
                if (await CommandSucceeds(arguments))
                {
                    installed.Add(app.name);
                    appList.Items[index] = app.name + " — installed";
                }
                else
                {
                    failures.Add(app.name);
                    appList.Items[index] = app.name + " — needs attention";
                }
                progress.Value = index + 1;
            }

            if (failures.Count == 0)
            {
                status.Text = "Finished — " + installed.Count + " installed, " + skipped.Count + " already on this PC.";
                installButton.Text = "Done";
                var summary = "Your LaunchKit setup is complete.";
                if (installed.Count > 0) summary += "\n\nInstalled:\n" + string.Join("\n", installed.ToArray());
                if (skipped.Count > 0) summary += "\n\nAlready installed — skipped:\n" + string.Join("\n", skipped.ToArray());
                MessageBox.Show(summary, "LaunchKit finished", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                status.Text = "Finished — " + installed.Count + " installed, " + skipped.Count + " skipped, " + failures.Count + " need attention.";
                installButton.Text = "Try again";
                installButton.Enabled = true;
                var summary = "These apps could not be installed automatically:\n\n" + string.Join("\n", failures.ToArray());
                if (skipped.Count > 0) summary += "\n\nAlready installed — skipped:\n" + string.Join("\n", skipped.ToArray());
                summary += "\n\nYou can try again or install the failed apps directly from their publisher.";
                MessageBox.Show(summary, "LaunchKit finished with issues", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static Task<bool> CommandSucceeds(string arguments)
        {
            return Task.Run(() => {
                try
                {
                    var start = new ProcessStartInfo {
                        FileName = "winget.exe",
                        Arguments = arguments,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    using (var process = Process.Start(start))
                    {
                        process.StandardOutput.ReadToEnd();
                        process.StandardError.ReadToEnd();
                        process.WaitForExit();
                        return process.ExitCode == 0;
                    }
                }
                catch { return false; }
            });
        }
    }

    internal static class Program
    {
        private static readonly byte[] Marker = Encoding.UTF8.GetBytes("\nLAUNCHKIT_CONFIG_V1\n");

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var apps = ReadSelectedApps();
            Application.Run(new InstallerForm(apps));
        }

        private static List<AppItem> ReadSelectedApps()
        {
            try
            {
                var bytes = File.ReadAllBytes(Application.ExecutablePath);
                var markerIndex = LastIndexOf(bytes, Marker);
                if (markerIndex < 0) return new List<AppItem>();
                var jsonStart = markerIndex + Marker.Length;
                var json = Encoding.UTF8.GetString(bytes, jsonStart, bytes.Length - jsonStart);
                return new JavaScriptSerializer().Deserialize<List<AppItem>>(json) ?? new List<AppItem>();
            }
            catch { return new List<AppItem>(); }
        }

        private static int LastIndexOf(byte[] source, byte[] pattern)
        {
            for (var i = source.Length - pattern.Length; i >= 0; i--)
            {
                var match = true;
                for (var j = 0; j < pattern.Length; j++)
                    if (source[i + j] != pattern[j]) { match = false; break; }
                if (match) return i;
            }
            return -1;
        }
    }
}
