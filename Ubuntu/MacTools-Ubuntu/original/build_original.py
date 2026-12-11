"""Build the Windows sources, substituting only their platform entry points."""
import os
import subprocess
from pathlib import Path
from bootstrap import BASE, prepare, runtime
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]


def between(s, start, end, new):
    first = s.index(start)
    last = s.index(end, first)
    return s[:first] + new + s[last:]


def method(s, name, body):
    # The following platform methods have balanced C# blocks and no braces in string literals.
    start = s.index('{', s.index(name))
    depth = 1
    for end in range(start + 1, len(s)):
        depth += (s[end] == '{') - (s[end] == '}')
        if not depth:
            return s[:start + 1] + ' ' + body + ' ' + s[end:]
    raise ValueError(name)


def adapt_bar(name, s):
    if name == 'Lang.cs':
        s=s.replace('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BarX", "settings.json")','Settings.FilePath')
    if name == 'Tools.cs':
        s=method(s,'void ReadOutlook()', 'outlook=LinuxDisplay.Calendar.Select(it=>new Ev { Title=it.title, A=DateTimeOffset.FromUnixTimeSeconds(it.start).LocalDateTime, B=DateTimeOffset.FromUnixTimeSeconds(it.end).LocalDateTime, Outlook=true }).ToList();')
        s=s.replace('if (E.Current == this && Now > nextOl) { nextOl = Now + 300; w.Post(ReadOutlook); }','if (E.Current == this && Now > nextOl) { nextOl = Now + 1; ReadOutlook(); }')
        s=s.replace('Outlook wird automatisch gelesen','der GNOME-Kalender wird automatisch gelesen')
        start=s.index('public sealed partial class ColorPicker')
        s=s[:start]+method(s[start:],'void Tick(float dt)', 'cur=LinuxDisplay.ScreenColor(fingerX.HasValue ? (fingerX.Value-(CX+560))/(Bar.W-CX-566) : LinuxDisplay.Pointer);')
        s=between(s,'            var ps = SystemInformation.PowerStatus;', '            var br =', '            float bat = LinuxDisplay.Battery; bool charging = LinuxDisplay.Charging;\n')
    if name == 'Bar.cs':
        s=s.replace('"Segoe UI Semibold"', '"Selawik Semibold"').replace('"Segoe UI"', '"Selawik"').replace('"Segoe UI Emoji"', '"Noto Color Emoji"').replace('iconFamily = "Segoe MDL2 Assets";','iconFamily = "BarX Fluent";')
    if name == 'Engine.cs':
        # libgdiplus leaves the source rectangle at its original width for the
        # GDI+ rectangle/rectangle overload. Scale the entire layer around CX.
        s = s.replace('g.DrawImage(layer, new Rectangle(Bar.CX, 0, Dock.Left - Bar.CX, Bar.H), new Rectangle(Bar.CX, 0, Bar.W - Bar.CX, Bar.H), GraphicsUnit.Pixel);',
            'float scale=(Dock.Left-Bar.CX)/(float)(Bar.W-Bar.CX); g.SetClip(new Rectangle(Bar.CX,0,Dock.Left-Bar.CX,Bar.H)); g.DrawImage(layer,new RectangleF(Bar.CX*(1-scale),0,Bar.W*scale,Bar.H)); g.ResetClip();')
        s = method(s, 'void ConnectDevices()', 'if (Display == null) Display = new LinuxDisplay(); DisplayStatus = "Ubuntu · appletbdrm"; TouchStatus = "Multitouch";')
        s = between(s, '            powerChanged =', '            clip =', '')
        s = s.replace('void OnKey(KeyInfo k)', 'public void OnKey(KeyInfo k)')
        s = s.replace('Display == null || Touch == null', 'Display == null')
    if name == 'Forms.cs':
        s = s.replace('{ Checked =', '{ Tag = "toggle", Checked =')
        s = s.replace('m.Items.Add(L.T("Vorschau anzeigen"), null, (a, b) => ShowPreview());',
                      'm.Items.Add(L.T("Vorschau anzeigen"), null, (a, b) => ShowPreview()).Tag = "preview";')
        s = s.replace('var modes = new ToolStripMenuItem(L.T("Modus"));',
                      'var modes = new ToolStripMenuItem(L.T("Modus")) { Tag = "mode" };')
        s = s.replace('new ToolStripMenuItem("BarX Beta V4.5") { Enabled = false }',
                      'new ToolStripMenuItem("BarX Beta V4.5") { Tag = "about", Enabled = false }')
        s = s.replace('m.Items.Add(L.T("Beenden"), null, (a, b) => Quit());',
                      'm.Items.Add(L.T("Beenden"), null, (a, b) => Quit()).Tag = "quit";')
        s = between(s, '            // Neuere BarX', '            var s = Settings.Load();', '')
        s = between(s, '            var st = Setup.Check();', '        string lastSaveMsg', '            LinuxDisplay.Listen(e, ShowPreview, Quit);\n        }\n\n')
        s = s.replace('Visible = true };', 'Visible = false };')
        s = s.replace('if (old != null) old.Dispose();', 'LinuxDisplay.Menu(m); if (old != null) old.Dispose();')
        s = between(s, '            m.Items.Add(L.T("Touch Bar einrichten', '            var lang =', '            m.Items.Add(L.T("Touch Bar einrichten …"), null, (a,b) => LinuxDisplay.Action("setup"));\n')
        s = s.replace('Setup.SetAutostart(!Setup.IsAutostart())', 'LinuxDisplay.ToggleAutostart()').replace('Setup.IsAutostart()', 'LinuxDisplay.Autostart').replace('Mit Windows starten','Mit Ubuntu starten')
        s = s.replace('System.Diagnostics.Process.Start(Application.ExecutablePath);', 'LinuxDisplay.Action("restart");')
        import re
        s = re.sub(r'System.Diagnostics.Process.Start\("notepad.exe", .*? \+ (\w+(?:\.\w+)+) \+ .*?\);', r'LinuxDisplay.Action("edit", \1);', s)
    if name == 'Services.cs':
        s = method(s, 'object Active(string progId)', 'return null;')
        s = method(s, 'void Poll(double now)', '')
        for signature, action in [('Go(int n)','"go", n'), ('Next()','"next"'), ('Prev()','"prev"'), ('Black()','"black"')]:
            s = method(s, 'public void '+signature, 'LinuxDisplay.Action("presentation", '+action+');')
        s = method(s, 'List<string> ActiveApps()', 'return new List<string>(LinuxDisplay.MicApps);')
        s = method(s, 'public void Update()', 'Cpu = LinuxDisplay.Cpu; Ram = LinuxDisplay.Ram;')
    if name == 'SystemControls.cs':
        s = s.replace('using System.Management;', '')
        for key in ['Screen','Keyboard']:
            s = method(s, 'void Adjust'+key+'(int delta)', 'LinuxDisplay.Action("brightness", "'+key.lower()+'", delta);')
    if name == 'Input.cs':
        s = s.replace('static KeyInfo Make(', 'internal static KeyInfo Make(')
        for name_, action in [('Tap(int vk)','"keys", new int[]{vk}'), ('Combo(params int[] vks)','"keys", vks'), ('Type(string text)','"type", text'), ('Wheel(int delta, bool horizontal = false)','"wheel", delta, horizontal')]:
            s = method(s,'public static void '+name_,'LinuxDisplay.Action('+action+');')
        s = method(s,'string ForegroundTitle()', 'return LinuxDisplay.Title;')
        s = method(s,'string ForegroundProcess()', 'return LinuxDisplay.Foreground;')
    if name == 'MediaPlayer.cs':
        s = method(s, 'void Start()', '')
        s = method(s, 'void Transport(string action)', 'LinuxDisplay.Action("media", action);')
        s = method(s, 'void Seek(double fraction)', 'if (State.CanSeek) LinuxDisplay.Action("seek", fraction); else Say("Dieser Player bietet keine Zeitleiste an.");')
    if name == 'Settings.cs':
        s = s.replace('Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BarX")', 'Environment.GetEnvironmentVariable("BARX_SETTINGS")')
    if name == 'Engine.cs':
        s=s.replace('void Loop()', 'internal void Loop()').replace('            double now = Now;\n            if (now - lastFrame','            if (stopped) return;\n            double now = Now;\n            if (now - lastFrame').replace('public void Dispose()\n        {\n            timer.Stop();', 'bool stopped; public void Dispose()\n        {\n            if(stopped) return; stopped=true; timer.Stop();')
        s=s.replace('            Current = m;', '            Current = m; LinuxDisplay.Action("current", m.Id);')
        s = s.replace('Native.timeBeginPeriod(1);','').replace('Native.timeEndPeriod(1);','')
        s = between(s,'            clip = new ClipWatcher','            Mode start','')
        s = s.replace('public void ApplyChromeLayout()', 'public void NotifyClipboard() { var evt=ClipboardChanged; if (evt!=null) evt(); }\n        public void ApplyChromeLayout()')
        s = s.replace('catch (Exception ex) { g.ResetClip();','catch (Exception ex) { LinuxDisplay.RenderFailures++; Console.Error.WriteLine(Current.Id + ": " + ex); g.ResetClip();')
    if name == 'Forms.cs':
        s = s.replace('Icon = MakeIcon(), Text =', 'Text =').replace('TopMost = true; DoubleBuffered', 'ShowInTaskbar=false; TopMost = true; DoubleBuffered')
        s = s.replace('LinuxDisplay.Listen(e, ShowPreview, Quit);','LinuxDisplay.Listen(e, ShowPreview, Quit, BuildMenu);')
    if name == 'Settings.cs':
        s = method(s, 'byte[] Dpapi(byte[] data, bool protect)', 'return protect ? System.Security.Cryptography.ProtectedData.Protect(data,null,System.Security.Cryptography.DataProtectionScope.CurrentUser) : System.Security.Cryptography.ProtectedData.Unprotect(data,null,System.Security.Cryptography.DataProtectionScope.CurrentUser);')
    if name == 'Native.cs':
        for sig,body in [('short GetAsyncKeyState(int vk)','return 0;'),('uint GetClipboardSequenceNumber()','return LinuxDisplay.ClipboardSerial;'),('IntPtr GetForegroundWindow()','return new IntPtr((LinuxDisplay.Title+" "+LinuxDisplay.Foreground).GetHashCode());'),('bool GetCursorPos(out System.Drawing.Point p)','p=System.Windows.Forms.Cursor.Position; return true;')]:
            s=s.replace('[DllImport("user32.dll")] public static extern '+sig+';', 'public static '+sig+' { '+body+' }')
    if name == 'MusicMidi.cs':
        s=method(s,'void Ensure(double now)', 'string route = settings().MidiOutputPort + "|" + settings().MidiInputPort; if(route!=lastRoute) { lastRoute=route; LinuxDisplay.Action("route",settings().MidiOutputPort,settings().MidiInputPort); }')
        s=s.replace('public readonly MidiNotes Notes;', 'string lastRoute; public readonly MidiNotes Notes;')
        s=method(s,'void Send(int packed)', 'if(settings().MidiOutputPort!="-off-") LinuxDisplay.Action("midi",packed);')
        s=s.replace('return output != null;', 'return LinuxDisplay.MidiOutput && settings().MidiOutputPort!="-off-";').replace('return input != null;', 'return LinuxDisplay.MidiInput;').replace('output == null ? L.T("Kein MIDI-Ausgang") : output.Name', 'string.IsNullOrEmpty(settings().MidiOutputPort) ? "BarX Linux" : settings().MidiOutputPort')
        s=method(s,'string[] Ports()', 'return LinuxDisplay.Ports;')
    if name == 'Dj.cs':
        s=method(s,'string[] Ports()', 'return LinuxDisplay.Ports;')
        s=s.replace('[DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern short VkKeyScanW(char c);','static short VkKeyScanW(char c) { return char.IsLetterOrDigit(c) ? (short)char.ToUpperInvariant(c) : (short)-1; }')
        s=method(s,'bool Focus(DjApp app)', 'return app!=null && Find(Sim.ForegroundProcess())==app;')
    if name == 'Fun.cs':
        start=s.index('public sealed partial class Ambilight')
        tail=between(s[start:],'            var scr = Screen.PrimaryScreen;', '                float r = c.R,', '            for(int i=0;i<N;i++) { var c=LinuxDisplay.ScreenColor((i+.5f)/N);\n')
        s=s[:start]+tail
        s=method(s,'string FindTitle()', 'return LinuxDisplay.MediaTitle;')
    if name == 'Services.cs':
        s=method(s,'void Scan()', '')
    if name == 'Audio.cs':
        s=method(s,'public bool Start()', 'dev=Pulse.Open(false,Rate,null); if(dev==IntPtr.Zero) return false; run=true; th=new Thread(Loop) {IsBackground=true}; th.Start(); return true;')
        s=method(s,'void Loop()', 'var samples=new float[256]; int error; try { while(run) { Array.Clear(samples,0,samples.Length); fill(samples); if(Pulse.pa_simple_write(dev,samples,(UIntPtr)(samples.Length*4),out error)<0) break; } } finally { Pulse.pa_simple_free(dev); }')
        a=s.index('public sealed class Loopback')
        s=s[:a]+method(s[a:],'void Loop()', 'var dev=Pulse.Open(true,SampleRate,"@DEFAULT_MONITOR@"); if(dev==IntPtr.Zero) { Error="PipeWire-Monitor nicht verfügbar"; return; } var samples=new float[512]; int error; try { while(run && Pulse.pa_simple_read(dev,samples,(UIntPtr)(samples.Length*4),out error)==0) lock(lk) { foreach(float sample in samples) { ring[w]=sample; w=(w+1)%ring.Length; } } } finally { Pulse.pa_simple_free(dev); }')
        s=between(s,'            public bool Ok','        /// <summary>Pegel','            public bool Ok {get {return true;}} public float Peak {get {return LinuxDisplay.MicPeak;}} public bool Muted {get {return LinuxDisplay.Muted;} set {LinuxDisplay.Action("micmute",value);}}\n        }\n')
        s=method(s,'float OutputPeak()', 'return LinuxDisplay.OutputPeak;')
    return s


def build():
    prepare()
    mono, refs, env = runtime()
    src = ROOT/'BarX/Quellcode/src'
    target = BASE/'apps/BarX'
    target.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory(dir=target) as tmp:
        tmp=Path(tmp)
        files=[]
        for source in sorted(src.rglob('*.cs')):
            original=source.read_text(encoding='utf-8-sig')
            code=adapt_bar(source.name,original)
            if code!=original:
                source=tmp/source.name
                source.write_text(code)
            files.append(str(source))
        names=['mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Web.Extensions','Microsoft.CSharp','Accessibility','System.Security','System.Xml']
        compiler=[mono,str(refs/'mcs.exe'),'-unsafe','-optimize+','-noconfig','-nostdlib','-main:BarX.LinuxDisplay','-out:'+str(tmp/'BarX.dll')]
        langs=src.parent/'lang'
        subprocess.run(compiler+['-r:'+str(refs/(name+'.dll')) for name in names]+['-resource:'+str(f)+','+f.name for f in langs.glob('lang.*.txt')]+files+[str(HERE/'LinuxDisplay.cs'),str(HERE/'Pulse.cs')],env=env,check=True)
        (tmp/'BarX.dll').replace(target/'BarX.dll')


if __name__=='__main__':
    build()
