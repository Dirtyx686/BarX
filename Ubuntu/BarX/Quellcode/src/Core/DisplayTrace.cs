using System;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace BarX
{
    /// <summary>Display-only diagnostics: no settings, API keys, clipboard contents or device serial numbers.</summary>
    public static class DisplayTrace
    {
        static readonly object gate = new object();
        static bool started;
        public static string FilePath { get { return Path.Combine(Settings.Dir, "display.log"); } }

        public static void Write(string message)
        {
            lock (gate)
                try
                {
                    Directory.CreateDirectory(Settings.Dir);
                    if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 200000)
                        File.WriteAllText(FilePath, "", new UTF8Encoding(true));
                    File.AppendAllText(FilePath, DateTime.Now.ToString("s") + "  " + message + "\r\n", new UTF8Encoding(true));
                }
                catch { }
        }

        public static void Start()
        {
            lock (gate)
            {
                if (started) return;
                started = true;
                Write("BarX " + typeof(DisplayTrace).Assembly.GetName().Version + "; model=" + DisplayFrame.ReadMacModel());
                try
                {
                    using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                        if (key != null) Write("Windows build=" + key.GetValue("CurrentBuildNumber", "?") + "." + key.GetValue("UBR", "?"));
                    using (var usb = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB"))
                    {
                        if (usb == null) return;
                        foreach (string hardware in usb.GetSubKeyNames())
                        {
                            if (!hardware.StartsWith("VID_05AC&PID_8302", StringComparison.OrdinalIgnoreCase)
                                && !hardware.StartsWith("VID_05AC&PID_8600", StringComparison.OrdinalIgnoreCase)) continue;
                            using (var device = usb.OpenSubKey(hardware))
                                foreach (string instance in device.GetSubKeyNames())
                                    using (var item = device.OpenSubKey(instance))
                                    {
                                        if (item == null) continue;
                                        Write(hardware + "; device=" + item.GetValue("DeviceDesc", "?") + "; service=" + item.GetValue("Service", "?"));
                                        string driver = item.GetValue("Driver") as string;
                                        if (string.IsNullOrEmpty(driver)) continue;
                                        using (var details = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\" + driver))
                                            if (details != null) Write("Driver provider=" + details.GetValue("ProviderName", "?")
                                                + "; version=" + details.GetValue("DriverVersion", "?") + "; inf=" + details.GetValue("InfPath", "?"));
                                    }
                        }
                    }
                }
                catch (Exception ex) { Write("Driver inventory: " + ex.GetType().Name); }
            }
        }
    }
}
