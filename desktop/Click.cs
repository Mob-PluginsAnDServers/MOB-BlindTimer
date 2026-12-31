using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace Mob.BlindTimer
{
    /// <summary>Krótki dźwięk bez opóźnienia, który nie przerywa piosenki. Osobny kanał systemowy, stale otwarty.</summary>
    public sealed class Click
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Fmt { public short tag, ch; public int rate, bps; public short align, bits, cb; }
        [StructLayout(LayoutKind.Sequential)] struct Hdr { public IntPtr data; public int len, rec; public IntPtr user; public int flags, loops; public IntPtr next, res; }
        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int dev, ref Fmt f, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int n);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int n);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
        readonly IntPtr[] h = new IntPtr[2], hdr = new IntPtr[2]; int next; public bool Ok { get; private set; }
        public Click(string name, double vol)
        {
            try
            {
                var m = new MemoryStream(); using (var r = Application.GetResourceStream(new Uri("assets/" + name + ".wav", UriKind.Relative)).Stream) r.CopyTo(m); var b = m.ToArray(); int n = b.Length - 44; for (int i = 44; i + 1 < b.Length; i += 2) { short v = (short)(BitConverter.ToInt16(b, i) * vol); b[i] = (byte)v; b[i + 1] = (byte)(v >> 8); }
                for (int i = 0; i < 2; i++)
                {
                    var f = new Fmt { tag = 1, ch = 1, rate = 44100, bps = 88200, align = 2, bits = 16 }; if (waveOutOpen(out h[i], -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) return;
                    var d = Marshal.AllocHGlobal(n); Marshal.Copy(b, 44, d, n); hdr[i] = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Hdr))); Marshal.StructureToPtr(new Hdr { data = d, len = n }, hdr[i], false); if (waveOutPrepareHeader(h[i], hdr[i], Marshal.SizeOf(typeof(Hdr))) != 0) return;
                }
                Ok = true;
            }
            catch { }
        }
        public void Play() { if (!Ok) return; int i = next ^= 1; waveOutReset(h[i]); waveOutWrite(h[i], hdr[i], Marshal.SizeOf(typeof(Hdr))); }
    }
}
