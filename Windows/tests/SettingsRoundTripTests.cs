using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BarX;

static class SettingsRoundTripTests
{
    // Use the writer behind Save() and the parser used by Load(), on temporary files.
    static readonly MethodInfo SaveFile = typeof(Settings).GetMethod("Save", BindingFlags.NonPublic | BindingFlags.Instance,
        null, new[] { typeof(string) }, null);
    static readonly MethodInfo ParseFile = typeof(Settings).GetMethod("Parse", BindingFlags.NonPublic | BindingFlags.Static);

    static void CheckFile(string file, string language, List<Snippet> snippets)
    {
        object[] args = { file, null };
        var settings = (Settings)ParseFile.Invoke(null, args);
        if (settings == null) throw new Exception("Could not read settings: " + args[1]);
        if (settings.Language != language || settings.Snippets.Count != snippets.Count)
            throw new Exception("Wrong language or snippet count in " + file);
        for (int i = 0; i < snippets.Count; i++)
            if (settings.Snippets[i].Label != snippets[i].Label || settings.Snippets[i].Text != snippets[i].Text)
                throw new Exception("Snippet " + i + " changed during the " + language + " round trip");
    }

    static int Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), "BarX-settings-" + Guid.NewGuid().ToString("N"));
        try
        {
            string path = Path.Combine(dir, "settings.json");
            var snippets = new List<Snippet> {
                new Snippet { Label = "Ordner", Text = @"C:\Users\Müller\Projekte\" },
                new Snippet { Label = "Preis, Größe", Text = "Änderung: 5 €, „grün“.\r\nNächste Zeile\t✓" },
                new Snippet { Label = "UNC", Text = @"\\server\team\shared\" },
                new Snippet { Label = "Total, tax", Text = "Quote: \"A \\\"B\\\" C\", [1, 2], {example}" },
                new Snippet { Label = "Repeated slashes", Text = new string('\\', 4) },
                new Snippet { Label = "Summary: [A, B]", Text = "🙂\nEnd." }
            };
            foreach (var language in new[] { "de", "en" })
            {
                L.Code = language;
                var settings = Settings.Defaults();
                settings.Language = language;
                settings.Snippets = snippets;
                if (!(bool)SaveFile.Invoke(settings, new object[] { path }))
                    throw new Exception("Could not save settings: " + Settings.SaveError);
                CheckFile(path, language, snippets);
            }
            CheckFile(path + ".bak", "de", snippets);
            Console.WriteLine("PASS: DE and EN settings preserve paths, escapes, punctuation and Unicode in the active file and backup.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
