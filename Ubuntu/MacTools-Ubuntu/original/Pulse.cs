using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace BarX
{
    internal static class Pulse
    {
        [StructLayout(LayoutKind.Sequential)] internal struct Spec { public int Format; public uint Rate; public byte Channels; }
        [StructLayout(LayoutKind.Sequential)] internal struct Attributes { public uint Max, Target, Prebuffer, MinRequest, Fragment; }
        const string Lib = "libpulse-simple.so.0";
        [DllImport(Lib)] internal static extern IntPtr pa_simple_new(string server,string name,int direction,string device,string stream,ref Spec spec,IntPtr map,ref Attributes attr,out int error);
        [DllImport(Lib)] internal static extern int pa_simple_write(IntPtr p,float[] samples,UIntPtr bytes,out int error);
        [DllImport(Lib)] internal static extern int pa_simple_read(IntPtr p,[Out]float[] samples,UIntPtr bytes,out int error);
        [DllImport(Lib)] internal static extern void pa_simple_free(IntPtr p);
        public static IntPtr Open(bool record, int rate, string device)
        {
            var spec = new Spec{Format=5, Rate=(uint)rate, Channels=1};
            var attr = new Attributes{Max=uint.MaxValue, Target=4096, Prebuffer=uint.MaxValue, MinRequest=1024, Fragment=2048};
            int error;
            return pa_simple_new(null,"BarX",record ? 2 : 1,device,record ? "Visualizer" : "Instrument",ref spec,IntPtr.Zero,ref attr,out error);
        }
    }
}
