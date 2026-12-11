using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BarX
{
    /// <summary>
    /// Alles rund um Installation: BarX selbst (Startmenü, Autostart) und den eingebetteten
    /// Touch-Bar-Treiber DFRDisplayKm (Testmodus, Treiberspeicher, erzwungene Zuweisung).
    /// </summary>
    public static class Setup
    {
        public static string InstallDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "BarX"); } }
        public static string InstalledExe { get { return Path.Combine(InstallDir, "BarX.exe"); } }
        public static string LogPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "BarX", "installation.log"); } }
        /// <summary>Touch-Bar-Generation: 0 = keine Touch Bar, 1 = T1 (2016/17, PID 8600), 2 = T2 (2018–2020, PID 8302).</summary>
        static string Pid(int model) { return model == 1 ? "8600" : "8302"; }
        static string HwComposite(int model) { return @"USB\VID_05AC&PID_" + Pid(model); }
        static string HwDisplay(int model) { return @"USB\VID_05AC&PID_" + Pid(model) + "&MI_01"; }

        public sealed class State
        {
            public bool Installed, Autostart, TestSigning, DriverInStore, TouchBarFound, DisplayReady, WinUsbReady, OldDriverInStore;
            public int SecureBoot; // 1 an, 0 aus, -1 unbekannt
            public int Model;      // 0 keine Touch Bar, 1 = T1, 2 = T2
            public string ModelName { get { return Model == 2 ? L.T("MacBook Pro mit T2 (2018–2020)") : Model == 1 ? L.T("MacBook Pro mit T1 (2016/17)") : L.T("keine Touch Bar"); } }
            /// <summary>Braucht dieses Gerät Treiber + Testmodus?</summary>
            public bool NeedsTestMode { get { return Model == 2 || (Model == 1 && !WinUsbWorks); } }
            public bool WinUsbWorks;
            public bool AllGood { get { return Model == 0 ? Installed : Installed && DisplayReady; } }
        }

        public static State Check()
        {
            var s = new State();
            s.Installed = File.Exists(InstalledExe);
            s.Autostart = IsAutostart();
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control"))
                    s.TestSigning = ((k.GetValue("SystemStartOptions") as string) ?? "").ToUpperInvariant().Contains("TESTSIGNING");
            }
            catch { }
            s.SecureBoot = -1;
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State"))
                    if (k != null) { var v = k.GetValue("UEFISecureBootEnabled"); if (v is int) s.SecureBoot = (int)v; }
            }
            catch { }
            if (s.TestSigning && s.SecureBoot == -1) s.SecureBoot = 0; // Testmodus greift nur ohne Secure Boot
            try
            {
                string inf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "INF");
                foreach (var f in Directory.GetFiles(inf, "oem*.inf"))
                {
                    try
                    {
                        string t = File.ReadAllText(f);
                        if (t.IndexOf("DFRDisplayKm.sys", StringComparison.OrdinalIgnoreCase) >= 0) s.DriverInStore = true;
                    }
                    catch { }
                }
            }
            catch { }
            try
            {
                var usb = Native.DevicePaths(new Guid("A5DCBF10-6530-11D2-901F-00C04FB951ED")).Select(p => p.ToLowerInvariant()).ToList();
                if (usb.Any(p => p.Contains("vid_05ac&pid_8302"))) s.Model = 2;
                else if (usb.Any(p => p.Contains("vid_05ac&pid_8600"))) s.Model = 1;
                if (s.Model == 0)
                {
                    Guid hid; Native.HidD_GetHidGuid(out hid);
                    var h = Native.DevicePaths(hid).Select(p => p.ToLowerInvariant()).ToList();
                    if (h.Any(p => p.Contains("vid_05ac&pid_8302"))) s.Model = 2; else if (h.Any(p => p.Contains("vid_05ac&pid_8600"))) s.Model = 1;
                }
                s.TouchBarFound = s.Model != 0;
            }
            catch { }
            try { s.WinUsbReady = Native.DevicePaths(WinUsbDisplay.InterfaceGuid).Count > 0; } catch { }
            try { s.DisplayReady = Native.DevicePaths(new Guid("2003cacd-9e7c-477c-ab06-a5a8bbb1a63e")).Count > 0; } catch { }
            // T1 über WinUSB gilt als aktiv, wenn die Schnittstelle da ist und die letzte Verbindung geklappt hat
            s.WinUsbWorks = s.Model == 1 && s.WinUsbReady && WinUsbVerified();
            if (s.WinUsbWorks) s.DisplayReady = true;
            return s;
        }

        static string WinUsbOkFile { get { return Path.Combine(Settings.Dir, "winusb-ok.txt"); } }
        public static bool WinUsbVerified() { return File.Exists(WinUsbOkFile); }
        public static void MarkWinUsb(bool ok)
        {
            try { if (ok) { Directory.CreateDirectory(Settings.Dir); File.WriteAllText(WinUsbOkFile, DateTime.Now.ToString("s")); } else if (File.Exists(WinUsbOkFile)) File.Delete(WinUsbOkFile); } catch { }
        }

        // ---------------------------------------------------------------- BarX installieren (ohne Admin)
        public static void InstallApp()
        {
            string me = Application.ExecutablePath;
            Directory.CreateDirectory(InstallDir);
            if (!string.Equals(Path.GetFullPath(me), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase))
            {
                string tmp = InstalledExe + ".neu";
                File.Copy(me, tmp, true);
                if (File.Exists(InstalledExe)) { try { File.Delete(InstalledExe); } catch { File.Move(InstalledExe, InstalledExe + ".alt" + DateTime.Now.Ticks); } }
                File.Move(tmp, InstalledExe);
            }
            SetAutostart(true);
            Shortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "BarX.lnk"));
            Shortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "BarX.lnk"));
        }

        static void Shortcut(string lnkPath)
        {
            try
            {
                dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic l = sh.CreateShortcut(lnkPath);
                l.TargetPath = InstalledExe; l.WorkingDirectory = InstallDir; l.Description = L.T("BarX – Touch Bar für Windows"); l.IconLocation = InstalledExe + ",0";
                l.Save();
            }
            catch { }
        }

        public static bool IsAutostart() { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) return k != null && k.GetValue("BarX") != null; } catch { return false; } }
        public static void SetAutostart(bool on)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                if (on) k.SetValue("BarX", "\"" + (File.Exists(InstalledExe) ? InstalledExe : Application.ExecutablePath) + "\""); else k.DeleteValue("BarX", false);
        }

        // ---------------------------------------------------------------- Treiber (mit Admin)
        /// <summary>Startet BarX erhöht mit --treiber-installieren und wartet. Rückgabe: Exitcode (0 ok, 3010 Neustart nötig, -1 abgebrochen).</summary>
        public static int RunElevated(string arg)
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo(Application.ExecutablePath, arg) { Verb = "runas", UseShellExecute = true });
                p.WaitForExit();
                return p.ExitCode;
            }
            catch (System.ComponentModel.Win32Exception) { return -1; }
        }

        [DllImport("newdev.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool UpdateDriverForPlugAndPlayDevices(IntPtr hwnd, string hwid, string inf, uint flags, out bool reboot);
        const uint INSTALLFLAG_FORCE = 1;

        static void Log(string s) { try { Directory.CreateDirectory(Path.GetDirectoryName(LogPath)); File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss") + "  " + s + "\r\n"); } catch { } }

        static string Run(string exe, string args) { int c; return Run(exe, args, out c); }

        static string Run(string exe, string args, out int code)
        {
            var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.GetEncoding(850) };
            // 64-Bit-System-Tools auch aus einem 32-Bit-Prozess erreichen
            string sysnative = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Sysnative", exe);
            if (!Environment.Is64BitProcess && File.Exists(sysnative)) psi.FileName = sysnative;
            using (var p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit();
                code = p.ExitCode;
                Log(exe + " " + args + " -> " + p.ExitCode + "\r\n" + o.Trim());
                return o;
            }
        }

        // Exitcodes des erhöhten Prozesses
        public const int OK = 0, NeedReboot = 3010, ErrUnknown = 1, ErrTestMode = 10, ErrDriverStore = 11, ErrAssign = 12, ErrExtract = 13, ErrRemove = 14;
        public static string ErrorFile { get { return Path.Combine(Path.GetDirectoryName(LogPath), "letzter-fehler.txt"); } }
        static int Fail(int code, string msg)
        {
            Log("FEHLER " + code + ": " + msg);
            try { Directory.CreateDirectory(Path.GetDirectoryName(ErrorFile)); File.WriteAllText(ErrorFile, msg, Encoding.UTF8); } catch { }
            return code;
        }
        static void ClearError() { try { File.Delete(ErrorFile); } catch { } }
        public static string LastError() { try { return File.Exists(ErrorFile) ? File.ReadAllText(ErrorFile, Encoding.UTF8).Trim() : ""; } catch { return ""; } }
        /// <summary>Für die Oberfläche: Exitcode → verständliche Meldung (null = Erfolg).</summary>
        public static string Describe(int code)
        {
            if (code == OK || code == NeedReboot) return null;
            if (code == -1) return L.T("Administrator-Abfrage abgelehnt – ohne Admin-Rechte kann der Treiber nicht installiert werden.");
            string d = LastError();
            string head = code == ErrTestMode ? L.T("Windows-Testmodus konnte nicht eingeschaltet werden (Secure Boot aus?).")
                : code == ErrDriverStore ? L.T("Der Treiber konnte nicht in Windows aufgenommen werden.")
                : code == ErrAssign ? L.T("Der Treiber konnte der Touch Bar nicht zugewiesen werden.")
                : code == ErrExtract ? L.T("Die Treiberdateien konnten nicht entpackt werden.")
                : code == ErrRemove ? L.T("Entfernen fehlgeschlagen.")
                : L.T("Einrichtung fehlgeschlagen.");
            return head + (d.Length > 0 ? "\n" + d : "") + "\nDetails: " + LogPath;
        }
        static bool TestSigningConfigured()
        {
            string o = Run("bcdedit.exe", "/enum {current}");
            return System.Text.RegularExpressions.Regex.IsMatch(o, @"testsigning\s+(Yes|Ja)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        // pnputil: 0 ok, 3010 Neustart, 259 = kein passendes Gerät aktualisiert (Paket trotzdem aufgenommen)
        static bool PnpOk(int c) { return c == 0 || c == 3010 || c == 259; }

        static string TbDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "BarX", "TouchBar"); } }
        const string CertSubject = "CN=BarX Touch Bar (nur auf diesem PC)";

        static string InfText()
        {
            string g = "{" + WinUsbDisplay.InterfaceGuid.ToString() + "}";
            return string.Join("\r\n", new[] {
                "; BarX - Touch Bar ueber Windows-Standardtreiber (usbccgp + WinUSB), kein eigener Kerneltreiber",
                "[Version]", "Signature=\"$WINDOWS NT$\"", "Class=USBDevice", "ClassGuid={88BAE032-5A81-49f0-BC3D-A4FF138216D6}",
                "Provider=%Prov%", "CatalogFile=barx-touchbar.cat", "DriverVer=11/09/2026,2.0.0.0", "PnpLockdown=1", "",
                "[Manufacturer]", "%Prov%=BarX,NTamd64", "",
                "[BarX.NTamd64]",
                "%Comp%=BarX_Composite, USB\\VID_05AC&PID_8302", "%Comp%=BarX_Composite, USB\\VID_05AC&PID_8600",
                "%Disp%=BarX_Display, USB\\VID_05AC&PID_8302&MI_01", "%Disp%=BarX_Display, USB\\VID_05AC&PID_8600&MI_01", "",
                "; Touch Bar in die zweite USB-Konfiguration (Display + Touch) schalten",
                "[BarX_Composite.NT]", "Include=usb.inf", "Needs=Composite.Dev.NT", "",
                "[BarX_Composite.NT.Services]", "Include=usb.inf", "Needs=Composite.Dev.NT.Services", "",
                "[BarX_Composite.NT.HW]", "AddReg=BarX_Composite_AddReg", "",
                "[BarX_Composite_AddReg]", "HKR,,OriginalConfigurationValue,0x00010001,1", "",
                "; Display-Schnittstelle an WinUSB binden",
                "[BarX_Display.NT]", "Include=winusb.inf", "Needs=WINUSB.NT", "",
                "[BarX_Display.NT.Services]", "Include=winusb.inf", "Needs=WINUSB.NT.Services", "",
                "[BarX_Display.NT.HW]", "AddReg=BarX_Display_AddReg", "",
                "[BarX_Display_AddReg]", "HKR,,DeviceInterfaceGUIDs,0x10000,\"" + g + "\"", "",
                "[Strings]", "Prov=\"BarX\"", "Comp=\"Apple Touch Bar (BarX)\"", "Disp=\"Apple Touch Bar Display (BarX, WinUSB)\"", "" });
        }

        [DllImport("wintrust.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CryptCATCDFOpen(string path, IntPtr err);
        [DllImport("wintrust.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CryptCATCDFEnumMembersByCDFTagEx(IntPtr cdf, IntPtr prevTag, IntPtr err, ref IntPtr member, bool cont, IntPtr reserved);
        [DllImport("wintrust.dll", SetLastError = true)] static extern bool CryptCATCDFClose(IntPtr cdf);

        /// <summary>Erzeugt den Treiberkatalog (.cat) wie MakeCat – über die in Windows eingebaute wintrust.dll.</summary>
        static void MakeCatalog(string dir)
        {
            string cdf = Path.Combine(dir, "barx-touchbar.cdf");
            File.WriteAllText(cdf, string.Join("\r\n", new[] {
                "[CatalogHeader]", "Name=barx-touchbar.cat", "ResultDir=" + dir, "PublicVersion=0x0000001", "EncodingType=0x00010001",
                "CatalogVersion=2", "HashAlgorithms=SHA256", "CATATTR1=0x10010001:OSAttr:2:6.1,2:6.2,2:6.3,2:10.0", "",
                "[CatalogFiles]", "<hash>barx-touchbar.inf=" + Path.Combine(dir, "barx-touchbar.inf"), "" }), Encoding.ASCII);
            string cat = Path.Combine(dir, "barx-touchbar.cat");
            if (File.Exists(cat)) File.Delete(cat);
            IntPtr h = CryptCATCDFOpen(cdf, IntPtr.Zero);
            if (h == IntPtr.Zero) throw new Exception("Katalog konnte nicht angelegt werden (Fehler " + Marshal.GetLastWin32Error() + ")");
            IntPtr tag = IntPtr.Zero, member = IntPtr.Zero;
            while ((tag = CryptCATCDFEnumMembersByCDFTagEx(h, tag, IntPtr.Zero, ref member, true, IntPtr.Zero)) != IntPtr.Zero) { }
            CryptCATCDFClose(h);
            if (!File.Exists(cat)) throw new Exception("Katalog wurde nicht erzeugt");
            Log("Katalog erzeugt: " + cat);
        }

        /// <summary>Zertifikat nur für diesen PC erzeugen, Katalog signieren, Zertifikat vertrauen, privaten Schlüssel löschen.</summary>
        static void SignCatalog(string dir)
        {
            string cat = Path.Combine(dir, "barx-touchbar.cat");
            string ps = string.Join("\r\n", new[] {
                "$ErrorActionPreference = 'Stop'",
                "$subj = '" + CertSubject + "'",
                "foreach ($n in 'Root','TrustedPublisher','My') { $s = New-Object System.Security.Cryptography.X509Certificates.X509Store($n,'LocalMachine'); $s.Open('ReadWrite'); @($s.Certificates | Where-Object { $_.Subject -eq $subj }) | ForEach-Object { $s.Remove($_) }; $s.Close() }",
                "$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $subj -CertStoreLocation Cert:\\LocalMachine\\My -KeyExportPolicy NonExportable -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddYears(30)",
                "$pub = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2(,$cert.RawData)",
                "foreach ($n in 'Root','TrustedPublisher') { $s = New-Object System.Security.Cryptography.X509Certificates.X509Store($n,'LocalMachine'); $s.Open('ReadWrite'); $s.Add($pub); $s.Close() }",
                "$r = Set-AuthenticodeSignature -FilePath '" + cat + "' -Certificate $cert -HashAlgorithm SHA256",
                "Remove-Item -Path ('Cert:\\LocalMachine\\My\\' + $cert.Thumbprint) -DeleteKey",
                "Write-Output ('Signatur: ' + $r.Status + ' / ' + $r.StatusMessage)" });
            string script = Path.Combine(dir, "signieren.ps1");
            File.WriteAllText(script, ps, new UTF8Encoding(true));
            string o = Run("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + script + "\"");
            try { File.Delete(script); } catch { }
            if (o.IndexOf("Signatur: Valid", StringComparison.OrdinalIgnoreCase) < 0) throw new Exception("Signieren fehlgeschlagen: " + o.Trim());
        }

        /// <summary>Experimentell (auf T2/Boot Camp bisher nicht funktionsfähig): Touch Bar über WinUSB ohne Testmodus.</summary>
        public static int InstallWinUsbElevated(int model)
        {
            bool reboot = false;
            try
            {
                Log("=== Touch Bar einrichten (WinUSB, ohne Testmodus) ===");
                Directory.CreateDirectory(TbDir);
                string inf = Path.Combine(TbDir, "barx-touchbar.inf");
                File.WriteAllText(inf, InfText(), Encoding.Unicode);
                MakeCatalog(TbDir);
                SignCatalog(TbDir);
                int pc; Run("pnputil.exe", "/add-driver \"" + inf + "\" /install", out pc);
                if (!PnpOk(pc)) { Log("WinUSB-Paket nicht aufgenommen (pnputil " + pc + ")"); return ErrDriverStore; }
                bool r;
                if (UpdateDriverForPlugAndPlayDevices(IntPtr.Zero, HwComposite(model), inf, INSTALLFLAG_FORCE, out r)) { Log("Touch Bar (Composite) auf BarX umgestellt"); reboot |= r; }
                else Log("Umstellung Composite: Fehler 0x" + Marshal.GetLastWin32Error().ToString("X"));
                for (int i = 0; i < 30; i++)
                {
                    Thread.Sleep(500);
                    if (UpdateDriverForPlugAndPlayDevices(IntPtr.Zero, HwDisplay(model), inf, INSTALLFLAG_FORCE, out r)) { Log("Touch-Bar-Display an WinUSB gebunden"); reboot |= r; break; }
                }
                for (int i = 0; i < 20 && !Check().WinUsbReady; i++) Thread.Sleep(500);
                var st = Check();
                if (st.WinUsbReady) { Log("WinUSB-Schnittstelle bereit"); return 0; }
                Log("Touch-Bar-Display noch nicht sichtbar – Neustart nötig");
                return 3010;
            }
            catch (Exception ex) { Log("FEHLER: " + ex); return 1; }
        }

        static void RemovePackages(string match, bool uninstallDevices)
        {
            string list = Run("pnputil.exe", "/enum-drivers");
            foreach (var block in list.Split(new[] { "\r\n\r\n", "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
                if (block.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var m = System.Text.RegularExpressions.Regex.Match(block, @"oem\d+\.inf", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (m.Success) Run("pnputil.exe", "/delete-driver " + m.Value + (uninstallDevices ? " /uninstall" : "") + " /force");
                }
        }

        static string DrvDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "BarX", "Treiber"); } }
        static readonly string[] DrvFiles = { "DFRDisplayKm.inf", "DFRDisplayKm.sys", "dfrdisplaykm.cat" };

        /// <summary>Läuft im erhöhten Prozess: richtet je nach Gerät das Passende ein.</summary>
        public static int InstallDriverElevated()
        {
            var st = Check();
            Log("=== Einrichtung (Beta V4) – erkannt: " + st.ModelName + " ===");
            if (st.Model == 0) { Log("Keine Touch Bar – kein Treiber, kein Testmodus nötig"); return 0; }
            if (st.Model == 1)
            {
                // T1: zuerst ohne Testmodus (WinUSB) versuchen
                int c = InstallWinUsbElevated(1);
                if (c == 0)
                {
                    string stt; var d = WinUsbDisplay.TryOpen(out stt);
                    if (d != null) { d.Dispose(); MarkWinUsb(true); Log("T1: WinUSB funktioniert – kein Testmodus nötig"); return 0; }
                    Log("T1: WinUSB antwortet nicht (" + stt + ") – Ausweichlösung mit Testmodus");
                    MarkWinUsb(false);
                    return InstallClassic(1);
                }
                if (c == 3010) { Log("T1: WinUSB eingerichtet, Prüfung nach dem Neustart"); return 3010; }
                Log("T1: WinUSB-Einrichtung fehlgeschlagen – Ausweichlösung mit Testmodus");
                return InstallClassic(1);
            }
            return InstallClassic(2);
        }

        /// <summary>Touch-Bar-Treiber DFRDisplayKm (eingebettet) installieren und zuweisen – braucht Testmodus.
        /// Jeder Schritt wird geprüft; ein Fehler bricht ab und liefert einen eigenen Exitcode (siehe Describe).</summary>
        public static int InstallClassic(int model)
        {
            bool reboot = false;
            ClearError();
            try
            {
                Log("--- Treiber DFRDisplayKm (mit Testmodus) für " + (model == 1 ? "T1" : "T2") + " ---");
                // 1) Dateien entpacken
                try
                {
                    Directory.CreateDirectory(DrvDir);
                    var asm = Assembly.GetExecutingAssembly();
                    foreach (var f in DrvFiles)
                        using (var rs = asm.GetManifestResourceStream("drv." + f))
                        {
                            if (rs == null) return Fail(ErrExtract, L.T("Treiberdatei fehlt im Programm: ") + f);
                            using (var fs = File.Create(Path.Combine(DrvDir, f))) rs.CopyTo(fs);
                        }
                }
                catch (Exception ex) { return Fail(ErrExtract, ex.Message); }
                string inf = Path.Combine(DrvDir, "DFRDisplayKm.inf");

                // 2) Testmodus
                if (!Check().TestSigning)
                {
                    int bc; string bo = Run("bcdedit.exe", "/set testsigning on", out bc);
                    if (bc != 0 || !TestSigningConfigured())
                        return Fail(ErrTestMode, L.T("bcdedit meldet Fehler ") + bc + (bo.Trim().Length > 0 ? ": " + bo.Trim() : "") + L.T("\nMeist ist Secure Boot noch an (Startsicherheitsdienstprogramm → „Keine Sicherheit“)."));
                    reboot = true;
                }

                // 3) Treiber in den Treiberspeicher
                int pc; string po = Run("pnputil.exe", "/add-driver \"" + inf + "\" /install", out pc);
                if (!PnpOk(pc) && !Check().DriverInStore)
                    return Fail(ErrDriverStore, L.T("pnputil meldet Fehler ") + pc + (po.Trim().Length > 0 ? ": " + LastLine(po) : ""));
                if (pc == 3010) reboot = true;

                // 4) Zuweisen: Composite + Display-Schnittstelle
                bool r, composite, display = false; int err = 0;
                composite = UpdateDriverForPlugAndPlayDevices(IntPtr.Zero, HwComposite(model), inf, INSTALLFLAG_FORCE, out r);
                if (composite) { Log("Touch Bar (Composite) zugewiesen"); reboot |= r; }
                else { err = Marshal.GetLastWin32Error(); Log("Zuweisung Composite: Fehler 0x" + err.ToString("X")); }
                for (int i = 0; i < 30; i++)
                {
                    Thread.Sleep(500);
                    if (UpdateDriverForPlugAndPlayDevices(IntPtr.Zero, HwDisplay(model), inf, INSTALLFLAG_FORCE, out r)) { Log("Touch-Bar-Display zugewiesen"); reboot |= r; display = true; break; }
                    err = Marshal.GetLastWin32Error();
                }

                // Reste des WinUSB-Versuchs entfernen (Paket + lokales Zertifikat)
                MarkWinUsb(false);
                RemovePackages("barx-touchbar", false);
                Run("powershell.exe", "-NoProfile -NonInteractive -Command \"foreach ($n in 'Root','TrustedPublisher','My') { $s = New-Object System.Security.Cryptography.X509Certificates.X509Store($n,'LocalMachine'); $s.Open('ReadWrite'); @($s.Certificates | Where-Object { $_.Subject -eq '" + CertSubject + "' }) | ForEach-Object { $s.Remove($_) }; $s.Close() }\"");

                for (int i = 0; i < 10 && !Check().DisplayReady; i++) Thread.Sleep(500);
                bool ready = Check().DisplayReady;
                // Ohne erfolgreiche Zuweisung ist ein Neustart nur dann sinnvoll, wenn der Testmodus gerade erst
                // eingeschaltet wurde (dann lädt Windows den Treiber vorher gar nicht).
                if (!ready && !composite && !display && !(reboot && !Check().TestSigning))
                    return Fail(ErrAssign, L.T("Windows meldet Fehler 0x") + err.ToString("X") + L.T(" beim Zuweisen (Touch Bar ") + HwComposite(model) + ").");
                if (!ready) reboot = true;
                Log(reboot ? "Fertig – Neustart nötig" : "Fertig – Touch Bar sofort aktiv");
                return reboot ? NeedReboot : OK;
            }
            catch (Exception ex) { return Fail(ErrUnknown, ex.Message); }
        }

        static string LastLine(string o)
        {
            var l = o.Trim().Split('\n'); return l[l.Length - 1].Trim();
        }

        public static int RestoreClassicElevated() { int m = Check().Model; return InstallClassic(m == 0 ? 2 : m); }

        /// <summary>Läuft im erhöhten Prozess: Windows-Testmodus wieder ausschalten.</summary>
        public static int TestModeOffElevated()
        {
            ClearError();
            try
            {
                Log("=== Testmodus aus ==="); int c; string o = Run("bcdedit.exe", "/set testsigning off", out c);
                if (c != 0) return Fail(ErrTestMode, L.T("bcdedit meldet Fehler ") + c + ": " + o.Trim());
                return NeedReboot;
            }
            catch (Exception ex) { return Fail(ErrUnknown, ex.Message); }
        }

        public static int UninstallDriverElevated()
        {
            try
            {
                ClearError();
                Log("=== Touch-Bar-Treiber entfernen ===");
                RemovePackages("barx-touchbar", true);
                RemovePackages("dfrdisplaykm", true);
                Run("powershell.exe", "-NoProfile -NonInteractive -Command \"foreach ($n in 'Root','TrustedPublisher','My') { $s = New-Object System.Security.Cryptography.X509Certificates.X509Store($n,'LocalMachine'); $s.Open('ReadWrite'); @($s.Certificates | Where-Object { $_.Subject -eq '" + CertSubject + "' }) | ForEach-Object { $s.Remove($_) }; $s.Close() }\"");
                Run("pnputil.exe", "/scan-devices");
                if (Check().DriverInStore) return Fail(ErrRemove, L.T("Das Treiberpaket ist noch in Windows registriert (pnputil /enum-drivers)."));
                return NeedReboot;
            }
            catch (Exception ex) { return Fail(ErrUnknown, ex.Message); }
        }

        public static void Reboot() { try { Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 5 /c \"BarX: Neustart für die Touch Bar\"") { CreateNoWindow = true, UseShellExecute = false }); } catch { } }

        /// <summary>Beendet ältere, noch laufende BarX-Prozesse (z. B. vom Desktop gestartete Versionen).</summary>
        public static void KillOthers()
        {
            int me = Process.GetCurrentProcess().Id;
            foreach (var name in new[] { "BarX", "BarX-neu", "BarX-Setup", "BarX-Update", "BarX-Fotos" })
                foreach (var p in Process.GetProcessesByName(name))
                {
                    if (p.Id == me) continue;
                    try { p.Kill(); p.WaitForExit(3000); } catch { }
                }
        }
    }

    /// <summary>Einrichtungs-Assistent mit Status-Checkliste und einem Knopf für alles.</summary>
    public sealed class SetupForm : Form
    {
        readonly Panel list; readonly Button go, reboot, later; readonly Label info;
        public bool Changed;

        readonly Setup.State forced;
        public SetupForm(Setup.State demo, string msg) : this() { forced = demo; Refresh2(msg); }
        /// <summary>Nur für Fotos: Fehlerzustand mit „Erneut versuchen“ zeigen.</summary>
        public SetupForm(Setup.State demo, string msg, bool failed) : this(demo, msg) { if (failed) { go.Enabled = true; go.Text = L.T("Erneut versuchen"); reboot.Visible = false; } }

        public SetupForm()
        { Load += (o_, e_) => L.Form(this);
            AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi;
            Text = L.T("BarX – Touch Bar einrichten"); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen; BackColor = Color.FromArgb(24, 24, 28); ForeColor = Color.White;
            Font = new Font("Segoe UI", 10); ClientSize = new Size(640, 520); TopMost = true;
            Controls.Add(new Label { Text = L.T("Touch Bar einrichten"), Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(20, 14), AutoSize = true });
            Controls.Add(new Label { Text = L.T("BarX erkennt dein Gerät und richtet nur ein, was nötig ist (Treiber im Programm enthalten).\nDu bestätigst höchstens einmal die Administrator-Abfrage."), Location = new Point(22, 52), Size = new Size(600, 48), ForeColor = Color.Gainsboro });
            list = new Panel { Location = new Point(20, 104), Size = new Size(600, 250) };
            Controls.Add(list);
            info = new Label { Location = new Point(22, 360), Size = new Size(600, 96), ForeColor = Color.FromArgb(255, 214, 10) };
            Controls.Add(info);
            go = MakeButton(L.T("Alles einrichten"), new Point(20, 462), 220, Color.FromArgb(10, 110, 220));
            reboot = MakeButton(L.T("Jetzt neu starten"), new Point(250, 462), 180, Color.FromArgb(48, 150, 70));
            later = MakeButton(L.T("Schließen"), new Point(440, 462), 180, Color.FromArgb(60, 60, 66));
            go.Click += (a, b) => DoAll();
            reboot.Click += (a, b) => { Setup.Reboot(); Close(); };
            later.Click += (a, b) => Close();
            Refresh2(null);
        }

        Button MakeButton(string t, Point p, int w, Color c)
        {
            var b = new Button { Text = t, Location = p, Size = new Size(w, 42), FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Color.White, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) };
            b.FlatAppearance.BorderSize = 0; Controls.Add(b); return b;
        }

        void Row(int i, int ok, string title, string detail)
        {
            // nach dem Laden hinzugefügte Zeilen selbst an die Skalierung anpassen
            float k = list.Width / 600f; Func<float, int> K = v => (int)Math.Round(v * k);
            int y = K(i * 50);
            list.Controls.Add(new Label { Text = ok == 1 ? "✔" : ok == 0 ? "✖" : "?", Font = new Font("Segoe UI", 15, FontStyle.Bold), ForeColor = ok == 1 ? Color.FromArgb(48, 209, 88) : ok == 0 ? Color.FromArgb(255, 69, 58) : Color.FromArgb(255, 214, 10), Location = new Point(0, y), Size = new Size(K(34), K(34)) });
            list.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 11, FontStyle.Bold), Location = new Point(K(38), y), Size = new Size(K(560), K(24)), AutoEllipsis = true });
            list.Controls.Add(new Label { Text = detail, ForeColor = Color.Silver, Location = new Point(K(38), y + K(24)), Size = new Size(K(560), K(24)), AutoEllipsis = true });
        }

        void Refresh2(string msg)
        {
            var s = forced ?? Setup.Check();
            list.Controls.Clear();
            Row(0, s.Installed ? 1 : 0, L.T("BarX installiert"), s.Installed ? L.T("Startmenü, Desktop-Verknüpfung, startet mit Windows") : L.T("wird nach ") + Setup.InstallDir + L.T(" kopiert"));
            Row(1, s.Model == 0 ? 2 : 1, L.T("Gerät: ") + s.ModelName, s.Model == 2 ? L.T("Touch Bar braucht den freien Treiber (mit Testmodus)") : s.Model == 1 ? L.T("zuerst ohne Testmodus – Testmodus nur als Ausweichlösung") : L.T("BarX läuft im Vorschau-Modus – kein Treiber, kein Testmodus nötig"));
            if (s.Model == 0)
            {
                info.Text = (msg ?? "").Trim();
                go.Enabled = !s.Installed; go.Text = L.T("BarX installieren"); reboot.Visible = false;
                return;
            }
            if (s.Model == 2 || !s.WinUsbWorks)
            {
                Row(2, s.SecureBoot == 0 ? 1 : s.SecureBoot == 1 ? 0 : 2, L.T("Secure Boot aus"), s.SecureBoot == 0 ? L.T("in Ordnung") : s.SecureBoot == 1 ? L.T("muss im Startsicherheitsdienstprogramm aus (siehe unten)") : s.Model == 1 ? L.T("nur nötig, falls die Ausweichlösung greift") : L.T("nicht ermittelbar – wird nach dem Neustart geprüft"));
                Row(3, s.TestSigning ? 1 : (s.Model == 1 ? 2 : 0), L.T("Windows-Testmodus"), s.TestSigning ? "aktiv" : s.Model == 1 ? L.T("wird nur eingeschaltet, falls ohne Testmodus nicht klappt") : L.T("wird eingeschaltet (nötig für den freien Treiber)"));
            }
            else
            {
                Row(2, 1, L.T("Ohne Testmodus"), L.T("Touch Bar läuft über den Windows-Standardtreiber (WinUSB)"));
                Row(3, 1, L.T("Secure Boot"), L.T("darf an bleiben"));
            }
            Row(4, s.DisplayReady ? 1 : 0, L.T("Touch Bar als Display aktiv"), s.DisplayReady ? L.T("fertig – BarX zeichnet direkt auf die Leiste") : (s.DriverInStore || s.WinUsbReady) ? L.T("Treiber neu zuweisen oder neu starten") : L.T("folgt nach der Einrichtung"));
            string t = msg ?? "";
            if (s.SecureBoot == 1 && s.NeedsTestMode) t += L.T("\nSecure Boot ausschalten: Mac neu starten und Cmd+R halten → Dienstprogramme → Startsicherheitsdienstprogramm → „Keine Sicherheit“.");
            info.Text = t.Trim();
            go.Enabled = !(s.Installed && s.DisplayReady);
            go.Text = (s.DriverInStore || s.WinUsbReady) && !s.DisplayReady ? L.T("Treiber neu zuweisen") : L.T("Alles einrichten");
            reboot.Visible = (s.DriverInStore || s.WinUsbReady) && !s.DisplayReady;
        }

        void DoAll()
        {
            bool failed = false, needReboot = false;
            Cursor = Cursors.WaitCursor; go.Enabled = false; Changed = true;
            string msg = "";
            try { Setup.InstallApp(); } catch (Exception ex) { msg += L.T("Installation: ") + ex.Message + "\n"; }
            var s = Setup.Check();
            if (s.Model == 0) { msg += L.T("BarX ist installiert. Ohne Touch Bar zeigt das Vorschaufenster die Leiste auf dem Bildschirm."); }
            else if (!s.DisplayReady)
            {
                int code = Setup.RunElevated("--treiber-installieren");
                string err = Setup.Describe(code);
                if (err != null) { failed = true; msg += err; }
                else if (code == Setup.NeedReboot) { needReboot = true; msg += L.T("Treiber installiert. Jetzt neu starten – danach ist die Touch Bar aktiv (falls sie schwarz bleibt: ein zweites Mal neu starten)."); }
                else msg += L.T("Treiber installiert und aktiv!");
            }
            Cursor = Cursors.Default;
            Refresh2(msg);
            if (failed) { go.Enabled = true; go.Text = L.T("Erneut versuchen"); reboot.Visible = false; }
            else if (needReboot) reboot.Visible = true;
        }
    }
}
