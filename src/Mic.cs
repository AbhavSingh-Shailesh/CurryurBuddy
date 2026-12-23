// The microphone. One line stays open while he listens for his name, so no word gets lost between hearing "Hey Curry" and hearing the question.
// It keeps the last minute in memory only. Nothing is written to disk.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Curry {
class Mic {
    const int BN = 1600, NB = 24, Ring = 32000 * 60;
    static readonly int HS = Marshal.SizeOf(typeof(N.WHDR));
    public static string Fake;
    readonly byte[] ring = new byte[Ring];
    long pos, loudAt = -1, from, voiceFrom;
    double peak, noise = 150, speech = 1500, hush = .9;
    volatile bool off;
    bool taking;
    Thread th;
    public double Level, Cap = 20;
    public readonly object Gate = new object();
    IntPtr h;
    IntPtr[] hdr, buf;
    public long Pos {
        get { lock (Gate) return pos; }
    }
    public bool Open() {
        if (Fake == null && !Plug())
            return false;
        th = new Thread(Fake != null ? (ThreadStart)Pretend : Pump);
        th.IsBackground = true;
        th.Priority = ThreadPriority.AboveNormal;
        th.Start();
        return true;
    }
    public void Close() {
        off = true;
        lock (Gate) Monitor.PulseAll(Gate);
    }

    bool Plug() {
        N.WFMT f = new N.WFMT();
        f.tag = 1;
        f.ch = 1;
        f.rate = 16000;
        f.avg = 32000;
        f.align = 2;
        f.bits = 16;
        if (N.waveInOpen(out h, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) {
            h = IntPtr.Zero;
            return false;
        }
        hdr = new IntPtr[NB];
        buf = new IntPtr[NB];
        for (int i = 0; i < NB; i++) {
            buf[i] = Marshal.AllocHGlobal(BN);
            hdr[i] = Marshal.AllocHGlobal(HS);
            N.WHDR w = new N.WHDR();
            w.data = buf[i];
            w.len = BN;
            Marshal.StructureToPtr(w, hdr[i], false);
            N.waveInPrepareHeader(h, hdr[i], HS);
            N.waveInAddBuffer(h, hdr[i], HS);
        }
        N.waveInStart(h);
        return true;
    }
    void Unplug() {
        if (h == IntPtr.Zero)
            return;
        N.waveInReset(h);
        for (int i = 0; i < NB; i++) {
            N.waveInUnprepareHeader(h, hdr[i], HS);
            Marshal.FreeHGlobal(hdr[i]);
            Marshal.FreeHGlobal(buf[i]);
        }
        N.waveInClose(h);
        h = IntPtr.Zero;
    }
    void Pump() {
        byte[] t = new byte[BN];
        int turn = 0;
        DateTime fed = DateTime.Now;
        try {
            while (!off) {
                if (h == IntPtr.Zero) {
                    Thread.Sleep(2000);
                    if (off)
                        break;
                    if (Plug()) {
                        turn = 0;
                        fed = DateTime.Now;
                        Log.Write("Microphone is back");
                    }
                    continue;
                }
                N.WHDR w = (N.WHDR)Marshal.PtrToStructure(hdr[turn], typeof(N.WHDR));
                if ((w.flags & 1) == 0) {
                    if ((DateTime.Now - fed).TotalSeconds > 4) {
                        Log.Write("Microphone stopped, trying again");
                        Unplug();
                    } else
                        Thread.Sleep(15);
                    continue;
                }
                int n = (int)w.rec;
                Marshal.Copy(w.data, t, 0, n);
                w.flags &= ~1u;
                w.rec = 0;
                Marshal.StructureToPtr(w, hdr[turn], false);
                N.waveInAddBuffer(h, hdr[turn], HS);
                turn = (turn + 1) % NB;
                fed = DateTime.Now;
                Add(t, n);
            }
        } catch (Exception e) {
            Log.Write("Mic: " + e.Message);
        }
        Unplug();
    }
    // For testing without a microphone: plays a sound file as if it was spoken, then silence.
    void Pretend() {
        byte[] t = new byte[BN];
        Random r = new Random(1);
        byte[] src = null;
        int at = 0;
        DateTime next = DateTime.Now;
        while (!off) {
            if (src == null && File.Exists(Fake)) {
                try {
                    src = File.ReadAllBytes(Fake);
                    File.Delete(Fake);
                    at = 0;
                } catch {}
            }
            for (int i = 0; i < BN; i += 2) {
                short v = (short)r.Next(-40, 40);
                if (src != null && at + 1 < src.Length) {
                    v = BitConverter.ToInt16(src, at);
                    at += 2;
                }
                t[i] = (byte)v;
                t[i + 1] = (byte)(v >> 8);
            }
            if (src != null && at + 1 >= src.Length)
                src = null;
            Add(t, BN);
            next = next.AddMilliseconds(50);
            int ms = (int)(next - DateTime.Now).TotalMilliseconds;
            if (ms > 0)
                Thread.Sleep(ms);
        }
    }

    void Add(byte[] t, int n) {
        n &= ~1;
        if (n == 0)
            return;
        double e = 0;
        for (int i = 0; i < n; i += 2) {
            double v = BitConverter.ToInt16(t, i);
            e += v * v;
        }
        e = Math.Sqrt(e / (n / 2));
        lock (Gate) {
            Level = e;
            for (int i = 0; i < n; i++)
                ring[(pos + i) % Ring] = t[i];
            pos += n;
            if (pos < 16000)
                noise = Math.Max(30, Math.Min(noise, e));
            else if (e < noise)
                noise = Math.Max(30, noise + (e - noise) * .2);
            else
                noise += (Math.Min(e, noise * 2) - noise) * .008;
            peak = Math.Max(peak * .996, e);
            if (e > Math.Max(Math.Max(110, noise * 2.6), taking ? peak * .13 : 0)) {
                loudAt = pos;
                speech += (e - speech) * .08;
            }
            Monitor.PulseAll(Gate);
        }
    }
    // How much to turn him up when the microphone is quiet or you are far away.
    double Gain {
        get { return Math.Max(1, Math.Min(8, 2600 / Math.Max(60, speech))); }
    }
    void Copy(long a, byte[] to, int o, int n, double g) {
        for (int i = 0; i + 1 < n; i += 2) {
            long p = (a + i) % Ring;
            int v = (int)((short)(ring[p] | ring[(p + 1) % Ring] << 8) * g);
            v = v > 32767 ? 32767 : v < -32768 ? -32768 : v;
            to[o + i] = (byte)v;
            to[o + i + 1] = (byte)(v >> 8);
        }
    }

    // A take: from a point that may already be in the past, until you stop talking.
    public void Begin(long start, long talkFrom, double quiet) {
        lock (Gate) {
            from = Math.Max(Math.Max(0, pos - Ring + 64000), Math.Min(start, pos)) & ~1L;
            voiceFrom = talkFrom;
            hush = quiet;
            taking = true;
        }
    }
    public bool Spoke {
        get { lock (Gate) return loudAt > voiceFrom; }
    }
    public string Poll() {
        lock (Gate) {
            if (!taking || off)
                return "silent";
            double all = (pos - from) / 32000.0, q = (pos - loudAt) / 32000.0;
            if (loudAt > voiceFrom)
                return q > hush || all > Cap ? "done" : "";
            return (pos - voiceFrom) / 32000.0 > 7 ? "silent" : "";
        }
    }
    public byte[] End() {
        byte[] d;
        lock (Gate) {
            taking = false;
            long to = loudAt > from ? Math.Min(pos, loudAt + 9600) : pos;
            d = new byte[(int)(to - from) & ~1];
            Copy(from, d, 0, d.Length, Gain);
        }
        MemoryStream m = new MemoryStream();
        BinaryWriter w = new BinaryWriter(m);
        w.Write(Encoding.ASCII.GetBytes("RIFF"));
        w.Write(36 + d.Length);
        w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(16000);
        w.Write(32000);
        w.Write((short)2);
        w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data"));
        w.Write(d.Length);
        w.Write(d);
        return m.ToArray();
    }

    // The same sound as an endless stream, for Windows' speech recogniser.
    public class Pipe : Stream {
        readonly Mic m;
        long at, zero;
        public volatile bool Off;
        public long Used;
        public Pipe(Mic x) {
            m = x;
            at = zero = x.Pos;
        }
        public long Place(TimeSpan t) { return zero + ((long)(t.TotalSeconds * 32000) & ~1L); }
        public override int Read(byte[] b, int o, int n) {
            lock (m.Gate) {
                n = Math.Min(n, Ring / 4) & ~1;
                while (!Off && !m.off && m.pos - at < n)
                    Monitor.Wait(m.Gate, 500);
                if (Off || m.off)
                    return 0;
                long late = m.pos - at;
                if (late > 32000 * 12) {
                    long jump = late - 32000;
                    at += jump;
                    zero += jump;
                    Log.Write("Ears fell behind by " + late / 32000 + "s");
                }
                m.Copy(at, b, o, n, m.Gain);
                at += n;
                Used += n;
                return n;
            }
        }
        public override bool CanRead {
            get { return true; }
        }
        public override bool CanSeek {
            get { return false; }
        }
        public override bool CanWrite {
            get { return false; }
        }
        public override long Length {
            get { return -1; }
        }
        public override long Position {
            get { return 0; }
            set {}
        }
        public override void Flush() {}
        public override long Seek(long o, SeekOrigin s) { return 0; }
        public override void SetLength(long v) {}
        public override void Write(byte[] b, int o, int n) {}
    }
}
}
