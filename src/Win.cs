// Everything that touches Windows: the see-through window he lives in, the mouse, other windows, the microphone and his voice.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Curry {
static class N {
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT {
        public int L, T, R, B;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct PT {
        public int X, Y;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct SZ {
        public int W, H;
    }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BLEND {
        public byte Op, Flags, Alpha, Format;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct LASTIN {
        public uint cb, time;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct WFMT {
        public ushort tag, ch;
        public uint rate, avg;
        public ushort align, bits, cb;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct WHDR {
        public IntPtr data;
        public uint len, rec;
        public IntPtr user;
        public uint flags, loops;
        public IntPtr next, res;
    }
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref SZ size, IntPtr src, ref PT sp, int key,
                                                  ref BLEND b, int flags);
    [DllImport("user32.dll")]
    public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")]
    public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")]
    public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")]
    public static extern bool DeleteObject(IntPtr o);
    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int n);
    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    public static extern int SetWindowLong(IntPtr h, int i, int v);
    public delegate void EventProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")]
    public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, EventProc p, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")]
    public static extern void DisableProcessWindowsGhosting();
    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")]
    public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")]
    public static extern void keybd_event(byte vk, byte sc, int f, IntPtr x);
    [DllImport("user32.dll")]
    public static extern bool GetLastInputInfo(ref LASTIN i);
    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, int f);
    [DllImport("winmm.dll")]
    public static extern int waveInOpen(out IntPtr h, int dev, ref WFMT f, IntPtr cb, IntPtr inst, int flags);
    [DllImport("winmm.dll")]
    public static extern int waveInPrepareHeader(IntPtr h, IntPtr hdr, int n);
    [DllImport("winmm.dll")]
    public static extern int waveInUnprepareHeader(IntPtr h, IntPtr hdr, int n);
    [DllImport("winmm.dll")]
    public static extern int waveInAddBuffer(IntPtr h, IntPtr hdr, int n);
    [DllImport("winmm.dll")]
    public static extern int waveInStart(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("shell32.dll")]
    public static extern void SHChangeNotify(int ev, uint f, IntPtr a, IntPtr b);
    [DllImport("winmm.dll")]
    public static extern int waveInReset(IntPtr h);
    [DllImport("winmm.dll")]
    public static extern int waveInClose(IntPtr h);
    public static void Key(byte k) {
        keybd_event(k, 0, 0, IntPtr.Zero);
        keybd_event(k, 0, 2, IntPtr.Zero);
    }
    public static void Combo(byte a, byte b) {
        keybd_event(a, 0, 0, IntPtr.Zero);
        Key(b);
        keybd_event(a, 0, 2, IntPtr.Zero);
    }
}

// A window with no frame where every see-through pixel lets clicks pass to whatever is behind it.
class Ghost : Form {
    bool solid;
    public Ghost() {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
    }
    protected override CreateParams CreateParams {
        get {
            CreateParams c = base.CreateParams;
            c.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8 | 0x20;
            return c;
        }
    }
    protected override bool ShowWithoutActivation {
        get { return true; }
    }
    // Clicks pass straight through unless the mouse is right on him.
    public void Solid(bool on) {
        if (on == solid)
            return;
        solid = on;
        int e = N.GetWindowLong(Handle, -20);
        N.SetWindowLong(Handle, -20, on ? e & ~0x20 : e | 0x20);
    }
    public void Show(Bitmap b, int x, int y) { Show(b, x, y, new Rectangle(0, 0, b.Width, b.Height)); }
    public void Show(Bitmap b, int x, int y, Rectangle c) {
        IntPtr sc = N.GetDC(IntPtr.Zero), dc = N.CreateCompatibleDC(sc), hb = b.GetHbitmap(Color.FromArgb(0)),
               old = N.SelectObject(dc, hb);
        N.PT p = new N.PT(), z = new N.PT();
        p.X = x + c.X;
        p.Y = y + c.Y;
        z.X = c.X;
        z.Y = c.Y;
        N.SZ s = new N.SZ();
        s.W = c.Width;
        s.H = c.Height;
        N.BLEND f = new N.BLEND();
        f.Alpha = 255;
        f.Format = 1;
        N.UpdateLayeredWindow(Handle, sc, ref p, ref s, dc, ref z, 0, ref f, 2);
        N.SelectObject(dc, old);
        N.DeleteObject(hb);
        N.DeleteDC(dc);
        N.ReleaseDC(IntPtr.Zero, sc);
    }
}

class Win {
    public IntPtr H;
    public Rectangle R;
    public string Title = "", Proc = "", Class = "";
}

// Windows' own built-in voice, pitched up a little. Free and offline.
class Voice {
    object v;
    public Voice() {
        try {
            Type t = Type.GetTypeFromProgID("SAPI.SpVoice");
            if (t != null)
                v = Activator.CreateInstance(t);
        } catch {}
    }
    public void Say(string s) {
        if (v == null)
            return;
        try {
            string x = s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
            v.GetType().InvokeMember("Speak", BindingFlags.InvokeMethod, null, v,
                                     new object[] { "<pitch absmiddle=\"7\"/><rate absspeed=\"1\"/>" + x, 1 | 2 | 8 });
        } catch {}
    }
    public void Hush() {
        if (v == null)
            return;
        try {
            v.GetType().InvokeMember("Speak", BindingFlags.InvokeMethod, null, v, new object[] { "", 1 | 2 });
        } catch {}
    }
    public bool Talking {
        get {
            if (v == null)
                return false;
            try {
                object st = v.GetType().InvokeMember("Status", BindingFlags.GetProperty, null, v, null);
                return Convert.ToInt32(st.GetType().InvokeMember("RunningState", BindingFlags.GetProperty, null, st, null)) == 2;
            } catch {
                return false;
            }
        }
    }
}

// The little box that opens when you click him.
class ChatBox : Form {
    public TextBox Box = new TextBox();
    Label tip = new Label();
    public Action<string> Send;
    public Action Typed, Gone;
    bool sent;
    public ChatBox(float k, string name) {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(10, 36, 23);
        Size = new Size((int)(300 * k), (int)(62 * k));
        Box.BorderStyle = BorderStyle.None;
        Box.BackColor = BackColor;
        Box.ForeColor = Color.FromArgb(222, 252, 238);
        Box.Font = new Font("Segoe UI", 11f);
        Box.SetBounds((int)(14 * k), (int)(11 * k), (int)(272 * k), (int)(24 * k));
        Box.AccessibleName = "Talk to " + name;
        tip.ForeColor = Color.FromArgb(143, 207, 176);
        tip.Font = new Font("Segoe UI", 8.5f);
        tip.SetBounds((int)(11 * k), (int)(38 * k), (int)(280 * k), (int)(18 * k));
        Controls.Add(Box);
        Controls.Add(tip);
        Box.TextChanged += delegate {
            if (Typed != null)
                Typed();
        };
        Box.KeyDown += delegate(object o, KeyEventArgs e) {
            if (e.KeyCode == Keys.Enter) {
                e.SuppressKeyPress = true;
                string s = Box.Text.Trim();
                if (s == "")
                    return;
                sent = true;
                Hide();
                if (Send != null)
                    Send(s);
            } else if (e.KeyCode == Keys.Escape) {
                e.SuppressKeyPress = true;
                Hide();
                if (Gone != null)
                    Gone();
            }
        };
        Deactivate += delegate {
            if (Visible)
                BeginInvoke((MethodInvoker)delegate {
                    if (!Visible || ContainsFocus)
                        return;
                    Hide();
                    if (!sent && Gone != null)
                        Gone();
                });
        };
    }
    protected override CreateParams CreateParams {
        get {
            CreateParams c = base.CreateParams;
            c.ExStyle |= 0x80;
            return c;
        }
    }
    protected override void OnPaint(PaintEventArgs e) {
        using (Pen p = new Pen(Color.FromArgb(43, 245, 143), 2)) e.Graphics.DrawRectangle(p, 1, 1, Width - 2, Height - 2);
    }
    public void Open(int x, int y, string t) {
        sent = false;
        Box.Text = "";
        tip.Text = t;
        Location = new Point(x, y);
        Show();
        N.SetForegroundWindow(Handle);
        Activate();
        Box.Focus();
    }
    public void Tip(string t) {
        if (tip.Text != t)
            tip.Text = t;
    }
}

partial class App : ApplicationContext {
    readonly Settings S = Settings.Load();
    readonly Ghost body = new Ghost(), bub = new Ghost();
    readonly Buddy B = new Buddy(Environment.TickCount);
    readonly World W = new World();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Stopwatch sw = Stopwatch.StartNew();
    readonly Brain brain;
    Voice voice;
    readonly Notice see = new Notice();
    ChatBox chat;
    Mic mic, line;
    Ears ears;
    bool again;
    double bareUntil;
    bool byVoice;
    ContextMenuStrip menu;
    Bitmap frame;
    int[] big;
    double last, mediaAt, scanAt, topAt, noticeAt, watchAt;
    int scale;
    float dpi;
    readonly int me = Process.GetCurrentProcess().Id;
    readonly List<Win> wins = new List<Win>();
    Win front;
    IntPtr lastFront;
    bool down, hidden;
    Point downAt;
    readonly Queue<double[]> trail = new Queue<double[]>();
    string bubble = "";
    double bubbleEnd, talkEnd;
    int bubW, bubH, bubX = -9999, bubY;
    float petD;
    double petAt, petNext;
    Point petP;
    readonly List<double> timers = new List<double>();
    readonly Dictionary<uint, string> procs = new Dictionary<uint, string>();
    string lastWatch = "";
    double Now {
        get { return sw.Elapsed.TotalSeconds; }
    }

    public App() {
        brain = new Brain(S);
        string h = Environment.GetEnvironmentVariable("CURRY_TEST_HOST");
        if (!string.IsNullOrEmpty(h) && h.StartsWith("http://127.0.0.1")) {
            brain.Host = h;
            test = true;
            Mic.Fake = "curry-mic.raw";
        }
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
        Resize();
        W.L = Screen.PrimaryScreen.WorkingArea.Left;
        Area(Screen.PrimaryScreen);
        B.W = W;
        B.X = W.L + (W.R - W.L) * .72f;
        B.Y = W.T - 10;
        B.Air = true;
        B.Glide = true;
        B.On = -1;
        B.FallTop = B.Y;
        B.Set("glide");
        B.Say = Say;
        B.Energy = S.Energy;
        B.Look4 = delegate {
            if (doing == "" && !Focusing && front != null && see.Kind != "game" && see.Kind != "watching") {
                wantLines = true;
                poke.Set();
            }
        };
        body.MouseDown += Down;
        body.MouseMove += Move;
        body.MouseUp += Up;
        body.MouseCaptureChanged += delegate {
            if (down && !body.Capture) {
                down = false;
                if (B.Held)
                    B.Release(0, 0);
            }
        };
        body.Show();
        bub.Show();
        bodyH = body.Handle;
        hook = delegate(IntPtr a, uint ev, IntPtr w, int ob, int ch, uint th, uint tm) {
            try {
                if (w == bodyH || w == bub.Handle)
                    return;
                Front();
                poke.Set();
            } catch {}
        };
        N.SetWinEventHook(3, 3, IntPtr.Zero, hook, 0, 0, 0);
        if (S.Keys == "")
            Icons();
        find.Start();
        if (S.Fun)
            sound.Start();
        try {
            File.WriteAllText(On, me.ToString());
        } catch {}
        Menu();
        if (S.Hear)
            Hearing(true);
        Apply(Look2());
        Thread wt = new Thread(Watcher);
        wt.IsBackground = true;
        wt.Start();
        Application.ApplicationExit += delegate {
            try {
                File.Delete(On);
            } catch {}
            L.Last = DateTime.Now.ToString("yyyy-MM-dd");
            L.Save();
            S.Save();
            sound.Restore();
            if (ears != null)
                ears.Stop();
            if (line != null)
                line.Close();
        };
        Thread tg = new Thread(delegate() {
            while (true) {
                Toggle.WaitOne();
                Ui(delegate {
                    if (Now > 4)
                        Quit();
                });
            }
        });
        tg.IsBackground = true;
        tg.Start();
        string old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Momo.lnk");
        try {
            if (File.Exists(old)) {
                File.Delete(old);
                Startup(true);
            }
        } catch {}
        timer.Interval = 15;
        timer.Tick += Tick;
        timer.Start();
        Once(2.6, delegate {
            Say(brain.Ready
                    ? B.Pick("I'm back. Did you miss me?", "Reporting for duty. Loosely.", "Hey, you. What are we doing today?")
                    : "Hi, I'm " + S.Name +
                          (". I live here now. Pick me up, throw me, click me. To make me smart, right-click me and choose " +
                           "Plug in my brain."),
                true);
            B.Do("wave");
        });
    }
    readonly List<KeyValuePair<double, Action>> later = new List<KeyValuePair<double, Action>>();
    void Once(double t, Action a) { later.Add(new KeyValuePair<double, Action>(Now + t, a)); }
    void Resize() {
        scale = Math.Max(1, (int)Math.Round((S.Size == 1 ? 3f : 2f) * dpi));
        B.Scale = scale;
        B.U = scale / 2f;
        frame = new Bitmap(Figure.W * scale, Figure.H * scale, PixelFormat.Format32bppPArgb);
        big = new int[frame.Width * frame.Height];
    }
    void Area(Screen s) {
        Rectangle a = s.WorkingArea;
        W.L = a.Left;
        W.T = a.Top;
        W.R = a.Right;
        W.B = a.Bottom;
    }

    // ---------- the loop ----------
    void Tick(object o, EventArgs e) {
        try {
            double n = Now, dt = n - last;
            bool lively = doing == "ball" || doing == "swim" && !inTank || B.Held || B.Air || B.Climbing || B.Anim == "run" ||
                          B.Anim == "walk";
            if (later.Count == 0 && dt < (hidden                                   ? .25
                                          : B.Asleep                               ? .1
                                          : lively                                 ? .014
                                          : B.Busy || B.Mode != "" || bubble != "" ? .032
                                                                                   : .05))
                return;
            last = n;
            if (dt > .7 && !hidden && n > 5)
                Log.Write("Slow moment: " + dt.ToString("0.0") + "s, while using " + see.Kind);
            if (dt > .06)
                dt = .06;
            if (n > scanAt) {
                scanAt = n + (lively ? .05 : .12);
                pace = lively ? 100 : hidden ? 600 : B.On <= -1000 || B.Climbing ? 160 : 250;
                Scan();
            }
            for (int i = later.Count - 1; i >= 0; i--)
                if (n >= later[i].Key) {
                    Action a = later[i].Value;
                    later.RemoveAt(i);
                    a();
                }
            for (int i = timers.Count - 1; i >= 0; i--)
                if (n >= timers[i]) {
                    timers.RemoveAt(i);
                    B.Stop();
                    B.Wake();
                    B.Do("cheer");
                    System.Media.SystemSounds.Exclamation.Play();
                    Say("Time's up! That's your timer.", true);
                }
            if (n > mediaAt) {
                mediaAt = n + 1;
                Media();
            }
            B.Level = sound.Level;
            if (test && show != "")
                B.Level = (float)Math.Max(0, Math.Sin(n * 12)) * .3f;
            Life(n, dt);
            if (hidden || inTank)
                return;
            if (doing == "seek" && seekStep >= 1) {
                float sd = (float)dt;
                Safe("seek", delegate { SeekMove(sd); });
                if (doing == "seek" && seekStep >= 2) {
                    if (test && n > testAt) {
                        testAt = n + .1;
                        try {
                            File.WriteAllText("curry-test.txt", (int)B.X + " " + (int)B.Y + " " + B.Anim + " seek|" + bubble);
                        } catch {}
                    }
                    Paint();
                    PlaceBubble();
                    if (n > topAt)
                        Top();
                }
                return;
            }
            Point c = Cursor.Position;
            W.MouseX = c.X;
            W.MouseY = c.Y;
            if (B.Held) {
                B.Drag(c.X, c.Y);
                trail.Enqueue(new double[] { n, c.X, c.Y });
                while (trail.Count > 0 && n - trail.Peek()[0] > .09)
                    trail.Dequeue();
            }
            if (S.Fun)
                sound.Quieter = mic != null;
            if (ears != null) {
                ears.Loud = Playing;
                ears.Smart = brain.Ready;
                ears.Deaf = mic != null || (chat != null && chat.Visible && B.Mode == "listen" && brain.Ready) ||
                            (S.Voice && bubble != "");
                if (bareUntil > 0 && n > bareUntil) {
                    bareUntil = 0;
                    ears.Bare(false);
                }
            }
            if (test && File.Exists("curry-hear.txt")) {
                string[] hz = File.ReadAllText("curry-hear.txt").Trim().Split('|');
                File.Delete("curry-hear.txt");
                if (ears == null)
                    ears = new Ears();
                ears.Smart = brain.Ready;
                if (hz[0] == "bare" && bareUntil == 0)
                    Log.Write("bare off");
                else {
                    long ps = line == null ? -1 : line.Pos,
                         bk = hz.Length > 2
                                  ? (long)(32000 * double.Parse(hz[2], System.Globalization.CultureInfo.InvariantCulture))
                                  : 0;
                    Woken(hz[0], hz[1], ps < 0 ? -1 : ps - bk, ps);
                }
            }
            if (mic != null)
                Listen();
            bool talking = n < talkEnd || (S.Voice && voice != null && bubble != "" && voice.Talking);
            B.Talk = talking ? .35f + .65f * (float)Math.Abs(Math.Sin(n * 11) * Math.Sin(n * 4.3)) : 0;
            if (bubble != "" && talking)
                bubbleEnd = Math.Max(bubbleEnd, n + 1.4);
            B.Tick((float)dt);
            hisX = B.X;
            hisY = B.Y;
            hisOn = B.Climbing ? -1000 : B.On;
            if (test && n > testAt) {
                testAt = n + .1;
                try {
                    File.WriteAllText("curry-test.txt", (int)B.X + " " + (int)B.Y + " " + B.Anim + " " + B.Mode + "|" + bubble);
                } catch {}
            }
            Paint();
            PlaceBubble();
            if (chat != null && chat.Visible && B.Held)
                chat.Hide();
            if (n > noticeAt) {
                noticeAt = n + 1;
                Look();
            }
            if (n > topAt)
                Top();
        } catch (Exception x) {
            Log.Write(x.ToString());
        }
    }
    void Paint() {
        int w = Figure.W, s = scale, bw = w * s;
        int[] p = B.Fig.Px;
        for (int y = 0; y < Figure.H; y++) {
            int r = y * s * bw;
            for (int x = 0; x < w; x++) {
                int c = p[y * w + x];
                for (int k = 0; k < s; k++)
                    big[r + x * s + k] = c;
            }
            for (int k = 1; k < s; k++)
                Array.Copy(big, r, big, r + k * bw, bw);
        }
        BitmapData d =
            frame.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        Marshal.Copy(big, 0, d.Scan0, big.Length);
        frame.UnlockBits(d);
        int x0 = w, y0 = Figure.H, x1 = -1, y1 = -1;
        for (int y = 0; y < Figure.H; y++)
            for (int x = 0; x < w; x++)
                if (p[y * w + x] != 0) {
                    if (x < x0)
                        x0 = x;
                    if (x > x1)
                        x1 = x;
                    if (y < y0)
                        y0 = y;
                    if (y > y1)
                        y1 = y;
                }
        if (x1 < 0)
            return;
        int ox = (int)Math.Round(B.X) - Figure.OX * s, oy = (int)Math.Round(B.Y) - Figure.OY * s;
        int rows = (y1 - y0 + 1) * s;
        if (B.Offstage) {
            while (x0 <= x1 && ox + x0 * s < W.L)
                x0++;
            while (x1 >= x0 && ox + (x1 + 1) * s > W.R)
                x1--;
            if (x1 < x0) {
                body.Show(none, -50, -50);
                return;
            }
        }
        if (clipY != int.MaxValue) {
            rows = Math.Min(rows, clipY - oy - y0 * s);
            if (rows < 1) {
                body.Show(none, -50, -50);
                return;
            }
        }
        body.Show(frame, ox, oy, new Rectangle(x0 * s, y0 * s, (x1 - x0 + 1) * s, rows));
        int mx = (int)Math.Floor((W.MouseX - ox) / s), my = (int)Math.Floor((W.MouseY - oy) / s);
        bool on = down || B.Held;
        for (int y = my - 2; y <= my + 2 && !on; y++)
            for (int x = mx - 2; x <= mx + 2 && !on; x++)
                if (x >= 0 && y >= 0 && x < w && y < Figure.H && p[y * w + x] != 0 && W.MouseY < clipY)
                    on = true;
        body.Solid(on && !(plate != null && plate.Visible && !B.Held));
    }

    // ---------- what is on the screen ----------
    class Snap {
        public List<Win> Wins = new List<Win>();
        public List<Surf> Surfs = new List<Surf>();
        public Win Front;
        public IntPtr Last, Fore;
        public float Away;
        public string Full = "";
        public bool Under;
        public List<Surf> Lines, Found;
    }
    Snap fresh;
    readonly object gate = new object();
    readonly AutoResetEvent poke = new AutoResetEvent(false);
    volatile int pace = 250;
    // Looking at the other windows happens on its own thread, so a busy laptop can't freeze him.
    void Watcher() {
        while (true) {
            try {
                Snap s = Look2();
                lock (gate) fresh = s;
            } catch (Exception e) {
                Log.Write(e.ToString());
                Thread.Sleep(2000);
            }
            poke.WaitOne(pace);
        }
    }
    void Scan() {
        Snap s;
        lock (gate) {
            s = fresh;
            fresh = null;
        }
        if (s != null)
            Apply(s);
    }
    // ---------- lines of text he can climb on ----------
    volatile bool wantLines;
    IntPtr lineWin;
    Rectangle lineAt;
    long lineId = -1000;
    List<Surf> lines = new List<Surf>();
    Dictionary<long, int[]> prints = new Dictionary<long, int[]>();
    double linesUntil;
    float hisX, hisY;
    long hisOn;
    static byte[] Grab(Rectangle r) {
        using (Bitmap b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppRgb)) {
            using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
            BitmapData d = b.LockBits(new Rectangle(0, 0, r.Width, r.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            byte[] raw = new byte[d.Stride * r.Height];
            Marshal.Copy(d.Scan0, raw, 0, raw.Length);
            byte[] l = new byte[r.Width * r.Height];
            for (int y = 0, i = 0; y < r.Height; y++) {
                int p = y * d.Stride;
                for (int x = 0; x < r.Width; x++, p += 4)
                    l[i++] = (byte)((raw[p] * 29 + raw[p + 1] * 150 + raw[p + 2] * 77) >> 8);
            }
            b.UnlockBits(d);
            return l;
        }
    }
    int[] PrintOf(Surf s) {
        Rectangle r =
            Rectangle.Intersect(new Rectangle((int)s.X0, (int)s.Y, (int)(s.X1 - s.X0), 12), SystemInformation.VirtualScreen);
        if (r.Width < 24 || r.Height < 4)
            return null;
        return Eyes.Print(Grab(r), r.Width, r.Height);
    }
    void Lines(Snap S2) {
        Win f = S2.Front;
        bool same = f != null && f.H == lineWin && f.R == lineAt;
        if (!same && lines.Count > 0) {
            lines = new List<Surf>();
            prints.Clear();
        }
        if (wantLines) {
            wantLines = false;
            lines = new List<Surf>();
            prints.Clear();
            S2.Found = lines;
            if (f != null) {
                int top = (int)(84 * dpi);
                Rectangle r = Rectangle.Intersect(new Rectangle(f.R.X + 8, f.R.Y + top, f.R.Width - 30, f.R.Height - top - 8),
                                                  Rectangle.FromLTRB((int)W.L, (int)W.T, (int)W.R, (int)W.B));
                if (r.Width > 200 && r.Height > 120) {
                    lines = Eyes.Find(Grab(r), r.Width, r.Height, r.X, r.Y, scale / 2f, ref lineId);
                    lineWin = f.H;
                    lineAt = f.R;
                    linesUntil = Now + 75;
                    // leave out anything another window covers, and himself
                    lines.RemoveAll(delegate(Surf s) {
                        if (Math.Abs((s.X0 + s.X1) / 2 - hisX) < (s.X1 - s.X0) / 2 + 24 * scale && s.Y > hisY - 62 * scale &&
                            s.Y < hisY + 4 && s.X1 - s.X0 < 90 * scale)
                            return true;
                        foreach (Win w in S2.Wins) {
                            if (w.H == f.H)
                                break;
                            if (w.R.Left < s.X1 && w.R.Right > s.X0 && w.R.Top < s.Y + 14 && w.R.Bottom > s.Y - 4)
                                return true;
                        }
                        return false;
                    });
                    foreach (Surf s in lines) {
                        int[] q = PrintOf(s);
                        if (q != null)
                            prints[s.Id] = q;
                    }
                    S2.Found = lines;
                }
            }
        } else if (lines.Count > 0) {
            if (Now > linesUntil && hisOn > -1000) {
                lines = new List<Surf>();
                prints.Clear();
            } else {
                // did the page scroll? check the lines closest to him
                List<Surf> keep = new List<Surf>();
                foreach (Surf s in lines) {
                    bool close = hisX > s.X0 - 60 * scale && hisX < s.X1 + 60 * scale && Math.Abs(s.Y - hisY) < 100 * scale;
                    int[] was, now;
                    if (close && prints.TryGetValue(s.Id, out was) && (now = PrintOf(s)) != null) {
                        float len = s.X1 - s.X0, a = (hisX - 24 * scale - s.X0) / len, z = (hisX + 24 * scale - s.X0) / len;
                        if (!Eyes.Same(was, now, a, z))
                            continue;
                    }
                    keep.Add(s);
                }
                if (keep.Count < lines.Count) {
                    if (lines.Count - keep.Count > 1)
                        keep.Clear();
                    lines = keep;
                }
            }
        }
        S2.Lines = lines;
    }
    IntPtr lastSeen;
    Snap Look2() {
        Snap S2 = new Snap();
        bool seen = false;
        List<Win> wins = S2.Wins;
        int scale = this.scale;
        N.EnumWindows(delegate(IntPtr h, IntPtr l) {
            if (!N.IsWindowVisible(h) || N.IsIconic(h))
                return true;
            int ck;
            if (N.DwmGetWindowAttribute(h, 14, out ck, 4) == 0 && ck != 0)
                return true;
            uint pid;
            N.GetWindowThreadProcessId(h, out pid);
            if (pid == me) {
                if (h == bodyH)
                    seen = true;
                return true;
            }
            StringBuilder t = new StringBuilder(260);
            N.GetWindowText(h, t, 260);
            if (t.Length == 0)
                return true;
            StringBuilder c = new StringBuilder(80);
            N.GetClassName(h, c, 80);
            string cl = c.ToString();
            if (cl == "Progman" || cl == "WorkerW" || cl == "Shell_TrayWnd" || cl == "Shell_SecondaryTrayWnd" ||
                cl == "Windows.UI.Core.CoreWindow")
                return true;
            if ((N.GetWindowLong(h, -20) & 0x80) != 0 || (N.GetWindowLong(h, -20) & 0x20) != 0)
                return true;
            N.RECT r;
            if (N.DwmGetWindowAttribute(h, 9, out r, 16) != 0)
                N.GetWindowRect(h, out r);
            if (r.R - r.L < 120 || r.B - r.T < 60)
                return true;
            Win w = new Win();
            w.H = h;
            w.R = Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
            w.Title = t.ToString();
            w.Class = cl;
            w.Proc = Proc(pid);
            wins.Add(w);
            if (!seen && (N.GetWindowLong(h, -20) & 8) == 0)
                S2.Under = true;
            return true;
        }, IntPtr.Zero);
        IntPtr f = N.GetForegroundWindow();
        uint fp;
        N.GetWindowThreadProcessId(f, out fp);
        if (fp != me)
            lastSeen = f;
        S2.Last = lastSeen;
        S2.Fore = f;
        Win front = null;
        foreach (Win w in wins)
            if (w.H == lastSeen)
                front = w;
        S2.Front = front;
        List<Surf> L = new List<Surf>();
        for (int i = 0; i < wins.Count; i++) {
            Rectangle r = wins[i].R;
            if (r.Top < W.T + 46 * scale || r.Top > W.B - 6 * scale)
                continue;
            List<float[]> seg = new List<float[]>();
            seg.Add(new float[] { Math.Max(r.Left, W.L), Math.Min(r.Right, W.R) });
            for (int j = 0; j < i; j++) {
                Rectangle q = wins[j].R;
                if (q.Top > r.Top + 2 || q.Bottom <= r.Top + 2)
                    continue;
                List<float[]> s2 = new List<float[]>();
                foreach (float[] g in seg) {
                    if (q.Right <= g[0] || q.Left >= g[1]) {
                        s2.Add(g);
                        continue;
                    }
                    if (q.Left > g[0])
                        s2.Add(new float[] { g[0], q.Left });
                    if (q.Right < g[1])
                        s2.Add(new float[] { q.Right, g[1] });
                }
                seg = s2;
            }
            foreach (float[] g in seg)
                if (g[1] - g[0] > 30 * scale)
                    L.Add(new Surf { X0 = g[0], X1 = g[1], Y = r.Top + 1, Left = r.Left, Id = wins[i].H.ToInt64() });
        }
        L.Add(new Surf { X0 = W.L, X1 = W.R, Y = W.B, Left = W.L, Id = 0 });
        S2.Surfs = L;
        N.LASTIN li = new N.LASTIN();
        li.cb = 8;
        if (N.GetLastInputInfo(ref li))
            S2.Away = unchecked((uint)Environment.TickCount - li.time) / 1000f;
        // step aside for games and full-screen video, but not for the desktop, the taskbar or anything else that belongs to Windows
        if (front != null && front.H == f &&
            !Regex.IsMatch(front.Proc,
                           "^(explorer|lively.*|ShellExperienceHost|StartMenuExperienceHost|SearchHost|SearchApp|SearchUI|" +
                               "LockApp|TextInputHost|ShellHost|ApplicationFrameHost|SnippingTool|ScreenClippingHost)$",
                           RegexOptions.IgnoreCase)) {
            Rectangle sc = Screen.FromHandle(f).Bounds;
            int st = N.GetWindowLong(f, -16);
            if (front.R.Left <= sc.Left && front.R.Top <= sc.Top && front.R.Right >= sc.Right && front.R.Bottom >= sc.Bottom &&
                (st & 0xC00000) != 0xC00000 && (st & 0x1000000) == 0)
                S2.Full = front.Proc + " / " + front.Class;
        }
        try {
            Lines(S2);
        } catch (Exception e) {
            lines = new List<Surf>();
            Log.Write("Lines: " + e.Message);
        }
        return S2;
    }
    // Whenever another window comes to the front, step straight back in front of it.
    IntPtr bodyH;
    double topUntil;
    void Front() {
        topUntil = Now + 1.6;
        Top();
    }
    N.EventProc hook;
    void Top() {
        if (hidden || inTank)
            return;
        topAt = Now + (Now < topUntil ? .1 : 2);
        N.SetWindowPos(body.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        N.SetWindowPos(bub.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        if (ballOn && ballW != null)
            N.SetWindowPos(ballW.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
    }
    IntPtr lastFore;
    double fullSince = -1;
    void Apply(Snap s) {
        wins.Clear();
        wins.AddRange(s.Wins);
        bool newFront = s.Last != lastFront || s.Fore != lastFore;
        lastFore = s.Fore;
        front = s.Front;
        lastFront = s.Last;
        W.Front = front == null ? 0 : front.H.ToInt64();
        W.Surfs = s.Surfs;
        if (s.Lines != null)
            W.Surfs.AddRange(s.Lines);
        if (s.Found != null && !hidden) {
            if (test)
                Log.Write("Found " + s.Found.Count + " lines");
            B.Explore(s.Found);
        }
        W.Away = s.Away;
        if (newFront || s.Under)
            Front();
        if (s.Full == "")
            fullSince = -1;
        else if (fullSince < 0)
            fullSince = Now;
        bool film = s.Full != "" && show == "video" && front != null && front.H == showWin,
             full = fullSince >= 0 && Now - fullSince > 2 && !film;
        {
            Screen sc = Screen.PrimaryScreen;
            float bot = film && Screen.FromHandle(front.H).Primary ? sc.Bounds.Bottom : sc.WorkingArea.Bottom;
            if (Math.Abs(W.B - bot) > 1) {
                W.B = bot;
                foreach (Surf q in W.Surfs)
                    if (q.Id == 0)
                        q.Y = bot;
            }
        }
        if (full != hidden && !B.Held && !inTank) {
            hidden = full;
            Log.Write(full ? "Stepped aside for " + s.Full : "Came back");
            body.Visible = !full;
            bub.Visible = !full;
            if (!full)
                Top();
            if (full) {
                bubble = "";
                Hush();
                if (chat != null)
                    chat.Hide();
            }
        }
    }
    string Proc(uint pid) {
        string s;
        if (procs.TryGetValue(pid, out s))
            return s;
        try {
            using (Process p = Process.GetProcessById((int)pid)) s = p.ProcessName;
        } catch {
            s = "";
        }
        if (procs.Count > 300)
            procs.Clear();
        procs[pid] = s;
        return s;
    }

    // ---------- noticing what you do ----------
    void Look() {
        bool calm = doing == "" && !Focusing && !inTank && queue.Count == 0 && !B.Held && !B.Air && B.Mode == "" &&
                    bubble == "" && !B.Asleep && !B.Quiet && (chat == null || !chat.Visible) && W.Away < 60;
        if (W.Away > 300)
            see.Rested();
        string s = see.Update(front == null ? "" : front.Proc, front == null ? "" : front.Title, S.Chatty, calm && show == "");
        if (s != null) {
            if (!B.Busy)
                B.Do(B.Pick("wave", "point", "shrug", "nod", "inspect"));
            Say(s, false);
            return;
        }
        if (!S.Watch || !brain.Ready || !calm || Now < watchAt || front == null || DateTime.Now < brain.SleepyUntil || brain.Busy)
            return;
        if (Notice.Private(front.Proc, front.Title) || see.Kind == "youtube" || see.Kind == "watching" || see.Kind == "game" ||
            see.Kind == "music" || see.Kind == "") {
            watchAt = Now + 30;
            return;
        }
        watchAt = Now + (S.Chatty == 2 ? 240 : 480);
        IntPtr h = front.H;
        byte[] j = Shot(h);
        if (j == null)
            return;
        string m = B.Asleep ? "" : "inspect";
        B.Do(m);
        B.Emit("dot", 1, 0x2bf58f);
        brain.Ask("Glance at my screen. Is anything actually wrong, or worth a tip?" +
                      (lastWatch == "" ? "" : " You already said this, so don't repeat it: " + lastWatch),
                  null, j, see.Doing, true, false, null, delegate(Reply r) {
                      Ui(delegate {
                          if (r.Error != "" || r.Say == "" || r.Say.ToUpperInvariant().Contains("SKIP") || lastFront != h ||
                              B.Held)
                              return;
                          lastWatch = r.Say;
                          see.Spoke();
                          B.Stop();
                          B.Emit("bulb", 1, 0xffe08a);
                          B.Do("point");
                          Say(r.Say, true);
                      });
                  });
    }
    // ---------- music and videos ----------
    readonly Sound sound = new Sound();
    string show = "", showTitle = "", lastLine = "";
    bool seatTold;
    double showSince, showOver, remarkAt;
    IntPtr showWin;
    int remarks;
    void Media() {
        if (doing != "" || Focusing) {
            if (show != "") {
                show = "";
                showWin = IntPtr.Zero;
                B.Party("", B.X);
            }
            if (Focusing && doing == "" && !hidden)
                B.Party("focus", W.R - 90 * scale);
            return;
        }
        string kind = "", title = "";
        Win w = null;
        string p = S.Fun ? sound.Playing : "";
        if (test && File.Exists("curry-sound.txt")) {
            string[] z = File.ReadAllText("curry-sound.txt").Trim().Split('|');
            if (z.Length > 1) {
                kind = z[0];
                title = z[1];
                w = front;
            }
        }
        if (p != "") {
            foreach (Win q in wins)
                if (string.Equals(q.Proc, p, StringComparison.OrdinalIgnoreCase)) {
                    if (w == null || front != null && q.H == front.H)
                        w = q;
                }
            title = w == null ? "" : w.Title;
            bool seen = w != null && (front == null || w.H == front.H || Covered(w) < .4);
            kind = Sound.Kind(p.ToLowerInvariant(), title, seen);
            if (kind == "music" && show == "video" && w != null && w.H == showWin && title == showTitle && seen)
                kind = "video";
            if (see.Kind == "game" && kind == "music" && front != null && front.Proc == p)
                kind = "";
        }
        if (kind == "") {
            if (show != "") {
                if (showOver == 0)
                    showOver = Now;
                if (Now - showOver > 1.5) {
                    bool v = show == "video", chat2 = Now - showSince > 40;
                    show = "";
                    B.Party("", B.X);
                    showWin = IntPtr.Zero;
                    if (v && chat2 && !hidden && S.Chatty > 0 && bubble == "" && B.Chance(.45f))
                        Say(B.Pick("Hey, I was watching that!", "Intermission? Okay. I'll guard the popcorn.",
                                   "And... pause. Classic.", "I have opinions about that ending."),
                            false);
                }
            }
            return;
        }
        showOver = 0;
        float seat = w == null ? W.L + (W.R - W.L) * .8f : w.R.Left + w.R.Width * .8f;
        seat = Math.Max(W.L + 60 * scale, Math.Min(W.R - 50 * scale, seat));
        bool fresh2 = kind != show;
        if (fresh2) {
            show = kind;
            showSince = Now;
            remarks = 0;
            remarkAt = Now + (kind == "video" ? 28 : 9);
            Log.Write("Enjoying " + kind);
        }
        if (kind == "video" && !seatTold && Now - showSince > 14 && !fresh2) {
            seatTold = true;
            Log.Write("Video check: " + B.Anim + ", on " + B.On + ", mode '" + B.Mode + "'" + (hidden ? ", hidden" : ""));
        }
        if (fresh2)
            seatTold = false;
        showWin = w == null ? IntPtr.Zero : w.H;
        bool other = title != showTitle;
        if (other && !fresh2)
            remarkAt = Math.Max(Now + (kind == "video" ? 25 : 6), Math.Min(remarkAt, Now + (kind == "video" ? 60 : 90)));
        showTitle = title;
        B.Party(kind, seat);
        if (hidden || Now < remarkAt || S.Chatty == 0 || bubble != "" || B.Mode != "" || B.Held || B.Air || mic != null ||
            (chat != null && chat.Visible))
            return;
        double gap = S.Chatty == 2 ? 110 : 230;
        remarkAt = Now + gap * (.8 + B.R(0, .6f));
        remarks++;
        string t = Sound.Clean(title);
        bool priv = Notice.Private(p, title);
        if (kind == "music") {
            remarkAt += gap;
            string song = t.Length > 2 && t.Length < 60 &&
                                  !Regex.IsMatch(t, "^(spotify|youtube|soundcloud|music)", RegexOptions.IgnoreCase) && !priv &&
                                  Regex.IsMatch(t, " [-\u2013] ")
                              ? Regex.Split(t, " [-\u2013] ")[0]
                              : "";
            Remark(song != "" && B.Chance(.6f)
                       ? B.Pick("Ooh, " + song + ". Good pick.", song + "! Turn it up.", "Okay " + song + ", I see you.")
                       : B.Pick("This one's a banger.", "My antenna is tapping.", "Don't mind me, I'm in the zone.",
                                "I know all the words. None of them are correct.", "Turn it up a little?",
                                "This is my song. They're all my song."));
            return;
        }
        string[] lines2 = { "Shh. This is the good part.",
                            "You can't have any popcorn. It's pixel popcorn.",
                            "I'd give this four popcorns out of five.",
                            "Wait, go back. I blinked.",
                            "These glasses do nothing and I love them.",
                            "Okay, one more episode. I didn't say that.",
                            "I saw that coming. I did not see that coming." };
        string canned = B.Pick(lines2);
        if (!brain.Ready || priv || DateTime.Now < brain.SleepyUntil || brain.Busy || w == null) {
            Remark(canned);
            return;
        }
        byte[] j = S.Peek ? Shot(w.H) : null;
        if (j == null && remarks % 2 == 0) {
            Remark(canned);
            return;
        }
        IntPtr hw = w.H;
        brain.Ask(
            "MOVIE NIGHT. The video is called: \"" + (t.Length > 140 ? t.Substring(0, 140) : t) + "\"." +
                (j != null ? " The picture is what is on screen right now." : " You can't see the picture, only this title.") +
                (lastLine == "" ? "" : " You already said: " + lastLine),
            null, j, "a video", true, false, null, delegate(Reply r) {
                Ui(delegate {
                    if (show != "video" || showWin != hw || B.Held || bubble != "" || B.Mode != "")
                        return;
                    if (r.Error != "" || r.Say == "") {
                        Remark(canned);
                        return;
                    }
                    if (r.Say.ToUpperInvariant().Contains("SKIP"))
                        return;
                    Remark(r.Say);
                });
            });
    }
    void Remark(string s) {
        if (s == lastLine)
            return;
        lastLine = s;
        see.Spoke();
        Say(s, false);
    }
    double Covered(Win w) {
        double a = Math.Max(1.0, w.R.Width * (double)w.R.Height), c = 0;
        foreach (Win q in wins) {
            if (q.H == w.H)
                break;
            Rectangle i = Rectangle.Intersect(q.R, w.R);
            c = Math.Max(c, i.Width * (double)i.Height / a);
        }
        return c;
    }
    byte[] Shot(IntPtr h) {
        try {
            N.RECT q;
            if (N.DwmGetWindowAttribute(h, 9, out q, 16) != 0)
                N.GetWindowRect(h, out q);
            Rectangle r = Rectangle.Intersect(Rectangle.FromLTRB(q.L, q.T, q.R, q.B), SystemInformation.VirtualScreen);
            if (r.Width < 40 || r.Height < 40)
                return null;
            using (Bitmap b = new Bitmap(r.Width, r.Height)) {
                using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                float k = Math.Min(1, 1400f / Math.Max(r.Width, r.Height));
                using (Bitmap s = new Bitmap(b, Math.Max(1, (int)(r.Width * k)), Math.Max(1, (int)(r.Height * k)))) using (
                    MemoryStream m = new MemoryStream()) {
                    s.Save(m, ImageFormat.Jpeg);
                    return m.ToArray();
                }
            }
        } catch (Exception e) {
            Log.Write(e.ToString());
            return null;
        }
    }
    void Ui(Action a) {
        try {
            body.BeginInvoke((MethodInvoker)delegate {
                try {
                    a();
                } catch (Exception e) {
                    Log.Write(e.ToString());
                }
            });
        } catch {}
    }

    // ---------- mouse ----------
    void Down(object o, MouseEventArgs e) {
        if (doing == "seek" && seekStep >= 1) {
            Safe("seek", delegate { Found(""); });
            return;
        }
        if (e.Button == MouseButtons.Left) {
            down = true;
            downAt = Cursor.Position;
            trail.Clear();
            body.Capture = true;
        }
    }
    void Move(object o, MouseEventArgs e) {
        Point c = Cursor.Position;
        if (down && !B.Held && Math.Abs(c.X - downAt.X) + Math.Abs(c.Y - downAt.Y) > 6) {
            Hush();
            bubble = "";
            if (chat != null)
                chat.Hide();
            StopMic();
            B.Grab(c.X, c.Y);
        }
        if (!down) {
            double n = Now;
            if (n - petAt > .4)
                petD = 0;
            petAt = n;
            petD += Math.Abs(c.X - petP.X);
            petP = c;
            if (petD > 520 * dpi && n > petNext && !B.Busy && B.Mode == "") {
                petNext = n + 12;
                petD = 0;
                B.Wake();
                B.Do("love");
                if (B.Chance(.4f))
                    Say(B.Pick("Okay, that's nice.", "Don't tell anyone I like this.", "A little to the left."), false);
            }
        }
    }
    void Up(object o, MouseEventArgs e) {
        if (e.Button == MouseButtons.Right) {
            N.SetForegroundWindow(body.Handle);
            Marks();
            menu.Show(Cursor.Position);
            return;
        }
        if (!down)
            return;
        down = false;
        body.Capture = false;
        if (B.Held) {
            double vx = 0, vy = 0;
            Point c = Cursor.Position;
            if (trail.Count > 1) {
                double[] a = trail.Peek();
                double t = Math.Max(.016, Now - a[0]);
                vx = (c.X - a[1]) / t;
                vy = (c.Y - a[2]) / t;
            }
            Area(Screen.FromPoint(c));
            poke.Set();
            B.Release((float)vx, (float)vy);
        } else
            Talk();
    }

    // ---------- "Hey Curry" ----------
    void Hearing(bool on) {
        if (ears != null) {
            ears.Stop();
            ears = null;
        }
        if (!on) {
            if (mic == null)
                Hang();
            return;
        }
        if (line == null) {
            line = new Mic();
            if (!line.Open())
                line = null;
        }
        ears = new Ears();
        ears.Smart = brain.Ready;
        ears.Heard = delegate(string k, string t, long a, long z) {
            Ui(delegate { Woken(k, t, a, z); });
        };
        ears.Maybe = delegate {
            Ui(delegate {
                if (brain.Ready)
                    brain.Warm();
            });
        };
        ears.Names = delegate {
            for (int i = 0; i < 50 && !find.Ready; i++)
                Thread.Sleep(100);
            return find.AppNames();
        };
        ears.Start(S.Name, line);
        Once(9, delegate {
            if (ears != null && !ears.Ready && ears.Problem != "")
                Log.Write("Can't listen for his name: " + ears.Problem);
        });
    }
    void Woken(string kind, string text, long a, long z) {
        if (inTank)
            BackOut("");
        if (doing == "seek" || doing == "swim")
            EndPlay("");
        queue.Clear();
        if (hidden || mic != null)
            return;
        if (kind == "bare" && Now > bareUntil)
            return;
        if (chat != null && chat.Visible)
            chat.Hide();
        if (!B.Held) {
            if (!B.Climbing && !B.Air)
                B.Stop();
            B.Wake();
        }
        B.Emit("bang", 1, 0x2bf58f);
        bareUntil = 0;
        ears.Bare(false);
        again = false;
        if (kind == "command" || kind == "bare") {
            Heard(text, null);
            return;
        }
        Hush();
        // From here he keeps recording on the same line until you stop talking, so pauses don't cut your question off.
        byName = true;
        if (brain.Ready) {
            brain.Warm();
            bool ask = kind == "ask";
            if (a >= 0 ? Take(ask ? a : z, ask ? a : z + 9000, ask ? .7 : .85) : Take(-1, -1, .85)) {
                if (!ask) {
                    bubble = B.Pick("Yeah?", "I'm listening.", "What's up?");
                    bubbleEnd = Now + 3;
                    DrawBubble();
                } else if (a >= 0)
                    bubble = "";
                return;
            }
        }
        if (kind == "ask" && !brain.Ready) {
            Heard("", null);
            return;
        }
        bareUntil = Now + 7;
        ears.Bare(true);
        B.Do("listen");
        Say(brain.Ready ? "I can't reach the microphone." : B.Pick("Yeah? Tell me a trick or a command.", "What do you need?"),
            true);
    }
    bool Take(long start, long talk, double quiet) {
        if (line == null) {
            line = new Mic();
            if (!line.Open()) {
                line = null;
                return false;
            }
        }
        if (start < 0)
            start = talk = line.Pos;
        line.Begin(start, talk, quiet);
        loudTake = Playing;
        line.Cap = loudTake ? 8 : 12;
        mic = line;
        asked++;
        partAt = -1;
        B.Mode = "listen";
        return true;
    }
    bool loudTake, byName;
    bool Playing {
        get { return show != "" || (S.Fun && sound.Now); }
    }
    void Hang() {
        if (line != null) {
            line.Close();
            line = null;
        }
    }
    // ---------- talking with him ----------
    void Talk() {
        if (mic != null) {
            FinishMic(false);
            return;
        }
        queue.Clear();
        Hush();
        bubble = "";
        B.Stop();
        B.Wake();
        B.Mode = "listen";
        brain.Warm();
        if (chat == null) {
            chat = new ChatBox(dpi, S.Name);
            chat.Send = delegate(string s) {
                StopMic();
                B.Mode = "";
                Heard(s, null);
            };
            chat.VisibleChanged += delegate {
                if (!chat.Visible) {
                    Front();
                    Once(.03, Front);
                    poke.Set();
                }
            };
            chat.Typed = delegate {
                if (chat.Box.Text != "") {
                    StopMic();
                    chat.Tip("Press Enter to send");
                }
            };
            chat.Gone = delegate {
                if (mic == null || !mic.Spoke) {
                    StopMic();
                    B.Mode = "";
                }
            };
        }
        int x = (int)B.X - chat.Width / 2, y = (int)B.Y - 62 * scale - chat.Height;
        if (y < W.T + 4)
            y = (int)B.Y - chat.Height - 4;
        if (y + chat.Height > W.B - 2)
            y = (int)W.B - chat.Height - 2;
        x = Math.Max((int)W.L + 4, Math.Min((int)W.R - chat.Width - 4, x));
        if (y > B.Y - 60 * scale && Math.Abs(x + chat.Width / 2 - B.X) < chat.Width / 2 + 20 * scale)
            x = B.X > (W.L + W.R) / 2 ? (int)B.X - chat.Width - 22 * scale : (int)B.X + 22 * scale;
        bool ears = false;
        if (brain.Ready)
            ears = Take(-1, -1, .95);
        again = byName = false;
        chat.Open(x, y,
                  ears          ? "Listening... just talk, or type"
                  : brain.Ready ? "No microphone found. Type instead"
                                : "Type a command, like: close this");
    }
    void Listen() {
        if (B.Held) {
            StopMic();
            B.Mode = "";
            return;
        }
        string r = mic.Poll();
        if (r == "") {
            if (mic.Spoke && chat != null && chat.Visible)
                chat.Tip("I hear you...");
            return;
        }
        FinishMic(r == "silent");
    }
    void FinishMic(bool silent) {
        bool spoke = mic.Spoke;
        byte[] w = mic.End();
        mic = null;
        if (!S.Hear)
            Hang();
        if (silent || !spoke) {
            if (chat != null && chat.Visible)
                chat.Tip("Type here, or click me again to talk");
            else
                B.Mode = "";
            return;
        }
        if (chat != null)
            chat.Hide();
        Heard(null, w);
    }
    void StopMic() {
        if (mic != null) {
            mic.End();
            mic = null;
            if (!S.Hear)
                Hang();
        }
    }

    void Heard(string s, byte[] wav) {
        see.Spoke();
        if (s != null && Command(s))
            return;
        if (!brain.Ready) {
            B.Mode = "";
            B.Do("shrug");
            if (s != null && Regex.IsMatch(s.ToLowerInvariant(), @"^(hi|hey|hello|yo|sup)\b")) {
                Say("Hey! Good to see you.", true);
                return;
            }
            Say("I'd love to answer that, but my brain isn't plugged in yet. Right-click me and pick Plug in my brain. It's " +
                    "free.",
                true);
            return;
        }
        bool look = s != null &&
                    Regex.IsMatch(s.ToLowerInvariant(),
                                  @"\b(look at|on my screen|my screen|this (right|wrong|correct|okay|ok|good)|what('?s| " +
                                      @"is) (this|that|wrong)|(am i|is it|did i).*(right|wrong|correct)|check (this|my)|see " +
                                      @"this|read this|explain this|fix this)\b");
        Think(s, wav, look);
    }
    void Think(string s, byte[] wav, bool look) { Think(s, wav, look, false); }
    void Think(string s, byte[] wav, bool look, bool hard) {
        byte[] j = null;
        if (look) {
            if (front == null)
                look = false;
            else if (Notice.Private(front.Proc, front.Title)) {
                B.Mode = "";
                B.Do("shake");
                Say("That looks private, so I'm not looking at it. Copy me the part you want help with.", true);
                return;
            } else
                j = Shot(front.H);
        }
        brain.Noisy = wav != null && loudTake;
        bool loud = brain.Noisy;
        int id = ++asked;
        partAt = 0;
        B.Mode = "think";
        string doingNow =
            (front == null ? "the desktop with their wallpaper, no window is open" : see.Doing) + GameNow() + NotesNow();
        if (!brain.Ask(s, wav, j, doingNow, false, hard,
                       delegate(string t, string h) {
                           Ui(delegate {
                               if (id == asked && !(loud && byName && h == ""))
                                   Partly(t, h);
                           });
                       },
                       delegate(Reply r) {
                           Ui(delegate {
                               if (id != asked)
                                   return;
                               partAt = -1;
                               if (loud && byName && r.Error == "" && r.Heard == "") {
                                   B.Mode = "";
                                   bubble = "";
                                   Log.Write("That was the video, not you");
                                   return;
                               }
                               Answer(r, s, look, hard);
                           });
                       })) {
            B.Mode = "";
            Say("Hang on, still thinking about the last one.", false);
        }
    }
    // His words appear while the rest is still coming in.
    int asked;
    double partAt = -1;
    void Partly(string t, string h) {
        if (partAt >= 0 && t == "" && h.Trim() != "" && !hidden && !B.Held) {
            bubble = "\u201c" + h.Trim() + "\u201d";
            bubbleEnd = Now + 8;
            DrawBubble();
            return;
        }
        if (partAt < 0 || hidden || B.Held || Now - partAt < .12)
            return;
        int cut = t.LastIndexOf(' ');
        if (cut < 8)
            return;
        partAt = Now;
        B.Mode = "";
        bubble = t.Substring(0, cut);
        bubbleEnd = Now + 9;
        talkEnd = Now + .6;
        DrawBubble();
    }
    void Answer(Reply r, string s, bool looked, bool hard) {
        B.Mode = "";
        if (r.Error != "") {
            B.Do(r.Error == "tired" ? "yawn" : "shrug");
            Say(r.Error == "tired"     ? "My free brain is out of breath. Give me a minute and ask again."
                : r.Error == "key"     ? "Google didn't accept my key. Right-click me and plug in my brain again."
                : r.Error == "offline" ? "I can't reach the internet."
                : r.Error == "blocked" ? "I can't answer that one."
                                       : "My brain hiccuped. Try again?",
                true);
            return;
        }
        if (s == null && r.Heard == "" && !again && brain.Ready && !B.Held) {
            again = true;
            B.Do("shrug");
            Say(r.Say != "" ? r.Say : "I didn't catch that. Say it again?", true);
            Once(S.Voice ? 2.2 : .3, delegate {
                if (mic == null && !hidden)
                    Take(-1, -1, .95);
            });
            return;
        }
        if (s == null && r.Heard != "" && Command(r.Heard)) {
            Log.Write("Did it from what he heard");
            return;
        }
        string said = (s ?? r.Heard).ToLowerInvariant();
        if (r.Do == "open" && !Regex.IsMatch(said, @"\b(open|launch|start|run|go to|go on|take me|pull up|bring up|show|put " +
                                                       @"on|play|get|find|load|switch to|abre|need)\b")) {
            Log.Write("Did not open anything, nobody asked for that");
            r.Do = "none";
            if (Regex.IsMatch(r.Say, @"^\W*(opening|launching)", RegexOptions.IgnoreCase))
                r.Say = "I'm not sure I got that. Say it again?";
        }
        if (!hard && !looked && said != "" && r.Look && (r.Do == "" || r.Do == "none")) {
            if (front != null) {
                Think(said, null, true);
                return;
            }
            B.Do("think");
            Think(said, null, false, true);
            return;
        }
        if (!hard && r.Hard && said != "" && r.Say != "" && (r.Do == "" || r.Do == "none"))
            DoubleCheck(said, r.Say, asked);
        if (r.Do != "" && r.Do != "none")
            Log.Write("Does: " + r.Do);
        if (!Settings.Nothing(r.Remember) && r.Remember.Length < 200 && !Regex.IsMatch(r.Remember, @"\d[\d \-]{11,}")) {
            S.Facts.Add(r.Remember);
            while (S.Facts.Count > 30)
                S.Facts.RemoveAt(0);
            S.Save();
        }
        bool did = !looked && r.Do != "" && r.Do != "none" && Act(r.Do, r.Arg, r.Say);
        if (!did) {
            if (show != "video" && Array.IndexOf(Brain.Tricks.Split(','), r.Mood) >= 0)
                B.Do(r.Mood);
            Say(r.Say, true);
        }
    }

    // ---------- tricks that need no AI ----------
    bool Command(string raw) {
        string s = Regex.Replace(raw.ToLowerInvariant().Trim(), @"[.!?,]+$", "");
        s = Regex.Replace(s,
                          "^(hey |hi |ok |okay |yo )?(" + Regex.Escape(S.Name.ToLowerInvariant()) +
                              "[, ]+)?(can you |could you |please |pls )*",
                          "");
        s = Regex.Replace(s, @"( please| pls| for me| now)+$", "");
        if (LifeCommand(s))
            return true;
        if (s.Split(' ').Length > 8)
            return false;
        Match m;
        if (maybe != null && Now < maybeUntil) {
            if (Regex.IsMatch(s, @"^(yes|yeah|yep|yup|ya|sure|ok|okay|correct|right|that one|open it|do it)\b")) {
                B.Mode = "";
                Launch(maybe, "");
                return true;
            }
            if (Regex.IsMatch(s, @"^(no|nah|nope|cancel|never ?mind|wrong)\b")) {
                maybe = null;
                B.Mode = "";
                B.Do("nod");
                Say("Okay. Say the name again, or a different part of it.", true);
                return true;
            }
        }
        if (Regex.IsMatch(s, @"^(turn (yourself )?off|shut ?down|power off|good ?bye|bye|bye bye|go home|exit yourself)$")) {
            Quit();
            return true;
        }
        if (Regex.IsMatch(s, @"^close (this |the |that )?tab$"))
            return Act("close_tab", "", "");
        if (Regex.IsMatch(s, @"^(close|exit|shut)( this| it| that| the| window| app| down this)*$"))
            return Act("close_window", "", "");
        m = Regex.Match(s, @"^close (.+)$");
        if (m.Success && FindWin(m.Groups[1].Value) != null)
            return Act("close_window", m.Groups[1].Value, "");
        if (Regex.IsMatch(s, @"^minimi[sz]e( this| it| that| window)*$"))
            return Act("minimize", "", "");
        m = Regex.Match(s, @"^(open|launch|start)( up)? (.+)$");
        if (m.Success && !Regex.IsMatch(s, @"\b(timer|over|again|with|explaining|telling|talking)\b"))
            return Act("open", m.Groups[3].Value, "");
        m = Regex.Match(s, @"^(search|google|look up)( for| up)? (.+)$");
        if (m.Success)
            return Act("search", m.Groups[3].Value, "");
        m = Regex.Match(s, @"^(set )?(a |an )?timer( for)? (\d+) ?(m|min|mins|minute|minutes)?$");
        if (!m.Success)
            m = Regex.Match(s, @"^(set )?(a )?()(\d+) ?(min|mins|minute|minutes) timer$");
        if (m.Success)
            return Act("timer", m.Groups[4].Value, "");
        if (Regex.IsMatch(s, @"^(play|pause|stop)( the)?( music| song| video)?$"))
            return Act("play_pause", "", "");
        if (Regex.IsMatch(s, @"^(next|skip)( this| the)?( song| track| one)?$"))
            return Act("next_song", "", "");
        if (Regex.IsMatch(s, @"^(previous|last) (song|track)$"))
            return Act("previous_song", "", "");
        if (Regex.IsMatch(s, @"^(turn it up|volume up|louder)$"))
            return Act("volume_up", "", "");
        if (Regex.IsMatch(s, @"^(turn it down|volume down|quieter)$"))
            return Act("volume_down", "", "");
        if (Regex.IsMatch(s, @"^(mute|unmute)$"))
            return Act("mute", "", "");
        if (Regex.IsMatch(s, @"^(go away|move|hide|get out of the way|shoo|get lost)$"))
            return Act("hide", "", "");
        if (Regex.IsMatch(s, @"^(come here|come back|come)$"))
            return Act("come", "", "");
        if (Regex.IsMatch(s, @"^(shut up|be quiet|quiet|shush|shh+)$")) {
            B.Mode = "";
            S.Chatty = 0;
            S.Save();
            Hush();
            bubble = "";
            B.Do("nod");
            return true;
        }
        Match vo = Regex.Match(s, @"^(turn )?(your |the )?voice (on|off)$|^turn (on|off) (your |the )?voice$|^(speak|talk) " +
                                      @"(out loud|aloud)$|^stop (speaking|talking)( out loud)?$");
        if (vo.Success) {
            S.Voice = !(s.Contains("off") || s.StartsWith("stop"));
            Hush();
            S.Save();
            B.Mode = "";
            B.Do("nod");
            Say(S.Voice ? "Testing, testing. Can you hear me?" : "Voice off. I'll stick to bubbles.", true);
            return true;
        }
        if (Regex.IsMatch(s, @"^(explore|go explore|look around|climb( something)?)$")) {
            B.Mode = "";
            B.Stop();
            B.StayUntil = B.HideUntil = 0;
            B.Do("curious");
            B.Then(delegate {
                if (B.Look4 != null)
                    B.Look4();
            });
            return true;
        }
        if (s == "jump") {
            B.Mode = "";
            B.Stop();
            B.Plan.Add(new Act("hop"));
            return true;
        }
        if (s == "cartwheel") {
            B.Mode = "";
            B.Stop();
            B.Do(s);
            return true;
        }
        if (Regex.IsMatch(s, @"^(sleep|go to sleep|nap)$")) {
            B.Mode = "";
            B.Stop();
            B.Do("yawn");
            B.Do("sleep");
            return true;
        }
        s = Regex.Replace(s, @"^(do |show me )?(a |some |the )?", "");
        if (s == "work out" || s == "workout" || s == "weights")
            s = "lift";
        if (s == "jumping jacks")
            s = "jacks";
        if (s == "laugh" || Array.IndexOf(Brain.Tricks.Split(','), s) >= 0) {
            B.Mode = "";
            B.Stop();
            B.Do(s);
            return true;
        }
        return false;
    }
    Win FindWin(string q) {
        q = q.ToLowerInvariant().Trim();
        if (q.Length < 2)
            return null;
        foreach (Win w in wins)
            if (w.Proc.ToLowerInvariant().Replace(" ", "").Contains(q.Replace(" ", "")) || w.Title.ToLowerInvariant().Contains(q))
                return w;
        return null;
    }

    bool Act(string act, string arg, string say) {
        B.Mode = "";
        string line = say;
        switch (act) {
        case "close_window":
        case "minimize": {
            Win w = arg == "" ? front : FindWin(arg);
            if (w == null) {
                B.Do("shrug");
                Say(arg == "" ? "There's nothing open to close." : "I can't find that window.", true);
                return true;
            }
            bool min = act == "minimize";
            IntPtr h = w.H;
            float bx = w.R.Right - (min ? 115 : 23) * dpi, by = w.R.Top + 16 * dpi;
            Say(line != "" ? line : B.Pick("On it.", "Climbing. Give me a second.", "Say no more."), true);
            B.Press(h.ToInt64(), bx, by, delegate {
                if (!N.IsWindow(h))
                    return;
                if (min)
                    N.ShowWindow(h, 6);
                else {
                    N.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero);
                    Once(1.6, delegate {
                        if (N.IsWindow(h) && N.IsWindowVisible(h))
                            Say("It wants to ask you something first. Probably about saving.", true);
                        else if (B.Chance(.5f))
                            Say(B.Pick("Gone.", "Boop.", "And it's closed."), false);
                    });
                }
            });
            return true;
        }
        case "close_tab": {
            Win w = front;
            if (w == null || !Regex.IsMatch(w.Proc.ToLowerInvariant(),
                                            "brave|chrome|edge|firefox|opera|vivaldi|code|notepad|terminal|explorer")) {
                B.Do("shrug");
                Say("I don't see any tabs in this window.", true);
                return true;
            }
            IntPtr h = w.H;
            Say(line != "" ? line : B.Pick("Tab? What tab?", "Going up.", "On it."), true);
            B.Press(h.ToInt64(), w.R.Left + Math.Min(220 * dpi, w.R.Width * .4f), w.R.Top + 16 * dpi, delegate {
                if (!N.IsWindow(h))
                    return;
                N.SetForegroundWindow(h);
                Once(.12, delegate {
                    if (N.GetForegroundWindow() == h)
                        N.Combo(0x11, 0x57);
                });
            });
            return true;
        }
        case "open":
            Open(arg, "");
            return true;
        case "search":
            if (arg == "")
                return false;
            Go("https://www.google.com/search?q=" + Uri.EscapeDataString(arg));
            B.Do("inspect");
            Say(line != "" ? line : "Looking it up.", true);
            return true;
        case "timer": {
            double mn;
            if (!double.TryParse(Regex.Match(arg, @"[\d.]+").Value, System.Globalization.NumberStyles.Float,
                                 System.Globalization.CultureInfo.InvariantCulture, out mn) ||
                mn <= 0 || mn > 600)
                return false;
            timers.Add(Now + mn * 60);
            B.Do("nod");
            Say(line != "" ? line : mn + (mn == 1 ? " minute" : " minutes") + ". I'm counting.", true);
            return true;
        }
        case "play_pause":
            N.Key(0xB3);
            break;
        case "next_song":
            N.Key(0xB0);
            break;
        case "previous_song":
            N.Key(0xB1);
            break;
        case "volume_up":
            for (int i = 0; i < 5; i++)
                N.Key(0xAF);
            break;
        case "volume_down":
            for (int i = 0; i < 5; i++)
                N.Key(0xAE);
            break;
        case "mute":
            N.Key(0xAD);
            break;
        case "hide":
            B.Stop();
            B.HideUntil = B.Clock + 1200;
            B.GoTo(0, B.X > (W.L + W.R) / 2 ? W.R - 22 * scale : W.L + 22 * scale);
            B.Do("sit");
            Say(line != "" ? line : B.Pick("Fine. I'll be in the corner.", "Rude, but okay."), true);
            return true;
        case "come":
            B.Stop();
            B.HideUntil = 0;
            B.StayUntil = 0;
            B.GoTo(0, Cursor.Position.X);
            B.Do("wave");
            if (line != "")
                Say(line, true);
            return true;
        default:
            return LifeAct(act, arg.ToLowerInvariant(), say);
        }
        B.Do("nod");
        if (line != "")
            Say(line, true);
        return true;
    }
    static bool Go(string u) {
        try {
            Process.Start(u.StartsWith("shell:") ? new ProcessStartInfo("explorer.exe", u)
                                                 : new ProcessStartInfo(u) { UseShellExecute = true });
            return true;
        } catch (Exception e) {
            Log.Write(e.Message);
            return false;
        }
    }
    // Looks through every app, folder and file. If the match is only so-so, he checks with you first.
    readonly Finder find = new Finder();
    Hit maybe;
    double maybeUntil;
    void Open(string q, string line) {
        Thread t = new Thread(delegate() {
            Hit h = null;
            try {
                h = find.Find(q);
            } catch (Exception e) {
                Log.Write("Find: " + e.Message);
            }
            Ui(delegate {
                if (h == null) {
                    B.Do("shrug");
                    Say("I looked everywhere and couldn't find " + (q == "" ? "that" : "\u201c" + q + "\u201d") + ".", true);
                    return;
                }
                if (h.Score < 72) {
                    maybe = h;
                    maybeUntil = Now + 25;
                    B.Do("point");
                    Say("Did you mean " + h.Name + "? Say yes or no.", true);
                    if (brain.Ready)
                        Once(S.Voice ? 2.6 : .4, delegate {
                            if (mic == null && maybe != null && !hidden)
                                Take(-1, -1, .7);
                        });
                    return;
                }
                Launch(h, line);
            });
        });
        t.IsBackground = true;
        t.Start();
    }
    void Launch(Hit h, string line) {
        maybe = null;
        bool ok;
        if (h.Kind == "show") {
            try {
                Process.Start("explorer.exe", "/select,\"" + h.Target + "\"");
                ok = true;
            } catch {
                ok = false;
            }
            if (ok)
                line = "That one runs code, so I'll show you where it is instead.";
        } else
            ok = Go(h.Target);
        B.Do(ok ? "tada" : "shrug");
        Say(!ok ? "I found " + h.Name + ", but Windows wouldn't open it." : line != "" ? line : "Opening " + h.Name + ".", true);
    }

    // ---------- speech bubble ----------
    void Say(string s, bool matter) {
        if (string.IsNullOrEmpty(s) || hidden || inTank)
            return;
        if (!matter && S.Chatty == 0)
            return;
        bubble = s;
        double read = 1.6 + s.Length * .06;
        bubbleEnd = Now + Math.Max(3, read);
        talkEnd = Now + Math.Min(12, s.Length * .055);
        if (S.Voice) {
            if (voice == null)
                voice = new Voice();
            voice.Say(s);
        }
        DrawBubble();
    }
    void Hush() {
        if (voice != null)
            voice.Hush();
    }
    void DrawBubble() {
        using (Font f = new Font("Segoe UI", 10.5f)) {
            int max = (int)(270 * dpi), pad = (int)(12 * dpi), tail = 5 * scale;
            SizeF z;
            using (Bitmap t = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(t)) {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                z = g.MeasureString(bubble, f, max);
            }
            int w = (int)Math.Ceiling(z.Width) + pad * 2 + (int)(z.Width * .05f) + 8,
                h = (int)Math.Ceiling(z.Height) + pad * 2 - (int)(4 * dpi);
            bubW = w;
            bubH = h + tail;
            Bitmap b = new Bitmap(w, bubH, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b)) {
                g.Clear(Color.Transparent);
                int p = scale;
                using (SolidBrush ink = new SolidBrush(Color.FromArgb(255, 3, 16, 10)),
                       bg = new SolidBrush(Color.FromArgb(255, 222, 252, 238))) {
                    g.FillRectangle(ink, 2 * p, 0, w - 4 * p, h);
                    g.FillRectangle(ink, p, p, w - 2 * p, h - 2 * p);
                    g.FillRectangle(ink, 0, 2 * p, w, h - 4 * p);
                    g.FillRectangle(bg, 2 * p, p, w - 4 * p, h - 2 * p);
                    g.FillRectangle(bg, p, 2 * p, w - 2 * p, h - 4 * p);
                    int c = w / 2;
                    for (int i = 0; i < 5; i++) {
                        g.FillRectangle(ink, c - (5 - i) * p, h - p + i * p, (5 - i) * 2 * p, p);
                        if (i < 4)
                            g.FillRectangle(bg, c - (4 - i) * p, h - p + i * p, (4 - i) * 2 * p, p);
                    }
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.DrawString(bubble, f, ink, new RectangleF(pad, pad - 2 * dpi, w - pad, h));
                }
            }
            if (bubImg != null)
                bubImg.Dispose();
            bubImg = b;
            bubX = -9999;
        }
    }
    bool test;
    double testAt;
    Bitmap bubImg, none = new Bitmap(1, 1, PixelFormat.Format32bppPArgb);
    void PlaceBubble() {
        if (bubble != "" && Now > bubbleEnd)
            bubble = "";
        if (bubble == "") {
            if (bubX != -9998) {
                bub.Show(none, -50, -50);
                bubX = -9998;
            }
            return;
        }
        if (bubImg == null)
            return;
        int x = (int)B.X - bubW / 2, y = (int)B.Y - 60 * scale - bubH;
        if (y < W.T + 2) {
            y = (int)Math.Max(W.T + 2, B.Y - 40 * scale);
            x = B.X > (W.L + W.R) / 2 ? (int)B.X - bubW - 24 * scale : (int)B.X + 24 * scale;
        }
        x = Math.Max((int)W.L + 4, Math.Min((int)W.R - bubW - 4, x));
        if (x != bubX || y != bubY) {
            bubX = x;
            bubY = y;
            bub.Show(bubImg, x, y);
        }
    }

    // ---------- right-click menu ----------
    ToolStripMenuItem mFun, mPk, mH, mE, mQk, mV, mW, mB, mQ0, mQ1, mQ2, mS, mF;
    void Menu() {
        menu = new ContextMenuStrip();
        menu.Items.Add("Talk to me", null, delegate { Talk(); });
        menu.Items.Add("Look at my screen", null, delegate {
            if (!brain.Ready) {
                Heard("check this", null);
                return;
            }
            Think("Look at my screen. Tell me what I'm working on and whether anything is wrong.", null, true);
        });
        menu.Items.Add(new ToolStripSeparator());
        LifeMenu();
        mW = new ToolStripMenuItem("Watch my work and speak up", null, delegate {
            if (!S.Watch &&
                MessageBox.Show("About every 8 minutes, " + S.Name +
                                    (" will take a picture of the window you're using and send it to Google's free AI to spot " +
                                     "mistakes. On the free plan, Google can use what is sent to improve its products.\n\n") +
                                    S.Name +
                                    (" skips windows whose names look private (banking, email, chats, sign-in pages, private " +
                                     "browsing), but can't always tell.\n\nTurn it on?"),
                                S.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            S.Watch = !S.Watch;
            watchAt = Now + 20;
            S.Save();
        });
        mV = new ToolStripMenuItem("Use his voice", null, delegate {
            S.Voice = !S.Voice;
            Hush();
            S.Save();
        });
        mH = new ToolStripMenuItem("Listen for \"Hey " + S.Name + "\"", null, delegate {
            S.Hear = !S.Hear;
            S.Save();
            Hearing(S.Hear);
            if (S.Hear)
                Once(4, delegate {
                    if (ears == null)
                        return;
                    Say(ears.Ready ? "Say \"Hey " + S.Name + "\" any time."
                        : ears.Problem == "language"
                            ? "Windows needs its English speech pack for that. Look in Settings, Time and language, Speech."
                        : ears.Problem == "microphone" ? "I can't find a microphone."
                                                       : "I can't listen on this laptop. You can still click me and talk.",
                        true);
                });
            else
                Say("Okay, I'll stop listening for my name.", true);
        });
        mE = new ToolStripMenuItem("Explore and play around", null, delegate {
            S.Energy = S.Energy == 0 ? 1 : 0;
            B.Energy = S.Energy;
            S.Save();
        });
        mB = new ToolStripMenuItem("Bigger", null, delegate {
            S.Size = S.Size == 1 ? 0 : 1;
            Resize();
            S.Save();
        });
        menu.Items.Add(mH);
        menu.Items.Add(mE);
        mFun = new ToolStripMenuItem("Enjoy music and videos", null, delegate {
            S.Fun = !S.Fun;
            S.Save();
            if (S.Fun)
                sound.Start();
        });
        mPk = new ToolStripMenuItem("Let him see videos, for better comments", null, delegate {
            if (!S.Peek &&
                MessageBox.Show("Every few minutes while a video plays, " + S.Name +
                                    (" will send one picture of that video's window to Google's free AI, so he can comment on " +
                                     "what's happening. Google may use it to improve its products.\n\nTurn it on?"),
                                S.Name, MessageBoxButtons.YesNo) != DialogResult.Yes)
                return;
            S.Peek = !S.Peek;
            S.Save();
        });
        menu.Items.Add(mFun);
        menu.Items.Add(mPk);
        mQk = new ToolStripMenuItem("Quick answers", null, delegate {
            S.Quick = !S.Quick;
            S.Save();
            Say(S.Quick ? "Quick mode. I'll answer fast." : "Deep thinking mode. Smarter, but give me a few seconds.", true);
        });
        menu.Items.Add(mQk);
        menu.Items.Add(mW);
        menu.Items.Add(mV);
        menu.Items.Add(mB);
        ToolStripMenuItem q = new ToolStripMenuItem("Random comments");
        mQ0 = new ToolStripMenuItem("None", null, delegate {
            S.Chatty = 0;
            S.Save();
        });
        mQ1 = new ToolStripMenuItem("Now and then", null, delegate {
            S.Chatty = 1;
            S.Save();
        });
        mQ2 = new ToolStripMenuItem("Chatty", null, delegate {
            S.Chatty = 2;
            S.Save();
        });
        q.DropDownItems.AddRange(new ToolStripItem[] { mQ0, mQ1, mQ2 });
        menu.Items.Add(q);
        ToolStripMenuItem t = new ToolStripMenuItem("Do a trick");
        foreach (string k in new string[] { "explore", "dance", "lift", "sing", "cartwheel", "spin", "jacks", "tantrum", "type",
                                            "bow", "love" }) {
            string kk = k;
            t.DropDownItems.Add(k == "jacks"  ? "Jumping jacks"
                                : k == "lift" ? "Lift weights"
                                              : char.ToUpper(k[0]) + k.Substring(1),
                                null, delegate {
                                    B.Stop();
                                    B.Wake();
                                    if (kk == "explore")
                                        Command(kk);
                                    else
                                        B.Do(kk);
                                });
        }
        menu.Items.Add(t);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Plug in my brain...", null, delegate { KeyBox(); });
        menu.Items.Add("Name and personality...", null, delegate { WhoBox(); });
        mF = new ToolStripMenuItem("Forget what you know about me", null, delegate {
            S.Facts.Clear();
            S.Save();
            brain.Forget();
            Say("Who are you? Kidding. But yes, it's all gone.", true);
        });
        menu.Items.Add(mF);
        mS = new ToolStripMenuItem("Start with Windows", null, delegate { Startup(!File.Exists(Lnk)); });
        menu.Items.Add(mS);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Go in the corner", null, delegate { Act("hide", "", ""); });
        menu.Items.Add("Turn off" + (S.Keys == "" || S.Keys == "none" ? "" : " (" + S.Keys + ")"), null, delegate { Quit(); });
    }
    void Marks() {
        LifeMarks();
        mH.Checked = S.Hear;
        mH.Text = "Listen for \"Hey " + S.Name + "\"";
        mE.Checked = S.Energy > 0;
        mQk.Checked = S.Quick;
        mFun.Checked = S.Fun;
        mPk.Checked = S.Peek;
        mPk.Enabled = S.Fun && brain.Ready;
        mW.Checked = S.Watch;
        mW.Enabled = brain.Ready;
        mV.Checked = S.Voice;
        mB.Checked = S.Size == 1;
        mQ0.Checked = S.Chatty == 0;
        mQ1.Checked = S.Chatty == 1;
        mQ2.Checked = S.Chatty == 2;
        mS.Checked = File.Exists(Lnk);
        mF.Enabled = S.Facts.Count > 0;
    }
    static string Lnk {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Curry.lnk"); }
    }
    // Fully gone: the program ends, so no microphone, no memory, nothing running.
    static string On {
        get { return Path.Combine(Settings.Dir, "curry-on.txt"); }
    } // lets the wallpaper know he is awake
    bool leaving;
    void Quit() {
        if (inTank)
            BackOut("");
        if (doing != "")
            EndPlay("");
        queue.Clear();
        if (leaving)
            return;
        leaving = true;
        StopMic();
        if (chat != null)
            chat.Hide();
        B.Stop();
        B.Mode = "";
        B.Do("wave");
        Say(B.Pick("Bye. Double-click me when you need me.", "Off I go. You know where to find me."), true);
        Once(1.8, delegate {
            body.Hide();
            bub.Hide();
            ExitThread();
        });
    }
    void Startup(bool on) {
        if (on)
            Link(Lnk, "");
        else
            try {
                File.Delete(Lnk);
            } catch {}
    }
    // One icon on the desktop, one in the Start menu, and a key combination that no other program is using.
    void Icons() {
        string k = "";
        foreach (char c in "KJYUBQ")
            if (N.RegisterHotKey(IntPtr.Zero, 77, 3, c)) {
                N.UnregisterHotKey(IntPtr.Zero, 77);
                k = c.ToString();
                break;
            }
        S.Icon = true;
        S.Keys = k == "" ? "none" : "Ctrl+Alt+" + k;
        S.Save();
        string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Curry.lnk"),
               m = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Curry.lnk");
        try {
            File.Delete(d);
        } catch {}
        Link(d, "");
        Link(m, k == "" ? "" : "CTRL+ALT+" + k);
        N.SHChangeNotify(0x8000000, 0, IntPtr.Zero, IntPtr.Zero);
        Log.Write("Icons: desktop " + File.Exists(d) + " (" + d + "), start menu " + File.Exists(m) + ", keys " + S.Keys);
        Once(8, delegate {
            Say("To turn me off or on: " + (k == "" ? "" : "press " + S.Keys + ", or ") + "press the Windows key and type Curry.",
                true);
        });
    }
  void Link(string where, string keys) {
      try {
          Type t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t), l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { where });
          l.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, l, new object[] { Application.ExecutablePath });
          l.GetType().InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, l, new object[] { Settings.Dir });
          string ico = Path.Combine(Settings.Dir, "curry.ico");
          if (File.Exists(ico))
              l.GetType().InvokeMember("IconLocation", BindingFlags.SetProperty, null, l, new object[] { ico });
          if (keys != "")
              l.GetType().InvokeMember("Hotkey", BindingFlags.SetProperty, null, l, new object[] { keys });
          l.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
      } catch (Exception e) {
          Log.Write(e.ToString());
      }
  }

  Form Dialog(string title, int w, int h) {
      Form f = new Form();
      f.Text = title;
      f.Font = new Font("Segoe UI", 10f);
      f.ClientSize = new Size((int)(w * dpi), (int)(h * dpi));
      f.FormBorderStyle = FormBorderStyle.FixedDialog;
      f.MaximizeBox = f.MinimizeBox = false;
      f.StartPosition = FormStartPosition.CenterScreen;
      f.TopMost = true;
      return f;
  }
  Label Lab(Form f, string t, int x, int y, int w, int h) {
      Label l = new Label();
      l.Text = t;
      l.SetBounds((int)(x * dpi), (int)(y * dpi), (int)(w * dpi), (int)(h * dpi));
      f.Controls.Add(l);
      return l;
  }
  void KeyBox() {
      using (Form f = Dialog("Plug in my brain", 440, 262)) {
          Lab(f, "1. Open Google AI Studio, sign in and create a free API key.\n2. Copy it, paste it here and press Save.", 16,
              14, 410, 44);
          LinkLabel l = new LinkLabel();
          l.Text = "Open Google AI Studio";
          l.SetBounds((int)(16 * dpi), (int)(60 * dpi), (int)(300 * dpi), (int)(24 * dpi));
          l.LinkClicked += delegate {
              Go("https://aistudio.google.com/apikey");
          };
          f.Controls.Add(l);
          TextBox t = new TextBox();
          t.UseSystemPasswordChar = true;
          t.SetBounds((int)(16 * dpi), (int)(92 * dpi), (int)(408 * dpi), (int)(28 * dpi));
          f.Controls.Add(t);
          Lab(f,
              "The key stays on this laptop, locked to your Windows account. Don't add a card at Google and it can't cost you " +
                  "anything. On the free plan, Google can use what you send to improve its products.",
              16, 126, 410, 86);
          Button b = new Button();
          b.Text = "Save";
          b.DialogResult = DialogResult.OK;
          b.SetBounds((int)(334 * dpi), (int)(220 * dpi), (int)(90 * dpi), (int)(30 * dpi));
          f.Controls.Add(b);
          f.AcceptButton = b;
          f.ActiveControl = t;
          if (f.ShowDialog() != DialogResult.OK)
              return;
          string k = t.Text.Trim();
          if (k == "")
              return;
          S.SetKey(k);
          S.Model = "";
          B.Stop();
          B.Mode = "think";
          brain.Ask("I just plugged in your brain. Say something short about finally being able to think.", null, null, see.Doing,
                    false, false, null, delegate(Reply r) {
                        Ui(delegate {
                            if (r.Error == "key")
                                S.SetKey("");
                            if (r.Error == "") {
                                S.Save();
                                B.Mode = "";
                                B.Do("cheer");
                                Say(r.Say, true);
                            } else
                                Answer(r, "", true, false);
                        });
                    });
      }
  }
  void WhoBox() {
      using (Form f = Dialog("Name and personality", 420, 190)) {
          Lab(f, "Name", 16, 16, 100, 24);
          TextBox n = new TextBox();
          n.Text = S.Name;
          n.MaxLength = 20;
          n.SetBounds((int)(120 * dpi), (int)(14 * dpi), (int)(284 * dpi), (int)(28 * dpi));
          f.Controls.Add(n);
          Lab(f, "Personality", 16, 56, 100, 24);
          ComboBox c = new ComboBox();
          c.Items.AddRange(new object[] { "sarcastic roommate", "hype man", "calm mentor", "chaotic little gremlin",
                                          "strict but kind coach" });
          c.Text = S.Persona;
          c.SetBounds((int)(120 * dpi), (int)(54 * dpi), (int)(284 * dpi), (int)(28 * dpi));
          f.Controls.Add(c);
          Lab(f, "Pick one or write your own.", 120, 86, 284, 24);
          Button b = new Button();
          b.Text = "Save";
          b.DialogResult = DialogResult.OK;
          b.SetBounds((int)(314 * dpi), (int)(144 * dpi), (int)(90 * dpi), (int)(30 * dpi));
          f.Controls.Add(b);
          f.AcceptButton = b;
          if (f.ShowDialog() != DialogResult.OK)
              return;
          if (n.Text.Trim() != "")
              S.Name = n.Text.Trim();
          if (c.Text.Trim() != "")
              S.Persona = c.Text.Trim().Length > 120 ? c.Text.Trim().Substring(0, 120) : c.Text.Trim();
          S.Save();
          brain.Forget();
          chat = null;
          if (S.Hear)
              Hearing(true);
          B.Do("bow");
          Say(S.Name + ". Yeah, I can work with that.", true);
      }
  }

  // Starting him a second time turns him off, so one icon does both.
  static EventWaitHandle Toggle;
  [STAThread]
  static void Main() {
      Toggle = new EventWaitHandle(false, EventResetMode.AutoReset, "CurryDeskToggle");
      bool first;
      using (Mutex m = new Mutex(true, "CurryDeskBuddy", out first)) {
          if (!first) {
              Toggle.Set();
              return;
          }
          N.SetProcessDPIAware();
          try {
              N.DisableProcessWindowsGhosting();
          } catch {}
          Application.EnableVisualStyles();
          Application.SetCompatibleTextRenderingDefault(false);
          Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) {
              Log.Write(e.Exception.ToString());
          };
          AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) {
              Log.Write("CRASH " + e.ExceptionObject);
          };
          Application.Run(new App());
      }
      Thread.Sleep(300);
      Environment.Exit(0);
  }
}
}
