using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Threading;

namespace BarX
{
    public sealed class MediaState
    {
        public string Title = "", Artist = "", SourceId = "";
        public bool Available, Playing, CanSeek;
        public long Start, End, Position, MinSeek, MaxSeek;
        public double Fraction { get { return End > Start ? Math.Max(0, Math.Min(1, (Position - Start) / (double)(End - Start))) : 0; } }
        public static long SeekTarget(long start, long end, long minimum, long maximum, double fraction)
        {
            if (double.IsNaN(fraction) || double.IsInfinity(fraction) || end <= start) throw new ArgumentOutOfRangeException("fraction");
            if (Math.Max(start, minimum) > Math.Min(end, maximum)) throw new ArgumentOutOfRangeException("minimum");
            long target = start + (long)((end - start) * Math.Max(0, Math.Min(1, fraction)));
            return Math.Max(Math.Max(start, minimum), Math.Min(Math.Min(end, maximum), target));
        }
    }

    /// <summary>Windows SMTC, projected through system WinRT metadata; no SDK or player plug-in required.</summary>
    public sealed class MediaPlayer : IDisposable
    {
        public volatile MediaState State = new MediaState();
        public Action<string> Feedback;
        readonly ConcurrentQueue<Action> commands = new ConcurrentQueue<Action>();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        Thread worker; volatile bool running;
        Type managerType, sessionType, asyncInfo; volatile object manager;
        public void Start() { if (running) return; running = true; worker = new Thread(Loop) { IsBackground = true, Name = "BarX-Media" }; worker.Start(); }
        static Type WinType(string name) { return Type.GetType(name + ", Windows, ContentType=WindowsRuntime", true); }
        static object Get(object value, string name) { return value.GetType().GetProperty(name).GetValue(value, null); }
        object Await(Type type, object target, string name, params object[] args)
        {
            MethodInfo method = type.GetMethod(name);
            object operation = method.Invoke(target, args);
            try
            {
                DateTime until = DateTime.UtcNow.AddSeconds(2);
                while (Convert.ToInt32(asyncInfo.GetProperty("Status").GetValue(operation, null)) == 0)
                {
                    if (DateTime.UtcNow > until) { asyncInfo.GetMethod("Cancel").Invoke(operation, null); throw new TimeoutException("Media request timed out."); }
                    Thread.Sleep(10);
                }
                return method.ReturnType.GetMethod("GetResults").Invoke(operation, null);
            }
            finally { try { asyncInfo.GetMethod("Close").Invoke(operation, null); } catch { } }
        }
        object Session() { return manager == null ? null : managerType.GetMethod("GetCurrentSession").Invoke(manager, null); }
        object Poll()
        {
            object session = Session();
            if (session == null) { State = new MediaState(); return null; }
            object properties = Await(sessionType, session, "TryGetMediaPropertiesAsync");
            object timeline = sessionType.GetMethod("GetTimelineProperties").Invoke(session, null);
            object playback = sessionType.GetMethod("GetPlaybackInfo").Invoke(session, null);
            var state = new MediaState { Available = true, Title = Convert.ToString(Get(properties, "Title")), Artist = Convert.ToString(Get(properties, "Artist")), SourceId = Convert.ToString(Get(session, "SourceAppUserModelId")),
                Playing = Convert.ToInt32(Get(playback, "PlaybackStatus")) == 4,
                Start = ((TimeSpan)Get(timeline, "StartTime")).Ticks, End = ((TimeSpan)Get(timeline, "EndTime")).Ticks,
                Position = ((TimeSpan)Get(timeline, "Position")).Ticks, MinSeek = ((TimeSpan)Get(timeline, "MinSeekTime")).Ticks, MaxSeek = ((TimeSpan)Get(timeline, "MaxSeekTime")).Ticks };
            state.CanSeek = Convert.ToBoolean(Get(Get(playback, "Controls"), "IsPlaybackPositionEnabled")) && state.End > state.Start && state.MaxSeek > state.MinSeek && Math.Max(state.Start, state.MinSeek) < Math.Min(state.End, state.MaxSeek);
            State = state; return session;
        }
        void Loop()
        {
            try
            {
                managerType = WinType("Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager");
                sessionType = WinType("Windows.Media.Control.GlobalSystemMediaTransportControlsSession");
                asyncInfo = WinType("Windows.Foundation.IAsyncInfo");
                manager = Await(managerType, null, "RequestAsync");
                while (running)
                {
                    Action command; while (running && commands.TryDequeue(out command)) try { command(); } catch { Say("Der Player unterstützt diese Aktion nicht."); }
                    try { Poll(); } catch { State = new MediaState(); }
                    wake.WaitOne(500);
                }
            }
            catch { State = new MediaState(); }
        }
        void Say(string text) { var handler = Feedback; if (handler != null) handler(L.T(text)); }
        public void Transport(string action)
        {
            if (!running || manager == null) { Sim.Tap(action == "previous" ? 0xB1 : action == "next" ? 0xB0 : 0xB3); return; }
            commands.Enqueue(() =>
            {
                object session = Session();
                if (session == null) { Sim.Tap(action == "previous" ? 0xB1 : action == "next" ? 0xB0 : 0xB3); return; }
                string method = action == "previous" ? "TrySkipPreviousAsync" : action == "next" ? "TrySkipNextAsync" : "TryTogglePlayPauseAsync";
                if (!Convert.ToBoolean(Await(sessionType, session, method))) Say("Der Player unterstützt diese Aktion nicht.");
            }); wake.Set();
        }
        public void Seek(double fraction)
        {
            var expected = State;
            if (!running || !expected.CanSeek) { Say("Dieser Player bietet keine Zeitleiste an."); return; }
            commands.Enqueue(() =>
            {
                object session = Poll(); var state = State;
                if (session == null || !state.CanSeek) { Say("Dieser Player bietet keine Zeitleiste an."); return; }
                if (state.SourceId != expected.SourceId || state.Title != expected.Title || state.Artist != expected.Artist || state.Start != expected.Start || state.End != expected.End) { Say("Der Titel wurde inzwischen gewechselt."); return; }
                long target = MediaState.SeekTarget(state.Start, state.End, state.MinSeek, state.MaxSeek, fraction);
                if (!Convert.ToBoolean(Await(sessionType, session, "TryChangePlaybackPositionAsync", target))) Say("Der Player unterstützt diese Aktion nicht.");
            }); wake.Set();
        }
        public void SkipSeconds(int seconds)
        {
            var state = State;
            if (!state.CanSeek) { Say("Dieser Player bietet keine Zeitleiste an."); return; }
            Seek(state.Fraction + seconds * (double)TimeSpan.TicksPerSecond / (state.End - state.Start));
        }
        public void Dispose() { running = false; wake.Set(); if (worker != null) worker.Join(2300); }
    }
}
