using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace BarX
{
    /// <summary>Eigener STA-Thread für COM-Aufrufe (PowerPoint, UI Automation), damit die Leiste nie hängt.</summary>
    public sealed class StaWorker
    {
        readonly BlockingCollection<Action> q = new BlockingCollection<Action>();
        public StaWorker(string name)
        {
            var t = new Thread(() => { foreach (var a in q.GetConsumingEnumerable()) { try { a(); } catch { } } }) { IsBackground = true, Name = name };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }
        public void Post(Action a) { if (q.Count < 50) q.Add(a); }
        public int Pending { get { return q.Count; } }
    }

    public static class Com
    {
        public static object Active(string progId)
        {
            try { return Marshal.GetActiveObject(progId); } catch { return null; }
        }
        public static void Release(object o) { try { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); } catch { } }
    }

    /// <summary>Liest den Zustand einer laufenden PowerPoint-Bildschirmpräsentation (über COM, ohne PowerPoint offen zu halten).</summary>
    public sealed class PowerPoint
    {
        readonly StaWorker w = new StaWorker("PowerPoint");
        public volatile bool Active; public volatile int Slide, Total;
        public string Name = "", Notes = "";
        public readonly ConcurrentDictionary<int, Bitmap> Thumbs = new ConcurrentDictionary<int, Bitmap>();
        string thumbsFor = ""; double nextPoll;

        public void Poll(double now)
        {
            if (now < nextPoll || w.Pending > 2) return;
            nextPoll = now + 0.6;
            w.Post(Read);
        }

        void Read()
        {
            dynamic app = null, wins = null, win = null, view = null, pres = null, slides = null;
            try
            {
                app = Com.Active("PowerPoint.Application");
                if (app == null) { Active = false; return; }
                wins = app.SlideShowWindows;
                if ((int)wins.Count == 0) { Active = false; return; }
                win = wins.Item(1); view = win.View; pres = win.Presentation; slides = pres.Slides;
                Slide = (int)view.CurrentShowPosition; Total = (int)slides.Count;
                string name = (string)pres.FullName;
                Notes = ReadNotes(slides, Slide);
                Active = true;
                if (name + Total != thumbsFor) { thumbsFor = name + Total; Name = (string)pres.Name; ExportThumbs(slides, Total); }
            }
            catch { Active = false; }
            finally { Com.Release(slides); Com.Release(pres); Com.Release(view); Com.Release(win); Com.Release(wins); Com.Release(app); }
        }

        static string ReadNotes(dynamic slides, int index)
        {
            dynamic s = null, np = null, shapes = null;
            try
            {
                s = slides.Item(index); np = s.NotesPage; shapes = np.Shapes;
                var sb = new StringBuilder();
                for (int i = 1; i <= (int)shapes.Count; i++)
                {
                    dynamic sh = shapes.Item(i);
                    try
                    {
                        if ((int)sh.PlaceholderFormat.Type == 2 && (bool)(sh.HasTextFrame != 0))
                            sb.Append((string)sh.TextFrame.TextRange.Text);
                    }
                    catch { }
                    Com.Release(sh);
                }
                return sb.ToString().Replace("\r", "  ").Replace("\n", "  ").Trim();
            }
            catch { return ""; }
            finally { Com.Release(shapes); Com.Release(np); Com.Release(s); }
        }

        void ExportThumbs(dynamic slides, int total)
        {
            foreach (var b in Thumbs.Values) b.Dispose();
            Thumbs.Clear();
            string dir = Path.Combine(Path.GetTempPath(), "BarX-Folien");
            Directory.CreateDirectory(dir);
            for (int i = 1; i <= Math.Min(total, 200); i++)
            {
                dynamic s = null;
                try
                {
                    s = slides.Item(i);
                    string f = Path.Combine(dir, i + ".png");
                    s.Export(f, "PNG", 192, 108);
                    using (var src = new Bitmap(f)) Thumbs[i] = new Bitmap(src, 96, 54);
                }
                catch { }
                finally { Com.Release(s); }
            }
        }

        public void Go(int n) { w.Post(() => View(v => v.GotoSlide(n))); }
        public void Next() { w.Post(() => View(v => v.Next())); }
        public void Prev() { w.Post(() => View(v => v.Previous())); }
        public void Black() { w.Post(() => View(v => { v.State = ((int)v.State == 3) ? 1 : 3; })); }

        static void View(Action<dynamic> a)
        {
            dynamic app = null, wins = null, win = null, view = null;
            try
            {
                app = Com.Active("PowerPoint.Application"); if (app == null) return;
                wins = app.SlideShowWindows; if ((int)wins.Count == 0) return;
                win = wins.Item(1); view = win.View; a(view);
            }
            catch { }
            finally { Com.Release(view); Com.Release(win); Com.Release(wins); Com.Release(app); }
        }
    }

    /// <summary>Erkennt, welche Apps gerade das Mikrofon benutzen (Windows-Datenschutz-Protokoll in der Registry).</summary>
    public static class MicUsage
    {
        const string Root = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone";

        public static List<string> ActiveApps()
        {
            var r = new List<string>();
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(Root))
                {
                    if (k == null) return r;
                    foreach (var sub in k.GetSubKeyNames())
                    {
                        using (var sk = k.OpenSubKey(sub))
                        {
                            if (sk == null) continue;
                            if (sub == "NonPackaged")
                            {
                                foreach (var app in sk.GetSubKeyNames())
                                    using (var ak = sk.OpenSubKey(app)) if (InUse(ak)) r.Add(Friendly(app.Substring(app.LastIndexOf('#') + 1)));
                            }
                            else if (InUse(sk)) r.Add(Friendly(sub.Split('_')[0]));
                        }
                    }
                }
            }
            catch { }
            r.RemoveAll(s => s.IndexOf("BarX", StringComparison.OrdinalIgnoreCase) >= 0);
            return r;
        }

        static bool InUse(RegistryKey k)
        {
            if (k == null) return false;
            object stop = k.GetValue("LastUsedTimeStop"), start = k.GetValue("LastUsedTimeStart");
            return stop is long && (long)stop == 0 && start is long && (long)start != 0;
        }

        static string Friendly(string s)
        {
            string l = s.ToLowerInvariant();
            if (l.Contains("teams")) return "Teams";
            if (l.Contains("zoom")) return "Zoom";
            if (l.Contains("discord")) return "Discord";
            if (l.Contains("skype")) return "Skype";
            if (l.Contains("webex")) return "Webex";
            if (l.Contains("slack")) return "Slack";
            if (l.Contains("chrome") || l.Contains("msedge") || l.Contains("firefox") || l.Contains("opera") || l.Contains("brave")) return "Browser";
            if (l.EndsWith(".exe")) s = s.Substring(0, s.Length - 4);
            return s;
        }
    }

    /// <summary>HTTP + JSON ohne externe Bibliotheken.</summary>
    public static class Net
    {
        static Net() { try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288; } catch { try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { } } }

        public static string Get(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "BarX/0.1 (TouchBar app)"; req.Timeout = 10000;
            using (var resp = req.GetResponse()) using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
        }

        public static string Post(string url, string json, Dictionary<string, string> headers)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST"; req.ContentType = "application/json"; req.Timeout = 60000;
            foreach (var h in headers) req.Headers[h.Key] = h.Value;
            var b = Encoding.UTF8.GetBytes(json);
            using (var s = req.GetRequestStream()) s.Write(b, 0, b.Length);
            try
            {
                using (var resp = req.GetResponse()) using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
            }
            catch (WebException ex)
            {
                if (ex.Response != null) using (var sr = new StreamReader(ex.Response.GetResponseStream())) throw new Exception(sr.ReadToEnd());
                throw;
            }
        }

        public static object Json(string s) { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(s); }
        public static string ToJson(object o) { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(o); }

        /// <summary>Navigiert in geparstem JSON: Path(obj, "a", 0, "b").</summary>
        public static object At(object o, params object[] path)
        {
            foreach (var p in path)
            {
                if (o == null) return null;
                if (p is string) { var d = o as Dictionary<string, object>; object v; o = d != null && d.TryGetValue((string)p, out v) ? v : null; }
                else { var a = o as object[]; int i = (int)p; o = a != null && i < a.Length ? a[i] : null; }
            }
            return o;
        }
        public static double Num(object o) { try { return Convert.ToDouble(o, System.Globalization.CultureInfo.InvariantCulture); } catch { return double.NaN; } }
    }

    /// <summary>CPU-, RAM- und Akkuwerte.</summary>
    public sealed class SysInfo
    {
        ulong lastIdle, lastTotal;
        public float Cpu, Ram;
        public void Update()
        {
            Native.FILETIME i, k, u;
            if (Native.GetSystemTimes(out i, out k, out u))
            {
                ulong idle = i.Value, total = k.Value + u.Value;
                if (lastTotal != 0 && total > lastTotal) Cpu = Bar.Clamp01(1f - (float)(idle - lastIdle) / (total - lastTotal));
                lastIdle = idle; lastTotal = total;
            }
            var m = new Native.MEMORYSTATUSEX();
            if (Native.GlobalMemoryStatusEx(m)) Ram = m.dwMemoryLoad / 100f;
        }
    }

    /// <summary>
    /// Liest Windows-Benachrichtigungen (Toasts) per UI Automation mit – dazu zählen auch Handy-Meldungen über "Smartphone-Link".
    /// UI Automation wird zur Laufzeit per Reflection geladen (UIAutomationClient aus .NET Framework).
    /// </summary>
    public sealed class Notifications
    {
        public sealed class Item { public string App, Text; public DateTime Time; }
        public readonly List<Item> Items = new List<Item>();
        public string Error = "";
        readonly StaWorker w = new StaWorker("UIA");
        readonly HashSet<string> seen = new HashSet<string>();
        Type aeType, condType, scopeType; double next;

        public void Poll(double now)
        {
            if (now < next || w.Pending > 1) return;
            next = now + 1.0;
            w.Post(Scan);
        }

        void Scan()
        {
            try
            {
                if (aeType == null)
                {
                    var asm = Assembly.Load("UIAutomationClient, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35");
                    var types = Assembly.Load("UIAutomationTypes, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35");
                    aeType = asm.GetType("System.Windows.Automation.AutomationElement");
                    condType = asm.GetType("System.Windows.Automation.Condition");
                    scopeType = types.GetType("System.Windows.Automation.TreeScope");
                }
                var hwnds = new List<IntPtr>();
                Native.EnumWindows((h, l) =>
                {
                    if (!Native.IsWindowVisible(h)) return true;
                    string cls = Native.WindowClass(h);
                    if (cls == "Windows.UI.Core.CoreWindow")
                    {
                        string t = Native.WindowTitle(h);
                        if (t.IndexOf("Benachrichtigung", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("Notification", StringComparison.OrdinalIgnoreCase) >= 0) hwnds.Add(h);
                    }
                    return true;
                }, IntPtr.Zero);
                if (hwnds.Count == 0) return;
                object trueCond = condType.GetField("TrueCondition").GetValue(null);
                object scope = Enum.Parse(scopeType, "Descendants");
                var fromHandle = aeType.GetMethod("FromHandle");
                foreach (var h in hwnds)
                {
                    dynamic el = fromHandle.Invoke(null, new object[] { h });
                    dynamic all = el.FindAll((dynamic)scope, (dynamic)trueCond);
                    var parts = new List<string>();
                    int n = all.Count;
                    for (int i = 0; i < n && i < 60; i++)
                    {
                        string name = all[i].Current.Name;
                        if (!string.IsNullOrWhiteSpace(name) && !parts.Contains(name) && name.Length < 400) parts.Add(name);
                    }
                    if (parts.Count == 0) continue;
                    string text = string.Join(" · ", parts);
                    if (seen.Contains(text)) continue;
                    seen.Add(text);
                    lock (Items)
                    {
                        Items.Insert(0, new Item { App = parts[0], Text = text, Time = DateTime.Now });
                        if (Items.Count > 30) Items.RemoveAt(Items.Count - 1);
                    }
                }
            }
            catch (Exception ex) { Error = ex.Message; }
        }

        public void Demo(string app, string text) { lock (Items) Items.Insert(0, new Item { App = app, Text = text, Time = DateTime.Now }); }
    }
}
