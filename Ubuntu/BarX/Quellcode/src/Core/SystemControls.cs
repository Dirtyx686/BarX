using System;
using System.ComponentModel;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace BarX
{
    public static class SystemControls
    {
        static readonly object screenGate = new object(), keyboardGate = new object();
        static bool keyboardOffHere;
        public static int ScreenPercent = -1, KeyboardPercent = -1;
        public static void Run(Action operation, Action<string> feedback)
        {
            ThreadPool.QueueUserWorkItem(_ => { try { operation(); } catch (Exception ex) { if (feedback != null) feedback(ex is NotSupportedException ? L.T(ex.Message) : L.T("Helligkeit konnte nicht geändert werden: ") + ex.Message); } });
        }
        public static void AdjustScreen(int delta)
        {
            lock (screenGate)
            using (var brightness = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightness WHERE Active=TRUE"))
            using (var methods = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightnessMethods"))
            {
                using (var current = brightness.Get()) using (var targets = methods.Get())
                foreach (ManagementObject item in current)
                foreach (ManagementObject method in targets)
                {
                    if (!Equals(item["InstanceName"], method["InstanceName"])) continue;
                    int target = Math.Max(0, Math.Min(100, Convert.ToInt32(item["CurrentBrightness"]) + delta));
                    object result = method.InvokeMethod("WmiSetBrightness", new object[] { (uint)0, (byte)target });
                    if (Convert.ToUInt32(result) != 0) throw new InvalidOperationException("Windows rejected the brightness request.");
                    ScreenPercent = target; return;
                }
                throw new NotSupportedException("Windows stellt keine Bildschirmhelligkeit bereit.");
            }
        }

        [DllImport("hid.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetFeature(SafeFileHandle h, byte[] report, int size);
        [DllImport("hid.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_SetFeature(SafeFileHandle h, byte[] report, int size);
        public static byte[] KeyboardLevelReport(int level)
        {
            if (level < 0) throw new ArgumentOutOfRangeException("level");
            var report = new byte[9]; report[0] = 1;
            Buffer.BlockCopy(BitConverter.GetBytes(level), 0, report, 1, 4); report[5] = 0x5E; return report;
        }
        public static byte[] KeyboardPowerReport(bool on)
        {
            var report = new byte[9]; report[0] = 3; report[1] = on ? (byte)1 : (byte)0; report[2] = 0x5E; return report;
        }
        public static bool ValidKeyboardCaps(ushort page, ushort usage, ushort length, bool level, bool levelRate, bool power, bool powerRate, int minimum, int maximum)
        { return page == 0xFF00 && usage == 0x000F && length == 9 && level && levelRate && power && powerRate && minimum >= 0 && maximum > minimum && maximum <= 1000000; }

        static SafeFileHandle Keyboard(out int minimum, out int maximum)
        {
            minimum = maximum = 0; Guid guid; Native.HidD_GetHidGuid(out guid);
            foreach (string path in Native.DevicePaths(guid))
            {
                string lower = path.ToLowerInvariant();
                if (!lower.Contains("vid_05ac") || !lower.Contains("pid_8102")) continue;
                var handle = Native.CreateFile(path, Native.GENERIC_READ | Native.GENERIC_WRITE, Native.FILE_SHARE_RW, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                if (handle.IsInvalid) { handle.Dispose(); continue; }
                IntPtr data = IntPtr.Zero;
                try
                {
                    if (!Native.HidD_GetPreparsedData(handle, out data)) continue;
                    var caps = new Native.HIDP_CAPS();
                    if (Native.HidP_GetCaps(data, ref caps) != Native.HIDP_STATUS_SUCCESS || caps.UsagePage != 0xFF00 || caps.Usage != 0xF || caps.FeatureReportByteLength != 9) continue;
                    ushort count = caps.NumberFeatureValueCaps;
                    IntPtr values = Marshal.AllocHGlobal(count * Native.VALUE_CAPS_SIZE);
                    bool level = false, rate = false, power = false, powerRate = false;
                    try
                    {
                        if (Native.HidP_GetValueCaps(2, values, ref count, data) != Native.HIDP_STATUS_SUCCESS) continue;
                        for (int i = 0; i < count; i++)
                        {
                            IntPtr field = new IntPtr(values.ToInt64() + i * Native.VALUE_CAPS_SIZE);
                            if ((ushort)Marshal.ReadInt16(field, 0) != 0xFF70 || Marshal.ReadByte(field, 12) != 0 || Marshal.ReadInt16(field, 20) != 1) continue;
                            byte report = Marshal.ReadByte(field, 2); ushort item = (ushort)Marshal.ReadInt16(field, 56); int bits = Marshal.ReadInt16(field, 18);
                            if (report == 1 && item == 1 && bits == 32) { level = true; minimum = Marshal.ReadInt32(field, 40); maximum = Marshal.ReadInt32(field, 44); }
                            if (report == 1 && item == 2 && bits == 32) rate = true;
                            if (report == 3 && item == 3 && bits == 8) power = true;
                            if (report == 3 && item == 4 && bits == 32) powerRate = true;
                        }
                    }
                    finally { Marshal.FreeHGlobal(values); }
                    if (ValidKeyboardCaps(caps.UsagePage, caps.Usage, caps.FeatureReportByteLength, level, rate, power, powerRate, minimum, maximum))
                    { var result = handle; handle = null; return result; }
                }
                finally { if (data != IntPtr.Zero) Native.HidD_FreePreparsedData(data); if (handle != null) handle.Dispose(); }
            }
            throw new NotSupportedException("Die Apple-Tastaturbeleuchtung wird auf diesem Gerät nicht unterstützt.");
        }
        public static void AdjustKeyboard(int delta)
        {
            lock (keyboardGate)
            {
                int minimum, maximum;
                using (var handle = Keyboard(out minimum, out maximum))
                {
                    var read = new byte[9]; read[0] = 1;
                    if (!HidD_GetFeature(handle, read, read.Length)) throw new Win32Exception(Marshal.GetLastWin32Error());
                    int raw = BitConverter.ToInt32(read, 1);
                    if (raw < 0 || raw > maximum) throw new InvalidOperationException("Invalid keyboard brightness response.");
                    int percent = Math.Max(0, Math.Min(100, (keyboardOffHere ? 0 : (int)Math.Round(raw * 100.0 / maximum)) + delta));
                    byte[] power = KeyboardPowerReport(percent != 0);
                    if (!HidD_SetFeature(handle, power, power.Length)) throw new Win32Exception(Marshal.GetLastWin32Error());
                    keyboardOffHere = percent == 0;
                    if (percent == 0) { KeyboardPercent = 0; return; }
                    int target = Math.Max(minimum, Math.Min(maximum, (int)Math.Round(percent * maximum / 100.0)));
                    byte[] level = KeyboardLevelReport(target);
                    if (!HidD_SetFeature(handle, level, level.Length)) throw new Win32Exception(Marshal.GetLastWin32Error());
                    for (int retry = 0; retry < 20; retry++)
                    {
                        read[0] = 1;
                        if (HidD_GetFeature(handle, read, read.Length) && Math.Abs(BitConverter.ToInt32(read, 1) - target) <= Math.Max(2, maximum / 100))
                        { KeyboardPercent = (int)Math.Round(BitConverter.ToInt32(read, 1) * 100.0 / maximum); return; }
                        Thread.Sleep(25);
                    }
                    throw new InvalidOperationException("Keyboard brightness changed, but readback was not confirmed.");
                }
            }
        }
    }
}
