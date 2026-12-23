// Two-finger scrolling on the wallpaper. Windows never sends touchpad scrolling to a wallpaper, so he watches the two fingers himself.
// He only does this while the mouse is over the desktop.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Curry {
// Turns finger positions into scrolling. Positions are 0 to 1 across the touchpad.
class Fingers {
    readonly Dictionary<int, double[]> was = new Dictionary<int, double[]>();
    double at = -9, rest;
    bool going;
    double tx, ty;
    // Gives back wheel movement: positive when both fingers move down.
    public int Move(Dictionary<int, double[]> now, double t) {
        int r = 0;
        bool same = now.Count == 2 && was.Count == 2 && t - at < .15;
        if (same)
            foreach (int k in now.Keys)
                if (!was.ContainsKey(k))
                    same = false;
        if (!same) {
            going = false;
            tx = ty = rest = 0;
        } else {
            double dx = 0, dy = 0, first = 0;
            bool apart = false;
            int n = 0;
            foreach (KeyValuePair<int, double[]> p in now) {
                double y = p.Value[1] - was[p.Key][1];
                dx += (p.Value[0] - was[p.Key][0]) / 2;
                dy += y / 2;
                if (n++ == 0)
                    first = y;
                else if (first * y < 0 && Math.Min(Math.Abs(first), Math.Abs(y)) > .002)
                    apart = true;
            }
            if (!apart) {
                tx += dx;
                ty += dy;
                if (!going && Math.Abs(ty) > .012 && Math.Abs(ty) > Math.Abs(tx) * .8)
                    going = true;
                if (going) {
                    rest += dy * 1400;
                    r = (int)rest;
                    rest -= r;
                }
            }
        }
        was.Clear();
        foreach (KeyValuePair<int, double[]> p in now)
            was[p.Key] = p.Value;
        at = t;
        return r;
    }
}

class Touchpad : NativeWindow {
    [StructLayout(LayoutKind.Sequential)]
    struct RID {
        public ushort Page, Usage;
        public uint Flags;
        public IntPtr Hwnd;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct DEV {
        public IntPtr H;
        public uint Type;
    }
    [StructLayout(LayoutKind.Explicit, Size = 72)]
    struct VCAP {
        [FieldOffset(0)]
        public ushort Page;
        [FieldOffset(6)]
        public ushort Link;
        [FieldOffset(40)]
        public int Min;
        [FieldOffset(44)]
        public int Max;
        [FieldOffset(56)]
        public ushort Usage;
    }
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterRawInputDevices(RID[] d, uint n, uint size);
    [DllImport("user32.dll", SetLastError = true)]
    static extern uint GetRawInputData(IntPtr h, uint cmd, IntPtr buf, ref uint size, uint head);
    [DllImport("user32.dll", SetLastError = true)]
    static extern uint GetRawInputDeviceInfo(IntPtr h, uint cmd, IntPtr buf, ref uint size);
    [DllImport("user32.dll")]
    static extern uint GetRawInputDeviceList([Out] DEV[] l, ref uint n, uint size);
    [DllImport("hid.dll")]
    static extern int HidP_GetCaps(IntPtr pre, [Out] byte[] caps);
    [DllImport("hid.dll")]
    static extern int HidP_GetValueCaps(int type, [In, Out] VCAP[] c, ref ushort n, IntPtr pre);
    [DllImport("hid.dll")]
    static extern int HidP_GetUsageValue(int type, ushort page, ushort link, ushort usage, out uint v, IntPtr pre, IntPtr report,
                                         uint len);
    const int Ok = 0x110000;

    class Pad {
        public IntPtr Pre;
        public readonly List<VCAP> X = new List<VCAP>(), Y = new List<VCAP>();
        public bool Good;
    }
    readonly Dictionary<IntPtr, Pad> pads = new Dictionary<IntPtr, Pad>();
    readonly Dictionary<int, double[]> frame = new Dictionary<int, double[]>();
    int need;
    readonly Fingers f = new Fingers();
    bool on, two, broke;
    readonly System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
    public Action<int> Rolled;
    public Touchpad() {
        CreateParams c = new CreateParams();
        c.Parent = new IntPtr(-3);
        CreateHandle(c);
    }

    // How many precision touchpads Windows sees. For the log, so a laptop without one can be told apart.
    public static int Count() {
        try {
            uint n = 0;
            uint sz = (uint)Marshal.SizeOf(typeof(DEV));
            GetRawInputDeviceList(null, ref n, sz);
            DEV[] l = new DEV[n];
            GetRawInputDeviceList(l, ref n, sz);
            int c = 0;
            foreach (DEV d in l)
                if (d.Type == 2) {
                    uint s = 32;
                    IntPtr b = Marshal.AllocHGlobal(32);
                    try {
                        Marshal.WriteInt32(b, 32);
                        if (GetRawInputDeviceInfo(d.H, 0x2000000b, b, ref s) != uint.MaxValue &&
                            (ushort)Marshal.ReadInt16(b, 20) == 0x0D && (ushort)Marshal.ReadInt16(b, 22) == 5)
                            c++;
                    } finally {
                        Marshal.FreeHGlobal(b);
                    }
                }
            return c;
        } catch {
            return -1;
        }
    }
    public bool Listen(bool want) {
        if (want == on)
            return true;
        RID r = new RID();
        r.Page = 0x0D;
        r.Usage = 5;
        r.Flags = want ? 0x100u : 1u;
        r.Hwnd = want ? Handle : IntPtr.Zero;
        bool ok = RegisterRawInputDevices(new RID[] { r }, 1, (uint)Marshal.SizeOf(typeof(RID)));
        if (ok || !want)
            on = want;
        frame.Clear();
        need = 0;
        return ok;
    }

    Pad Find(IntPtr dev) {
        Pad p;
        if (pads.TryGetValue(dev, out p))
            return p;
        p = new Pad();
        pads[dev] = p;
        uint size = 0;
        GetRawInputDeviceInfo(dev, 0x20000005, IntPtr.Zero, ref size);
        if (size == 0)
            return p;
        p.Pre = Marshal.AllocHGlobal((int)size);
        if (GetRawInputDeviceInfo(dev, 0x20000005, p.Pre, ref size) == uint.MaxValue)
            return p;
        byte[] caps = new byte[64];
        if (HidP_GetCaps(p.Pre, caps) != Ok)
            return p;
        ushort n = BitConverter.ToUInt16(caps, 48);
        if (n == 0)
            return p;
        VCAP[] v = new VCAP[n];
        if (HidP_GetValueCaps(0, v, ref n, p.Pre) != Ok)
            return p;
        for (int i = 0; i < n; i++)
            if (v[i].Page == 1 && v[i].Link > 0 && v[i].Max > v[i].Min) {
                if (v[i].Usage == 0x30)
                    p.X.Add(v[i]);
                if (v[i].Usage == 0x31)
                    p.Y.Add(v[i]);
            }
        p.X.Sort(delegate(VCAP a, VCAP b) { return a.Link.CompareTo(b.Link); });
        p.Y.Sort(delegate(VCAP a, VCAP b) { return a.Link.CompareTo(b.Link); });
        p.Good = p.X.Count > 0 && p.X.Count == p.Y.Count;
        Log.Write("Scrolling: touchpad " + (p.Good ? "ready, up to " + p.X.Count + " fingers in one go" : "not understood"));
        return p;
    }
    protected override void WndProc(ref Message m) {
        if (m.Msg == 0xFF && on && !broke)
            try {
                Input(m.LParam);
            } catch (Exception e) {
                broke = true;
                Log.Write("Scrolling: " + e.Message);
            }
        base.WndProc(ref m);
    }
    void Input(IntPtr h) {
        uint head = (uint)(8 + 2 * IntPtr.Size), size = 0;
        GetRawInputData(h, 0x10000003, IntPtr.Zero, ref size, head);
        if (size == 0)
            return;
        IntPtr b = Marshal.AllocHGlobal((int)size);
        try {
            if (GetRawInputData(h, 0x10000003, b, ref size, head) != size || Marshal.ReadInt32(b) != 2)
                return;
            Pad p = Find(Marshal.ReadIntPtr(b, 8));
            if (!p.Good)
                return;
            int len = Marshal.ReadInt32(b, (int)head), n = Marshal.ReadInt32(b, (int)head + 4);
            for (int i = 0; i < n; i++) {
                IntPtr r = new IntPtr(b.ToInt64() + head + 8 + i * len);
                uint c;
                if (HidP_GetUsageValue(0, 0x0D, 0, 0x54, out c, p.Pre, r, (uint)len) != Ok)
                    continue;
                if (c > 0) {
                    frame.Clear();
                    need = (int)c;
                }
                if (need == 0)
                    continue;
                for (int k = 0; k < p.X.Count && frame.Count < need; k++) {
                    uint id, x, y;
                    if (HidP_GetUsageValue(0, 0x0D, p.X[k].Link, 0x51, out id, p.Pre, r, (uint)len) != Ok ||
                        HidP_GetUsageValue(0, 1, p.X[k].Link, 0x30, out x, p.Pre, r, (uint)len) != Ok ||
                        HidP_GetUsageValue(0, 1, p.Y[k].Link, 0x31, out y, p.Pre, r, (uint)len) != Ok)
                        continue;
                    frame[(int)id] = new double[] { (x - (double)p.X[k].Min) / (p.X[k].Max - (double)p.X[k].Min),
                                                    (y - (double)p.Y[k].Min) / (p.Y[k].Max - (double)p.Y[k].Min) };
                }
                if (frame.Count < need)
                    continue;
                need = 0;
                int d = f.Move(frame, sw.Elapsed.TotalSeconds);
                if (d != 0) {
                    if (!two) {
                        two = true;
                        Log.Write("Scrolling: saw two fingers move");
                    }
                    if (Rolled != null)
                        Rolled(d);
                }
            }
        } finally {
            Marshal.FreeHGlobal(b);
        }
    }
}
}
