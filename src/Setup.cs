// Single-file Windows installer: unpacks the embedded files and runs Install.ps1.
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace WebpointSetup
{
    public static class Setup
    {
        private static readonly string[] Files = { "Webpoint.exe", "app.ico", "settings.json", "Install.ps1", "Uninstall.ps1" };

        [STAThread]
        public static int Main(string[] args)
        {
            bool quiet = args.Length > 0 && args[0].Equals("/quiet", StringComparison.OrdinalIgnoreCase);

            if (!quiet && MessageBox.Show("Install Webpoint for your Windows account?", "Webpoint Setup",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return 1;

            string dir = Path.Combine(Path.GetTempPath(), "WebpointSetup-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                foreach (string name in Files)
                {
                    using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                    using (FileStream target = File.Create(Path.Combine(dir, name)))
                    {
                        source.CopyTo(target);
                    }
                }

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(dir, "Install.ps1") + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true
                };

                using (Process process = Process.Start(psi))
                {
                    string errors = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    if (process.ExitCode != 0)
                        throw new InvalidOperationException(errors);
                }

                if (!quiet)
                    MessageBox.Show("Webpoint is installed.\n\nTo open links with it, choose Webpoint for HTTP and HTTPS in Windows Settings > Apps > Default apps.",
                        "Webpoint Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }
            catch (Exception ex)
            {
                if (!quiet)
                    MessageBox.Show("Installation failed:\n\n" + ex.Message, "Webpoint Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }
            finally
            {
                try { Directory.Delete(dir, true); }
                catch { }
            }
        }
    }
}
