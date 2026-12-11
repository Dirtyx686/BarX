using System.Collections.Generic;

namespace BarX.Modes
{
    public static class Registry
    {
        public static List<Mode> Create()
        {
            return new List<Mode> {
                new Presentation(), new Meeting(), new ClipboardBar(), new Focus(),
                new Fireworks(), new PetMode(), new Synth(), new Ambilight(),
                new Symbols(), new SystemMon(), new Scroller(), new DayTimeline(), new NotifyTicker(),
                new LectureMarker(), new Flashcards(), new Deadlines(), new SnippetBar(true), new SnippetBar(false),
                new CharCounter(), new ColorPicker(), new TimeTracker(), new Ticker(), new Poll(), new Ampel(),
                new Visualizer(), new Weather(), new Games(), new Soundboard(), new AiBar(), new Dj(), new Piano()
            };
        }
    }
}
