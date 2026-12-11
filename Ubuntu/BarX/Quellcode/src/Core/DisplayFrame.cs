using System;
using Microsoft.Win32;

namespace BarX
{
    /// <summary>Keep rendering/touch coordinates at 2170 pixels, but fit the complete frame to the physical panel.</summary>
    public sealed class DisplayFrame
    {
        public readonly int Width;
        public int PixelBytes { get { return Width * Bar.H * 3; } }

        public DisplayFrame(int width)
        {
            if (width != 2008 && width != Bar.W) throw new ArgumentOutOfRangeException("width");
            Width = width;
        }

        public static string ReadMacModel()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))
                    return key == null ? "" : Convert.ToString(key.GetValue("SystemProductName", "")).Trim();
            }
            catch { return ""; }
        }

        public static int WidthForModel(string model, int configuredWidth)
        {
            if (configuredWidth == 2008 || configuredWidth == Bar.W) return configuredWidth;
            string value = (model ?? "").Trim();
            // The upstream 16-inch host specifies 2008x60 for the 2019/2020 16-inch panel.
            // Other model families retain their existing behavior rather than guessing by CPU/GPU.
            return string.Equals(value, "MacBookPro16,1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "MacBookPro16,4", StringComparison.OrdinalIgnoreCase) ? 2008 : Bar.W;
        }

        public byte[] CreateDriverRequest()
        {
            var request = new byte[16 + PixelBytes];
            request[4] = (byte)Width; request[5] = (byte)(Width >> 8);
            request[6] = (byte)Bar.H;
            request[8] = 0x41; request[9] = 0x42; request[10] = 0x47; request[11] = 0x52;
            return request;
        }

        public unsafe void Pack(byte[] bgra, byte[] destination, int offset, byte[] lut)
        {
            if (bgra == null || bgra.Length != Bar.W * Bar.H * 4) throw new ArgumentException("Invalid source frame.", "bgra");
            if (destination == null || offset < 0 || offset > destination.Length - PixelBytes) throw new ArgumentException("Invalid destination buffer.", "destination");
            if (lut == null || lut.Length != 256) throw new ArgumentException("Invalid brightness table.", "lut");
            fixed (byte* source = bgra) fixed (byte* target = destination) fixed (byte* table = lut)
            {
                byte* output = target + offset;
                for (int x = 0; x < Width; x++)
                {
                    // Both endpoints are retained: the rightmost controls must not be cropped.
                    int sourceX = x * (Bar.W - 1) / (Width - 1);
                    byte* pixel = source + ((Bar.H - 1) * Bar.W + sourceX) * 4;
                    for (int y = Bar.H - 1; y >= 0; y--)
                    {
                        output[0] = table[pixel[2]]; output[1] = table[pixel[1]]; output[2] = table[pixel[0]];
                        output += 3; pixel -= Bar.W * 4;
                    }
                }
            }
        }
    }
}
