using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace AdofaiAutoPlayer
{
    internal static class Program
    {
        internal static readonly string DataDirectory = ResolveDataDirectory();
        internal static readonly string SettingsFile = Path.Combine(DataDirectory, "settings.xml");

        private static string ResolveDataDirectory()
        {
            string env = Environment.GetEnvironmentVariable("CADENCE_DATA");
            if (!String.IsNullOrWhiteSpace(env)) return env;
            // A winexe launched by the installer / Explorer can see an empty
            // SpecialFolder result in rare shell contexts; LOCALAPPDATA is reliable.
            string local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            if (String.IsNullOrWhiteSpace(local)) local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (String.IsNullOrWhiteSpace(local))
            {
                string user = Environment.GetEnvironmentVariable("USERPROFILE");
                if (String.IsNullOrWhiteSpace(user)) user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (String.IsNullOrWhiteSpace(user))
                    user = Path.Combine(Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\", "Users", Environment.UserName);
                local = Path.Combine(user, "AppData", "Local");
            }
            return Path.Combine(local, "Cadence");
        }

        [STAThread]
        private static int Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            if (HasArg(args, "--self-test")) return SelfTest();
            if (HasArg(args, "--uninstall")) return Installer.Uninstall(args);

            string exeName = Path.GetFileNameWithoutExtension(Application.ExecutablePath);
            bool setupMode = HasArg(args, "--install") || exeName.IndexOf("Setup", StringComparison.OrdinalIgnoreCase) >= 0;
            if (setupMode) return Installer.Run(args);

            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\Cadence.Adofai.Autoplay", out created))
            {
                if (!created)
                {
                    MessageBox.Show("Cadence 已经在运行。\n请从任务栏托盘或现有窗口操作。", "Cadence",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }
                try
                {
                    EnsureSeededData();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                    Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                    {
                        try
                        {
                            Directory.CreateDirectory(DataDirectory);
                            File.AppendAllText(Path.Combine(DataDirectory, "error.log"),
                                DateTime.Now.ToString("O") + Environment.NewLine + e.Exception + Environment.NewLine, Encoding.UTF8);
                        }
                        catch { }
                        MessageBox.Show("Cadence 遇到错误：\n" + e.Exception.Message, "Cadence",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    };
                    bool autoArm = HasArg(args, "--arm");
                    Application.Run(new CadenceWindow(autoArm));
                    return 0;
                }
                catch (Exception ex)
                {
                    try
                    {
                        Directory.CreateDirectory(DataDirectory);
                        File.AppendAllText(Path.Combine(DataDirectory, "error.log"),
                            DateTime.Now.ToString("O") + Environment.NewLine + ex + Environment.NewLine, Encoding.UTF8);
                    }
                    catch { }
                    MessageBox.Show("Cadence 启动失败：\n" + ex.Message, "Cadence",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
            }
        }

        internal static bool HasArg(string[] args, string value)
        {
            for (int i = 0; i < args.Length; i++)
                if (String.Equals(args[i], value, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Create the standalone app data directory (settings + logs live here).</summary>
        internal static void EnsureSeededData()
        {
            try
            {
                Directory.CreateDirectory(DataDirectory);
            }
            catch (Exception ex)
            {
                // Seeding is best-effort; never block startup. Keep a local
                // diagnostic next to the portable exe if the data directory
                // itself cannot be created (e.g. a restricted launcher token).
                try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "startup-error.txt"),
                    "DataDirectory=" + DataDirectory + Environment.NewLine + ex, Encoding.UTF8); } catch { }
            }
        }

        private static int SelfTest()
        {
            StringBuilder report = new StringBuilder();
            try
            {
                Directory.CreateDirectory(DataDirectory);
                AppSettings d = new AppSettings();
                if (d.LeftKeys != "A,S,D,F" || d.RightKeys != "J,K,L,SEMICOLON") throw new Exception("8-key defaults mismatch");
                if (!d.ExactTiming || d.JitterMs != 0 || d.HoldMinMs != 10 || d.HoldMaxMs != 18) throw new Exception("Precision defaults mismatch");
                PlannerOptions po = d.ToPlanner();
                if (po.JitterMs != 0 || po.ChordSpreadMs != 0 || po.HoldMinMs != 10 || po.HoldMaxMs != 18) throw new Exception("Planner defaults mismatch");
                report.AppendLine("PASS: Precision defaults (8 keys, ExactTiming, Jitter 0, Hold 10-18ms)");

                AppSettings round = new AppSettings { LeftKeys = "D,F", RightKeys = "J,K", Mode = "Alternate", Humanize = true,
                    ExactTiming = false, JitterMs = 12.5, HoldMinMs = 33, HoldMaxMs = 77, ChordSpreadMs = 1.5, SchemaVersion = 2 };
                using (MemoryStream ms = new MemoryStream())
                {
                    new XmlSerializer(typeof(AppSettings)).Serialize(ms, round);
                    ms.Position = 0;
                    AppSettings back = (AppSettings)new XmlSerializer(typeof(AppSettings)).Deserialize(ms);
                    if (back.LeftKeys != round.LeftKeys || back.ExactTiming != round.ExactTiming || back.JitterMs != round.JitterMs ||
                        back.HoldMaxMs != round.HoldMaxMs || back.Mode != round.Mode) throw new Exception("Settings round-trip mismatch");
                }
                report.AppendLine("PASS: AppSettings XML round-trip");
                report.AppendLine(Playback.RunSelfTest());

                bool readme = false, license = false;
                foreach (string n in Assembly.GetExecutingAssembly().GetManifestResourceNames())
                {
                    if (n == "Cadence.README.md") readme = true;
                    if (n == "Cadence.LICENSE") license = true;
                }
                if (!readme || !license) throw new Exception("Installer documentation resources missing");
                report.AppendLine("PASS: embedded documentation resources");
                report.AppendLine("Cadence self-test: OK");
                File.WriteAllText(Path.Combine(DataDirectory, "self-test.txt"), report.ToString(), Encoding.UTF8);
                return 0;
            }
            catch (Exception ex)
            {
                report.AppendLine("SELF-TEST FAILED: " + ex);
                try { File.WriteAllText(Path.Combine(DataDirectory, "self-test.txt"), report.ToString(), Encoding.UTF8); } catch { }
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "cadence-selftest-failure.txt"),
                    "DataDirectory=" + DataDirectory + Environment.NewLine +
                    "LOCALAPPDATA=" + Environment.GetEnvironmentVariable("LOCALAPPDATA") + Environment.NewLine +
                    "SpecialFolder=" + Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + Environment.NewLine +
                    "CWD=" + Environment.CurrentDirectory + Environment.NewLine + report, Encoding.UTF8); } catch { }
                return 1;
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
    }
}
