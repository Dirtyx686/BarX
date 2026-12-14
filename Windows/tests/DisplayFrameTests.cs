using System;
using System.Web.Script.Serialization;
using BarX;

static class DisplayFrameTests
{
    static int checks;
    static void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; }
    static void Reject(Action action)
    {
        bool rejected = false;
        try { action(); } catch (ArgumentException) { rejected = true; }
        Check(rejected, "Invalid frame data must be rejected before unsafe conversion.");
    }

    static int Main()
    {
        try
        {
            Check(DisplayFrame.WidthForModel("MacBookPro16,4", 0) == 2008, "The reported 16,4 panel needs 2008 pixels.");
            Check(DisplayFrame.WidthForModel("  macbookpro16,1  ", 0) == 2008, "16,1 and normalized identifiers need the compact panel.");
            Check(DisplayFrame.WidthForModel("MacBookPro15,1", 0) == 2170, "The original panel must retain 2170 pixels.");
            Check(DisplayFrame.WidthForModel(null, 0) == 2170, "Unknown models must retain the existing default.");
            Check(DisplayFrame.WidthForModel("MacBookPro16,4", 2170) == 2170, "A supported manual selection must override model detection.");
            Check(DisplayFrame.WidthForModel("unknown", 2008) == 2008, "A manual compact panel must work without SMBIOS detection.");
            Check(DisplayFrame.WidthForModel("MacBookPro16,4", -1) == 2008, "Invalid settings must fall back to model detection.");
            var json = new JavaScriptSerializer();
            Check(json.Deserialize<Settings>("{}").TouchBarWidth == 0, "Older settings must default to automatic detection.");
            Check(json.Deserialize<Settings>(json.Serialize(new Settings { TouchBarWidth = 2008 })).TouchBarWidth == 2008, "Panel selection must survive settings serialization.");

            var source = new byte[Bar.W * Bar.H * 4];
            var identity = new byte[256]; var invert = new byte[256];
            for (int i = 0; i < 256; i++) { identity[i] = (byte)i; invert[i] = (byte)(255 - i); }
            for (int y = 0; y < Bar.H; y++) for (int x = 0; x < Bar.W; x++)
            {
                int offset = (y * Bar.W + x) * 4;
                source[offset] = (byte)(x >> 8); source[offset + 1] = (byte)y;
                source[offset + 2] = (byte)x; source[offset + 3] = 255;
            }
            foreach (int width in new[] { 2008, 2170 })
            {
                var frame = new DisplayFrame(width);
                var request = frame.CreateDriverRequest();
                Check(request.Length == 16 + width * Bar.H * 3, "The request buffer must match the physical panel.");
                Check(BitConverter.ToUInt16(request, 4) == width && BitConverter.ToUInt16(request, 6) == 60, "The driver header must contain the physical dimensions.");
                Check(BitConverter.ToUInt32(request, 8) == 0x52474241 && BitConverter.ToUInt32(request, 12) == 0, "Pixel format and flip flags must remain compatible.");
                frame.Pack(source, request, 16, identity);
                for (int x = 0; x < width; x++) for (int row = 0; row < Bar.H; row++)
                {
                    int sourceX = x * (Bar.W - 1) / (width - 1);
                    int at = 16 + (x * Bar.H + row) * 3;
                    Check(request[at] == (byte)sourceX && request[at + 1] == (byte)(Bar.H - 1 - row)
                        && request[at + 2] == (byte)(sourceX >> 8), "RGB conversion, column order and bottom-to-top row order must match.");
                }
                int last = 16 + (width - 1) * Bar.H * 3;
                Check(request[last] == (byte)((Bar.W - 1) & 255) && request[last + 2] == (byte)((Bar.W - 1) >> 8), "The final source column must remain visible.");
                frame.Pack(source, request, 16, invert);
                Check(request[16] == 255 && request[17] == 255 - 59 && request[18] == 255, "Brightness lookup must apply to every color channel.");
                Check(BitConverter.ToUInt16(request, 4) == width, "Packing pixels must not corrupt the request header.");
                Reject(() => frame.Pack(new byte[4], request, 16, identity));
                Reject(() => frame.Pack(source, new byte[frame.PixelBytes], 1, identity));
                Reject(() => frame.Pack(source, request, 16, new byte[2]));
            }
            Reject(() => new DisplayFrame(0)); Reject(() => new DisplayFrame(2009));
            Console.WriteLine("PASS: " + checks + " model detection, panel size, full-frame RGB conversion and invalid-buffer checks.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
