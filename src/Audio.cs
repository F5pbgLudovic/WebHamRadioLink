using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace WebHamRadioLink
{
    // Son par l'API Windows « winmm » (aucune bibliothèque) : lecture de la réception et enregistrement du micro, PCM 16 bits mono 16 kHz.
    static class Wave
    {
        public const int RATE = 16000, CALLBACK_EVENT = 0x50000, WAVE_MAPPER = -1, WHDR_DONE = 1;

        [StructLayout(LayoutKind.Sequential)] public struct WAVEFORMATEX { public ushort wFormatTag, nChannels; public uint nSamplesPerSec, nAvgBytesPerSec; public ushort nBlockAlign, wBitsPerSample, cbSize; }
        [StructLayout(LayoutKind.Sequential)] public struct WAVEHDR { public IntPtr lpData; public uint dwBufferLength, dwBytesRecorded; public IntPtr dwUser; public uint dwFlags, dwLoops; public IntPtr lpNext, reserved; }

        [DllImport("winmm.dll")] public static extern int waveOutOpen(out IntPtr h, int dev, ref WAVEFORMATEX f, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] public static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveOutClose(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveInOpen(out IntPtr h, int dev, ref WAVEFORMATEX f, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] public static extern int waveInPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveInUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveInAddBuffer(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] public static extern int waveInStart(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveInStop(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveInReset(IntPtr h);
        [DllImport("winmm.dll")] public static extern int waveInClose(IntPtr h);

        public static WAVEFORMATEX Fmt()
        {
            WAVEFORMATEX f = new WAVEFORMATEX(); f.wFormatTag = 1; f.nChannels = 1; f.nSamplesPerSec = RATE; f.wBitsPerSample = 16; f.nBlockAlign = 2; f.nAvgBytesPerSec = RATE * 2; return f;
        }
    }

    /// <summary>Lecture du son de réception : quelques tampons de 20 ms, ce qui dépasse la file est jeté (le retard reste borné).</summary>
    class Player : IDisposable
    {
        const int N = 10, SZ = 640;
        IntPtr h; readonly IntPtr[] hdr = new IntPtr[N], buf = new IntPtr[N]; int next; readonly object lk = new object(); bool open;
        public bool Volume0;
        public int OpenErr; public long Packets, Bytes, Dropped, WriteErr; public int Peak;   // diagnostic du son : lecture ouverte ? paquets reçus, jetés, erreurs, niveau crête (0-32767)

        public Player()
        {
            Wave.WAVEFORMATEX f = Wave.Fmt();
            OpenErr = Wave.waveOutOpen(out h, Wave.WAVE_MAPPER, ref f, IntPtr.Zero, IntPtr.Zero, 0); if (OpenErr != 0) return;
            int hs = Marshal.SizeOf(typeof(Wave.WAVEHDR));
            for (int i = 0; i < N; i++)
            {
                buf[i] = Marshal.AllocHGlobal(SZ); hdr[i] = Marshal.AllocHGlobal(hs);
                Wave.WAVEHDR w = new Wave.WAVEHDR(); w.lpData = buf[i]; w.dwBufferLength = SZ; w.dwFlags = 0; Marshal.StructureToPtr(w, hdr[i], false);
                Wave.waveOutPrepareHeader(h, hdr[i], hs); w = (Wave.WAVEHDR)Marshal.PtrToStructure(hdr[i], typeof(Wave.WAVEHDR)); w.dwFlags |= Wave.WHDR_DONE; Marshal.StructureToPtr(w, hdr[i], false);   // garder WHDR_PREPARED, sinon waveOutWrite refuse
            }
            open = true;
        }

        public void Write(byte[] d)
        {
            if (!open || d == null) return;
            Packets++; Bytes += d.Length; for (int q = 0; q + 1 < d.Length; q += 2) { int v = Math.Abs((int)(short)(d[q] | (d[q + 1] << 8))); if (v > Peak) Peak = v; }
            lock (lk)
            {
                int hs = Marshal.SizeOf(typeof(Wave.WAVEHDR));
                for (int off = 0; off < d.Length; off += SZ)
                {
                    int len = Math.Min(SZ, d.Length - off), idx = -1;
                    for (int k = 0; k < N; k++) { int j = (next + k) % N; Wave.WAVEHDR w = (Wave.WAVEHDR)Marshal.PtrToStructure(hdr[j], typeof(Wave.WAVEHDR)); if ((w.dwFlags & Wave.WHDR_DONE) != 0) { idx = j; break; } }
                    if (idx < 0) { Dropped++; return; }       // file pleine : on jette
                    next = (idx + 1) % N;
                    Marshal.Copy(d, off, buf[idx], len);
                    if (Volume0) for (int z = 0; z < len; z++) Marshal.WriteByte(buf[idx], z, 0);
                    Wave.WAVEHDR hh = (Wave.WAVEHDR)Marshal.PtrToStructure(hdr[idx], typeof(Wave.WAVEHDR)); hh.dwBufferLength = (uint)len; hh.dwFlags &= ~(uint)Wave.WHDR_DONE; Marshal.StructureToPtr(hh, hdr[idx], false);
                    if (Wave.waveOutWrite(h, hdr[idx], hs) != 0) WriteErr++;
                }
            }
        }

        public void Dispose()
        {
            if (!open) return; open = false;
            lock (lk)
            {
                Wave.waveOutReset(h); int hs = Marshal.SizeOf(typeof(Wave.WAVEHDR));
                for (int i = 0; i < N; i++) { Wave.waveOutUnprepareHeader(h, hdr[i], hs); Marshal.FreeHGlobal(buf[i]); Marshal.FreeHGlobal(hdr[i]); }
                Wave.waveOutClose(h);
            }
        }
    }

    /// <summary>Micro du PC : tampons de 20 ms envoyés à Data tant que le PTT est tenu.</summary>
    class Recorder : IDisposable
    {
        const int N = 4, SZ = 640;
        IntPtr h; readonly IntPtr[] hdr = new IntPtr[N], buf = new IntPtr[N]; Thread th; volatile bool run; IntPtr ev;
        public event Action<byte[]> Data; public string Problem = "";

        [DllImport("kernel32.dll")] static extern IntPtr CreateEvent(IntPtr a, bool manual, bool initial, string name);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern int WaitForSingleObject(IntPtr h, int ms);

        public bool Start()
        {
            Wave.WAVEFORMATEX f = Wave.Fmt(); ev = CreateEvent(IntPtr.Zero, false, false, null);
            int r = Wave.waveInOpen(out h, Wave.WAVE_MAPPER, ref f, ev, IntPtr.Zero, Wave.CALLBACK_EVENT);
            if (r != 0) { Problem = Tr.F("micro indisponible (code {0})", r); return false; }
            int hs = Marshal.SizeOf(typeof(Wave.WAVEHDR));
            for (int i = 0; i < N; i++)
            {
                buf[i] = Marshal.AllocHGlobal(SZ); hdr[i] = Marshal.AllocHGlobal(hs);
                Wave.WAVEHDR w = new Wave.WAVEHDR(); w.lpData = buf[i]; w.dwBufferLength = SZ; Marshal.StructureToPtr(w, hdr[i], false);
                Wave.waveInPrepareHeader(h, hdr[i], hs); Wave.waveInAddBuffer(h, hdr[i], hs);
            }
            run = true; Wave.waveInStart(h);
            th = new Thread(Pump); th.IsBackground = true; th.Start();
            return true;
        }

        /// <summary>Gain du micro (réglage « Gain micro », 100 % = inchangé) puis limiteur doux : pas d'écrêtage dur. Crête mesurée avant le gain.</summary>
        public float Gain = 1f; public volatile int Peak, Clips;
        void Process(byte[] b)
        {
            float g = Gain; int pk = Peak, cl = 0;
            for (int i = 0; i + 1 < b.Length; i += 2)
            {
                short s = (short)(b[i] | b[i + 1] << 8); int a = Math.Abs((int)s); if (a > pk) pk = a; if (a >= 32000) cl++;
                float v = s / 32768f * g, av = Math.Abs(v);
                if (av > 0.8f) { v = (v < 0 ? -1f : 1f) * (0.8f + 0.2f * (float)Math.Tanh((av - 0.8f) / 0.2f)); }
                else if (g == 1f) continue;
                int o = (int)Math.Round(v * 32767f); if (o > 32767) o = 32767; if (o < -32768) o = -32768;
                b[i] = (byte)(o & 255); b[i + 1] = (byte)((o >> 8) & 255);
            }
            Peak = pk; Clips += cl;
        }

        void Pump()
        {
            int hs = Marshal.SizeOf(typeof(Wave.WAVEHDR));
            while (run)
            {
                WaitForSingleObject(ev, 100);
                for (int i = 0; i < N && run; i++)
                {
                    Wave.WAVEHDR w = (Wave.WAVEHDR)Marshal.PtrToStructure(hdr[i], typeof(Wave.WAVEHDR));
                    if ((w.dwFlags & Wave.WHDR_DONE) == 0) continue;
                    if (w.dwBytesRecorded > 0) { byte[] b = new byte[w.dwBytesRecorded]; Marshal.Copy(buf[i], b, 0, b.Length); Process(b); Action<byte[]> a = Data; if (a != null) a(b); }
                    w.dwFlags &= ~(uint)Wave.WHDR_DONE; w.dwBytesRecorded = 0; Marshal.StructureToPtr(w, hdr[i], false);
                    Wave.waveInAddBuffer(h, hdr[i], hs);
                }
            }
        }

        public void Dispose()
        {
            if (h == IntPtr.Zero) return;
            run = false; if (th != null) th.Join(500);
            Wave.waveInReset(h); int hs = Marshal.SizeOf(typeof(Wave.WAVEHDR));
            for (int i = 0; i < N; i++) { Wave.waveInUnprepareHeader(h, hdr[i], hs); Marshal.FreeHGlobal(buf[i]); Marshal.FreeHGlobal(hdr[i]); }
            Wave.waveInClose(h); CloseHandle(ev); h = IntPtr.Zero;
        }
    }
}
