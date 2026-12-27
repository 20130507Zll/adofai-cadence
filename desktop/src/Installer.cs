using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AdofaiAutoPlayer
{
    internal static class Installer
    {
        private const string Product = "Cadence";
        private const string Version = "1.1.0";
        private const string ShortcutName = "Cadence - ADOFAI Live Autoplay.lnk";
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Cadence";

        internal static string InstallDirectory
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", Product);
            }
        }

        private static bool IsSilent(string[] args)
        {
            return Program.HasArg(args, "--silent") || Program.HasArg(args, "/S");
        }

        public static int Run(string[] args)
        {
            bool silent = IsSilent(args);
            try
            {
                string self = Assembly.GetExecutingAssembly().Location;
                string installDir = InstallDirectory;
                string target = Path.Combine(installDir, "Cadence.exe");
                if (!silent)
                {
                    DialogResult answer = MessageBox.Show(
                        "安装 Cadence — ADOFAI Live Autoplay " + Version + "\n\n" +
                        "安装位置：\n" + installDir + "\n\n" +
                        "将创建桌面和开始菜单快捷方式；之后从开始菜单或桌面即可启动，不再需要 DSH。\n\n继续安装？",
                        "Cadence Setup", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                    if (answer != DialogResult.Yes) return 0;
                }

                Directory.CreateDirectory(installDir);
                if (!String.Equals(Path.GetFullPath(self), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
                    File.Copy(self, target, true);
                ExtractDoc("Cadence.README.md", Path.Combine(installDir, "README.md"));
                ExtractDoc("Cadence.LICENSE", Path.Combine(installDir, "LICENSE"));
                ExtractDoc("Cadence.THIRD_PARTY_NOTICES.md", Path.Combine(installDir, "THIRD_PARTY_NOTICES.md"));

                Program.EnsureSeededData();

                string workDir = installDir;
                string icon = target + ",0";
                string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), ShortcutName);
                string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Product);
                string startMenu = Path.Combine(startMenuDir, "Cadence.lnk");
                string uninstallLink = Path.Combine(startMenuDir, "卸载 Cadence.lnk");
                Directory.CreateDirectory(startMenuDir);
                CreateShortcut(desktop, target, "--arm", workDir, "Cadence — ADOFAI Live Autoplay（启动即待命，F8 开关 / F10 停止）", icon);
                CreateShortcut(startMenu, target, "--arm", workDir, "Cadence — ADOFAI Live Autoplay", icon);
                CreateShortcut(uninstallLink, target, "--uninstall", workDir, "卸载 Cadence — ADOFAI Live Autoplay", icon);

                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKey))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "Cadence — ADOFAI Live Autoplay");
                        key.SetValue("DisplayVersion", Version);
                        key.SetValue("Publisher", "Cadence contributors");
                        key.SetValue("InstallLocation", installDir);
                        key.SetValue("DisplayIcon", target + ",0");
                        key.SetValue("UninstallString", "\"" + target + "\" --uninstall");
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        try { key.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(target).Length / 1024), RegistryValueKind.DWord); } catch { }
                    }
                }

                try
                {
                    Directory.CreateDirectory(Program.DataDirectory);
                    File.WriteAllText(Path.Combine(Program.DataDirectory, "install.log"),
                        DateTime.Now.ToString("O") + " installed " + target + Environment.NewLine, Encoding.UTF8);
                }
                catch { }

                if (silent) return 0;
                DialogResult launch = MessageBox.Show(
                    "Cadence 已安装完成。\n\n桌面快捷方式：Cadence - ADOFAI Live Autoplay\n" +
                    "快捷方式会以 --arm 启动（打开即待命）。\n\n现在启动 Cadence 吗？",
                    "Cadence Setup", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (launch == DialogResult.Yes)
                {
                    ProcessStartInfo psi = new ProcessStartInfo(target, "--arm");
                    psi.WorkingDirectory = installDir;
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show("安装失败：\n" + ex.Message, "Cadence Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        public static int Uninstall(string[] args)
        {
            bool silent = IsSilent(args);
            try
            {
                if (!silent)
                {
                    DialogResult answer = MessageBox.Show(
                        "卸载 Cadence — ADOFAI Live Autoplay？\n\n将移除程序目录、开始菜单与桌面快捷方式。\n" +
                        "设置与历史日志会保留在：\n" + Program.DataDirectory,
                        "卸载 Cadence", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (answer != DialogResult.Yes) return 0;
                }
                string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), ShortcutName);
                if (File.Exists(desktop)) File.Delete(desktop);
                string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Product);
                if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true);
                try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }

                string installDir = InstallDirectory;
                string self = Assembly.GetExecutingAssembly().Location;
                if (installDir.Length > 10 && Directory.Exists(installDir) &&
                    String.Equals(Path.GetDirectoryName(Path.GetFullPath(self)), Path.GetFullPath(installDir), StringComparison.OrdinalIgnoreCase))
                {
                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                        "/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + installDir + "\"");
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    Process.Start(psi);
                }
                if (!silent) MessageBox.Show("Cadence 已卸载。", "Cadence", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show("卸载失败：\n" + ex.Message, "Cadence", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static void ExtractDoc(string resource, string path)
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                {
                    if (s == null) return;
                    using (FileStream fs = File.Create(path)) s.CopyTo(fs);
                }
            }
            catch { }
        }

        private static void CreateShortcut(string lnkPath, string target, string arguments, string workDir, string description, string icon)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) throw new InvalidOperationException("WScript.Shell is unavailable");
            object shell = Activator.CreateInstance(shellType);
            try
            {
                object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type scType = sc.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { arguments });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workDir });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { description });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { icon });
                scType.InvokeMember("WindowStyle", BindingFlags.SetProperty, null, sc, new object[] { 1 });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                Marshal.ReleaseComObject(sc);
            }
            finally { Marshal.ReleaseComObject(shell); }
        }
    }
}
