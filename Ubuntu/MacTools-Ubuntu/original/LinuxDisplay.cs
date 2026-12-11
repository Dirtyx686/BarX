using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Threading;
using System.Windows.Forms;

namespace BarX
{
    // Private parent/child pipes. Every frame is exactly Bar.W * Bar.H BGRA pixels.
    public sealed class LinuxDisplay : IBarDisplay
    {
        static readonly Stream Output = Console.OpenStandardOutput();
        static readonly Dictionary<int, ToolStripItem> Items = new Dictionary<int, ToolStripItem>();
        static readonly object OutputGate = new object();
        public static string[] MicApps = Array.Empty<string>();
        public static float Cpu, Ram;
        public static string Title = "", Foreground = "";
        public static bool Autostart = Environment.GetEnvironmentVariable("BARX_AUTOSTART") == "1";
        public static void ToggleAutostart() { Autostart = !Autostart; Action("autostart", Autostart); }
        public string Kind => "appletbdrm";
        public event Action<bool> FnChanged;
        public void Clear() => Submit(new byte[Bar.W * Bar.H * 4]);
        public void Dispose() { }
        public void SetBrightness(int level) => Action("barlight", level);
        public void Submit(byte[] pixels)
        {
            lock (OutputGate) { Output.WriteByte((byte)'F'); Output.Write(pixels,0,pixels.Length); Output.Flush(); }
        }
        public static void Action(string op, params object[] args)
        {
            var bytes = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new { op, args }));
            lock (OutputGate) { Output.WriteByte((byte)'A'); Output.Write(bytes,0,bytes.Length); Output.WriteByte(10); Output.Flush(); }
        }
        public static void Menu(ContextMenuStrip menu)
        {
            Items.Clear();
            Action("menu", (object)Collect(menu.Items));
        }
        static object[] Collect(ToolStripItemCollection group)
        {
            return group.Cast<ToolStripItem>().Select(item =>
            {
                int id = Items.Count;
                Items[id] = item;
                var m = item as ToolStripMenuItem;
                return (object)new { id, text=item.Text, enabled=item.Enabled, check=m != null && m.Checked, role=item.Tag as string ?? "",
                    separator=item is ToolStripSeparator, children=m == null ? new object[0] : Collect(m.DropDownItems) };
            }).ToArray();
        }
        public class CalendarEvent { public string title; public long start,end; }
        public static CalendarEvent[] Calendar=new CalendarEvent[0];
        public static bool MidiOutput,MidiInput;
        public static byte[] ScreenRow = new byte[0];
        public static float Pointer;
        public static System.Drawing.Color ScreenColor(float position)
        {
            if(ScreenRow.Length<3) return System.Drawing.Color.Black;
            int pixel=Math.Max(0,Math.Min(ScreenRow.Length/3-1,(int)(position*ScreenRow.Length/3)))*3;
            return System.Drawing.Color.FromArgb(ScreenRow[pixel],ScreenRow[pixel+1],ScreenRow[pixel+2]);
        }
        public class SlideState { public bool active; public int slide,total; public string name,notes; public string[] paths; }
        public class Input
        {
            public string op,phase,text,title,app,mode,row; public float pointer; public CalendarEvent[] calendar; public bool midiOutput,midiInput;
            public int id,vk,scan,status,note,velocity;
            public bool charging; public float battery,x,y,cpu,ram,micpeak,peak;
            public bool down,ctrl,alt,muted;
            public string[] mic,ports;
            public Notifications.Item[] notifications;
            public MediaState media;
            public SlideState presentation;
        }
        public static int RenderFailures; public static float Battery; public static bool Charging; public static string MediaTitle=""; public static float MicPeak,OutputPeak; public static bool Muted;
        public static uint ClipboardSerial;
        public static string[] Ports=new string[0];
        public static void Listen(Engine e, Action preview, Action quit, Action buildMenu)
        {
            new Thread(() =>
            {
                try
                {
                    var reader = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        var cmd = new JavaScriptSerializer().Deserialize<Input>(line);
                        e.Post(() =>
                        {
                            switch (cmd.op)
                            {
                                case "preview": preview(); break;
                                case "quit": quit(); break;
                                case "menu":
                                    ToolStripItem item;
                                    if (Items.TryGetValue(cmd.id, out item)) item.PerformClick();
                                    break;
                                case "mode": e.SetMode(e.Find(cmd.mode), true); break;
                                case "touch":
                                    float x = cmd.x;
                                    if (e.S.InvertTouchX) x = Bar.W - 1 - x;
                                    e.OnTouch(cmd.id, x, cmd.y,
                                      (TouchPhase)Enum.Parse(typeof(TouchPhase),cmd.phase,true)); break;
                                case "fn": e.Fn = cmd.down; break;
                                case "key":
                                    var key = KeyHook.Make(new Native.KBDLLHOOKSTRUCT { vkCode=cmd.vk, scanCode=cmd.scan });
                                    key.Ctrl=cmd.ctrl; key.Alt=cmd.alt;
                                    e.OnKey(key); break;
                                case "state":
                                    Cpu=cmd.cpu/100; Ram=cmd.ram/100;
                                    Title=cmd.title; Foreground=cmd.app;
                                    MidiOutput=cmd.midiOutput; MidiInput=cmd.midiInput; Calendar=cmd.calendar ?? new CalendarEvent[0];
                                    MicApps=cmd.mic ?? new string[0]; Muted=cmd.muted;
                                    e.Player.State=cmd.media ?? new MediaState();
                                    Battery=cmd.battery/100; Charging=cmd.charging; MediaTitle=e.Player.State.Title; MicPeak=cmd.micpeak; OutputPeak=cmd.peak; string[] ports=cmd.ports ?? new string[0]; if(!Ports.SequenceEqual(ports)) { Ports=ports; buildMenu(); }
                                    if(cmd.notifications!=null) lock(e.Notif.Items) { e.Notif.Items.Clear(); e.Notif.Items.AddRange(cmd.notifications); }
                                    var p=cmd.presentation;
                                    if (p!=null) { e.PP.Active=p.active; e.PP.Slide=p.slide; e.PP.Total=p.total; e.PP.Name=p.name; e.PP.Notes=p.notes; }
                                    break;
                                case "slides":
                                    foreach(var image in e.PP.Thumbs.Values) image.Dispose();
                                    e.PP.Thumbs.Clear();
                                    for(int i=0;i<cmd.presentation.paths.Length;i++)
                                        using(var bmp=new System.Drawing.Bitmap(cmd.presentation.paths[i])) e.PP.Thumbs[i+1]=new System.Drawing.Bitmap(bmp,96,54);
                                    break;
                                case "screen": ScreenRow=Convert.FromBase64String(cmd.row); Pointer=cmd.pointer; break;
                                case "clipboard": ClipboardSerial++; e.NotifyClipboard(); break;
                                case "midi": if(e.Midi.Received!=null) e.Midi.Received(cmd.status,cmd.note,cmd.velocity); break;
                                case "status":
                                    e.DisplayStatus=cmd.text; break;
                                case "toast": e.Toast(cmd.text); break;
                            }
                        });
                    }
                }
                catch (ThreadAbortException) { } catch (Exception ex) { Console.Error.WriteLine(ex.Message); }
                finally { e.Post(quit); }
            }) { IsBackground = true, Name = "Ubuntu input" }.Start();
        }
        [System.Runtime.InteropServices.DllImport("libfontconfig.so.1")]
        static extern int FcConfigAppFontAddFile(IntPtr config,string path);
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                string fonts=Environment.GetEnvironmentVariable("BARX_FONTS");
                if(!string.IsNullOrEmpty(fonts)) foreach(string file in Directory.GetFiles(fonts,"*.ttf")) FcConfigAppFontAddFile(IntPtr.Zero,file);
                L.Init(L.Peek());
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (_, err) => Console.Error.WriteLine(err.Exception);
                if (args.Length == 2 && args[0]=="--verify")
                {
                    var s=Settings.Defaults().NoSave(); s.Profile="alles"; s.InstrumentsMuted=true;
                    using (var e=new Engine(s)) {
                    foreach(var m in e.All)
                    {
                        e.SetMode(m,true); e.RenderOnly();
                        e.Frame.Save(Path.Combine(args[1],m.Id+".png"),ImageFormat.Png);
                    }
                    e.OnTouch(0,Bar.ModeX+10,30,TouchPhase.Down); e.OnTouch(0,Bar.ModeX+10,30,TouchPhase.Up);
                    if (!e.PickerOpen || e.All.Count!=31) throw new Exception("Modusauswahl");
                    e.RenderOnly();
                    e.OnTouch(4,800,30,TouchPhase.Down); e.OnTouch(4,300,30,TouchPhase.Move);
                    e.OnTouch(4,300,30,TouchPhase.Up);
                    if(!e.PickerOpen) throw new Exception("Wischen schloss die Modusauswahl");
                    e.PickerOpen=false;
                    e.OnTouch(1,40,30,TouchPhase.Down); e.TimeOffset+=1.2; e.Loop();
                    e.OnTouch(1,40,30,TouchPhase.Up);
                    if(!e.Fn) throw new Exception("Esc lange drücken");
                    e.OnTouch(1,40,30,TouchPhase.Down); e.OnTouch(1,40,30,TouchPhase.Up);
                    if(e.Fn) throw new Exception("Fn verlassen");
                    e.SetMode(e.Find("piano"),true); e.RenderOnly();
                    e.OnTouch(1,800,32,TouchPhase.Down); e.OnTouch(2,965,32,TouchPhase.Down);
                    if(e.Tr.All.Count()!=2) throw new Exception("Multitouch");
                    e.OnTouch(1,800,32,TouchPhase.Up); e.OnTouch(2,965,32,TouchPhase.Up);
                    if(e.Tr.All.Any()) throw new Exception("Finger loslassen");
                    if(RenderFailures!=0) throw new Exception("Zeichenfehler beim Modulvergleich");
                    }
                    return 0;
                }
                Application.Run(new TrayApp());
                return 0;
            }
            catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
