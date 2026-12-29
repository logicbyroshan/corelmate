using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace CorelMate.Setup
{
    internal static class Program
    {
        private const string ResourceName = "CorelMate.Package.zip";

        [STAThread]
        private static int Main(string[] args)
        {
            var quiet = false;
            var uninstall = false;
            var closeCorel = false;
            var targetVersion = string.Empty;

            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i] ?? string.Empty;
                if (string.Equals(arg, "/quiet", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "--quiet", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "-Silent", StringComparison.OrdinalIgnoreCase))
                {
                    quiet = true;
                }
                else if (string.Equals(arg, "/uninstall", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "--uninstall", StringComparison.OrdinalIgnoreCase))
                {
                    uninstall = true;
                }
                else if (string.Equals(arg, "/closecorel", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(arg, "-CloseCorel", StringComparison.OrdinalIgnoreCase))
                {
                    closeCorel = true;
                }
                else if ((string.Equals(arg, "/version", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(arg, "-TargetVersion", StringComparison.OrdinalIgnoreCase)) &&
                         i + 1 < args.Length)
                {
                    targetVersion = args[++i];
                }
            }

            var tempDir = Path.Combine(Path.GetTempPath(), "CorelMate-Setup-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tempDir);
                var zipPath = Path.Combine(tempDir, "package.zip");
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
                {
                    if (stream == null)
                    {
                        Console.Error.WriteLine("Embedded installer payload is missing.");
                        PauseIfInteractive(quiet);
                        return 1;
                    }

                    using (var fs = File.Create(zipPath))
                    {
                        stream.CopyTo(fs);
                    }
                }

                ZipFile.ExtractToDirectory(zipPath, tempDir);
                try { File.Delete(zipPath); } catch { }

                var scriptName = uninstall ? "Uninstall-CorelMate.ps1" : "Install-CorelMate.ps1";
                var scriptPath = Path.Combine(tempDir, scriptName);
                if (!File.Exists(scriptPath))
                {
                    Console.Error.WriteLine("Installer script missing: " + scriptName);
                    PauseIfInteractive(quiet);
                    return 1;
                }

                var psArgs = "-NoProfile -ExecutionPolicy Bypass -File \"" + scriptPath + "\"";
                if (!uninstall && !string.IsNullOrWhiteSpace(targetVersion))
                {
                    psArgs += " -TargetVersion \"" + targetVersion + "\"";
                }
                if (!uninstall && closeCorel)
                {
                    psArgs += " -CloseCorel";
                }
                if (quiet)
                {
                    psArgs += " -Silent";
                }

                var psi = new ProcessStartInfo("powershell.exe", psArgs)
                {
                    UseShellExecute = false,
                    WorkingDirectory = tempDir
                };

                using (var proc = Process.Start(psi))
                {
                    if (proc == null)
                    {
                        Console.Error.WriteLine("Failed to launch PowerShell installer.");
                        PauseIfInteractive(quiet);
                        return 1;
                    }
                    proc.WaitForExit();
                    PauseIfInteractive(quiet);
                    return proc.ExitCode;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Setup failed: " + ex.Message);
                PauseIfInteractive(quiet);
                return 1;
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempDir))
                    {
                        Directory.Delete(tempDir, true);
                    }
                }
                catch
                {
                }
            }
        }

        private static void PauseIfInteractive(bool quiet)
        {
            if (quiet || Console.IsInputRedirected) return;
            Console.WriteLine();
            Console.Write("Press any key to close...");
            try { Console.ReadKey(true); } catch { }
        }
    }
}
