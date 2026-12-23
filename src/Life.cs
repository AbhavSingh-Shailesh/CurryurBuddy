// His life: mornings, outfits, levels, focus sessions, games, the fish tank, and keeping an eye on the laptop.
// Every part runs on its own. If one keeps failing it is switched off, and the rest of him carries on.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Curry {
static class Sys {
    [StructLayout(LayoutKind.Sequential)]
    public class MEM {
        public uint Len = 64, Load;
        public ulong Total, Free, a, b, c, d, e;
    }
    [DllImport("kernel32.dll")]
    public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("kernel32.dll")]
    public static extern bool GlobalMemoryStatusEx([In, Out] MEM m);
}
// What he keeps between days, in curry-life.json next to him.
class Story {
    public int Xp, Right, Asked, Focused, Swims;
    public string Hat = "auto", Day = "", Last = "", TickDay = "";
    public bool Shades = false, Pet = true, Board = true, Jet = true, Weather = true, Slow = true, Wifi = true, Morning = true,
                Swim = true, Doors = true, Games = true, Scroll = true, Guard = true, Known = false, Fed = false;
    public List<string> Seen = new List<string>(), Ticked = new List<string>();
    public Dictionary<string, int> Missed = new Dictionary<string, int>();
    static string F {
        get { return Path.Combine(Settings.Dir, "curry-life.json"); }
    }
    public static Story Load() {
        foreach (string f in new string[] { F, F + ".bak" })
            try {
                if (File.Exists(f)) {
                    Story s = new JavaScriptSerializer().Deserialize<Story>(File.ReadAllText(f));
                    if (s != null) {
                        if (s.Seen == null)
                            s.Seen = new List<string>();
                        if (s.Ticked == null)
                            s.Ticked = new List<string>();
                        if (s.Missed == null)
                            s.Missed = new Dictionary<string, int>();
                        return s;
                    }
                }
            } catch (Exception e) {
                Log.Write("Life file: " + e.Message);
            }
        return new Story();
    }
    public void Save() {
        try {
            string t = F + ".tmp";
            File.WriteAllText(t, new JavaScriptSerializer().Serialize(this));
            if (File.Exists(F))
                File.Replace(t, F, F + ".bak");
            else
                File.Move(t, F);
        } catch (Exception e) {
            Log.Write("Life file: " + e.Message);
        }
    }
    public static readonly int[] Steps = { 0, 40, 120, 240, 400, 600, 840, 1120 };
    public int Level {
        get {
            int l = 1;
            for (int i = 1; i < Steps.Length; i++)
                if (Xp >= Steps[i])
                    l = i + 1;
            return l;
        }
    }
}
// The latest news from the wallpaper.
class Home {
    public double At = -999;
    public bool Weather, Day, Net, Swim, Watched;
    public int Code, Temp, Feels, Wind, FocusLeft = -1, FocusMs;
    public string City = "";
    public List<string> Todo = new List<string>(), Done = new List<string>();
    public List<string[]> Unknown = new List<string[]>();
    public double[] Tank;
    public Play Play;
}

partial class App {
    readonly Story L = Story.Load();
    Home home = new Home();
    readonly Dictionary<string, int> bad = new Dictionary<string, int>();
    string doing = "", forceHat = "";
    readonly List<string> queue = new List<string>();
    double lifeAt, saveAt = 300, queueAt;
    bool begun;
    readonly Random dice = new Random();
    static string HomeUrl {
        get {
            string t = Environment.GetEnvironmentVariable("CURRY_TEST_HOME");
            return string.IsNullOrEmpty(t) ? "http://127.0.0.1:8777" : t;
        }
    }

    void Safe(string n, Action a) {
        int c;
        if (bad.TryGetValue(n, out c) && c >= 3)
            return;
        try {
            a();
        } catch (Exception e) {
            bad[n] = c + 1;
            Log.Write("[" + n + "] " + e);
            if (c + 1 >= 3) {
                Log.Write(n + " is switched off until he restarts");
                if (doing != "")
                    EndPlay("");
            }
        }
    }
    bool Free {
        get {
            return doing == "" && !Focusing && !hidden && !inTank && !leaving && !B.Held && !B.Air && !B.Climbing &&
                   B.Mode == "" && bubble == "" && queue.Count == 0 && !B.Asleep && mic == null &&
                   (chat == null || !chat.Visible);
        }
    }
    void Tell(params string[] s) {
        foreach (string x in s)
            if (x != "")
                queue.Add(x);
    }

    void Life(double n, double dt) {
        if (!begun) {
            begun = true;
            Safe("start", Begin);
        }
        if (doing == "ball")
            Safe("ball", delegate { BallMove((float)Math.Min(dt, .05)); });
        if (doing == "swim" && !inTank)
            Safe("swim", Leap);
        Safe("drag", DragWatch);
        if (n < lifeAt)
            return;
        lifeAt = n + .25;
        if (leaving)
            return;
        if (hidden && doing != "" && !inTank)
            EndPlay("");
        Safe("news", News);
        Safe("focus", Focus);
        Safe("swim", Tank);
        Safe("ball", BallMind);
        Safe("morning", Morning);
        Safe("entrance", Doors);
        Safe("laptop", Laptop);
        Safe("outfit", Dress);
        if (queue.Count > 0 && bubble == "" && n > queueAt && !hidden && !inTank && B.Mode == "" && mic == null && !B.Held) {
            string q = queue[0];
            queue.RemoveAt(0);
            Say(q, true);
            queueAt = n + .5;
        }
        if (n > saveAt) {
            saveAt = n + 300;
            if (W.Away < 300)
                L.Last = DateTime.Now.ToString("yyyy-MM-dd");
            L.Save();
        }
    }
    void Begin() {
        WheelStart();
        Safe("keys", Keys2);
        Thread t = new Thread(HomeLoop);
        t.IsBackground = true;
        t.Start();
        Thread m = new Thread(Watch);
        m.IsBackground = true;
        m.Priority = ThreadPriority.BelowNormal;
        m.Start();
        DateTime last;
        if (DateTime.TryParse(L.Last, out last)) {
            int days = (DateTime.Today - last.Date).Days;
            if (days >= 2)
                Once(8, delegate {
                    if (doing != "" || hidden)
                        return;
                    B.Stop();
                    B.Do("faint");
                    B.Do("getup");
                    Tell(days + " days. " + days + " whole days without you.",
                         B.Pick("I named the dust. We're friends now.", "I wrote you letters. You have no mailbox.",
                                "The fish and I have been through a lot."),
                         "Anyway. Hi. I missed you.");
                });
        }
        L.Last = DateTime.Now.ToString("yyyy-MM-dd");
        L.Save();
    }

    // ---------- the line to the wallpaper ----------
    volatile Home fresher;
    readonly Queue<string[]> post = new Queue<string[]>();
    readonly AutoResetEvent ring = new AutoResetEvent(false);
    volatile bool quick;
    void Post(string what, string json) {
        lock (post) post.Enqueue(new string[] { what, json });
        ring.Set();
    }
    static string Web(string path, string body) {
        HttpWebRequest q = (HttpWebRequest)WebRequest.Create(HomeUrl + path);
        q.Proxy = null;
        q.Timeout = q.ReadWriteTimeout = 3000;
        q.KeepAlive = false;
        if (body != null) {
            q.Method = "POST";
            q.ContentType = "application/json";
            q.Headers["X-Aquarium"] = "1";
            byte[] b = Encoding.UTF8.GetBytes(body);
            q.ContentLength = b.Length;
            using (Stream s = q.GetRequestStream()) s.Write(b, 0, b.Length);
        }
        using (WebResponse w = q.GetResponse()) using (
            StreamReader r = new StreamReader(w.GetResponseStream(), Encoding.UTF8)) return r.ReadToEnd();
    }
    void HomeLoop() {
        DateTime next = DateTime.MinValue;
        bool told = false;
        while (true) {
            string[] p = null;
            lock (post) if (post.Count > 0) p = post.Dequeue();
            if (p != null) {
                try {
                    Web("/api/" + p[0], p[1]);
                } catch {}
                next = DateTime.MinValue;
                continue;
            }
            if (fetch || DateTime.Now >= next) {
                fetch = false;
                try {
                    fresher = Read(Web("/api/curry", null));
                    if (!told) {
                        told = true;
                        Log.Write("Connected to the wallpaper");
                    }
                } catch {}
                next = DateTime.Now.AddSeconds(quick || playing ? 1 : 8);
            }
            ring.WaitOne(quick || playing ? 250 : 1000);
        }
    }
    static object V(IDictionary d, string k) { return d != null && d.Contains(k) ? d[k] : null; }
    static int I(object o) {
        try {
            return o == null ? 0 : (int)Math.Round(Convert.ToDouble(o, System.Globalization.CultureInfo.InvariantCulture));
        } catch {
            return 0;
        }
    }
    static double F(object o) {
        try {
            return o == null ? 0 : Convert.ToDouble(o, System.Globalization.CultureInfo.InvariantCulture);
        } catch {
            return 0;
        }
    }
    static Home Read(string json) {
        IDictionary d = new JavaScriptSerializer().DeserializeObject(json) as IDictionary;
        Home h = new Home();
        if (d == null)
            return h;
        IDictionary w = V(d, "weather") as IDictionary;
        if (w != null) {
            h.Weather = true;
            h.Code = I(V(w, "code"));
            h.Temp = I(V(w, "temp"));
            h.Feels = I(V(w, "feels"));
            h.Wind = I(V(w, "wind"));
            h.City = V(w, "city") as string ?? "";
            h.Day = V(w, "day") is bool && (bool)V(w, "day");
        }
        object[] t = V(d, "todo") as object[];
        if (t != null)
            foreach (object o in t) {
                IDictionary x = o as IDictionary;
                string s = V(x, "t") as string;
                if (!string.IsNullOrEmpty(s))
                    (V(x, "d") is bool && (bool)V(x, "d") ? h.Done : h.Todo).Add(s);
            }
        IDictionary f = V(d, "focus") as IDictionary;
        if (f != null) {
            h.FocusLeft = I(V(f, "left"));
            h.FocusMs = I(V(f, "ms"));
        }
        object[] u = V(d, "unknown") as object[];
        if (u != null)
            foreach (object o in u) {
                IDictionary x = o as IDictionary;
                string id = V(x, "id") as string;
                if (id != null)
                    h.Unknown.Add(new string[] { id, V(x, "hint") as string ?? "" });
            }
        h.Net = V(d, "net") is bool && (bool)V(d, "net") && F(V(d, "scan")) > 0;
        h.Watched = V(d, "watched") is bool && (bool)V(d, "watched");
        IDictionary k = V(d, "tank") as IDictionary;
        if (k != null && F(V(k, "w")) > .1)
            h.Tank = new double[] { F(V(k, "x")), F(V(k, "y")), F(V(k, "w")), F(V(k, "h")) };
        IDictionary sw = V(d, "swim") as IDictionary;
        listeners = d.Contains("ears") ? I(V(d, "ears")) : -1;
        h.Play = ReadPlay(V(d, "play") as IDictionary);
        h.Swim = V(sw, "on") is bool && (bool)V(sw, "on");
        return h;
    }
    bool Connected {
        get { return Now - home.At < 30; }
    }
    double wifiNext;
    HashSet<string> wasTodo;
    void News() {
        Home h = fresher;
        if (h == null)
            return;
        fresher = null;
        h.At = Now;
        home = h;
        Safe("games", delegate { Games(h); });
        // a reminder got ticked off
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        if (L.TickDay != today) {
            L.TickDay = today;
            L.Ticked.Clear();
        }
        if (wasTodo != null)
            foreach (string s in h.Done)
                if (wasTodo.Contains(s) && !L.Ticked.Contains(s)) {
                    L.Ticked.Add(s);
                    Gain(10);
                    if (Free) {
                        B.Do(B.Pick("cheer", "clap", "tada"));
                        Say(B.Pick("\u201c" + Cut(s) + "\u201d, done! Plus 10 XP.", "Look at you, finishing things. Plus 10 XP.",
                                   "One less thing to worry about. Plus 10 XP."),
                            false);
                    }
                }
        wasTodo = new HashSet<string>(h.Todo);
        // something new on the Wi-Fi
        if (!h.Net)
            return;
        List<string[]> nu = h.Unknown.FindAll(delegate(string[] x) { return !L.Seen.Contains(x[0]); });
        if (nu.Count == 0) {
            L.Known = true;
            return;
        }
        if (L.Known && L.Wifi && (Now < wifiNext || !Free)) {
            if (Now < wifiNext)
                Seen(nu);
            return;
        }
        Seen(nu);
        if (!L.Known) {
            L.Known = true;
            L.Save();
            return;
        }
        L.Save();
        if (!L.Wifi)
            return;
        wifiNext = Now + 1200;
        Log.Write("New on the Wi-Fi: " + nu.Count);
        B.Wake();
        B.Stop();
        B.Emit("bang", 1, 0xffd0bf);
        B.Do("startle");
        B.GoTo(0, (W.L + W.R) / 2);
        B.Do("inspect");
        B.Do("point");
        Tell(nu.Count == 1 ? "Uh, who's that? Something I don't know just joined your Wi-Fi."
                           : "Uh, who are they? " + nu.Count + " things I don't know just joined your Wi-Fi.",
             nu.Count == 1 && nu[0][1] != "" ? Guess(nu[0][1]) : "",
             "If it's yours, click the shark on your wallpaper and give it a name.");
    }
    void Seen(List<string[]> l) {
        foreach (string[] x in l)
            L.Seen.Add(x[0]);
        while (L.Seen.Count > 400)
            L.Seen.RemoveAt(0);
    }
    static string Guess(string h) {
        return h.Contains("probably a phone") ? "It hides its real ID, so it's probably a phone, tablet or newer laptop."
                                              : "It shows its real ID, so maybe a TV, printer, console or smart gadget.";
    }
    static string Cut(string s) { return s.Length > 42 ? s.Substring(0, 40).TrimEnd() + "..." : s; }

    // ---------- growing up ----------
    static readonly string[] Gifts = { "",           "a party hat",  "sunglasses", "a skateboard",
                                       "a pet duck", "a cowboy hat", "a jetpack",  "a crown" };
    void Gain(int n) {
        int was = L.Level;
        L.Xp += n;
        B.Emit("plus", 1, 0xffdc6b);
        int now = L.Level;
        if (now > was) {
            Log.Write("Level " + now);
            string g = Gifts[now - 1];
            if (now == 2)
                L.Hat = "party";
            if (now == 3)
                L.Shades = true;
            if (now == 6)
                L.Hat = "cowboy";
            if (now == 8)
                L.Hat = "crown";
            Once(1.2, delegate {
                if (hidden || inTank)
                    return;
                if (doing == "" && !Focusing) {
                    B.Stop();
                    B.Do("cheer");
                    B.Do("spin");
                    B.Do("tada");
                }
                Tell("Level " + now + "! I unlocked " + g + ".", now == 5   ? "His name is Port. Port 443."
                                                                 : now == 7 ? "This seems like a bad idea. I love it."
                                                                            : "");
            });
        }
        L.Save();
    }
    string Status {
        get {
            int l = L.Level;
            return "Level " + l + ", " + (l < Story.Steps.Length ? L.Xp + " of " + Story.Steps[l] + " XP" : L.Xp + " XP");
        }
    }

    // ---------- what he wears ----------
    static bool Rainy(int c) { return c >= 51 && c <= 67 || c >= 80 && c <= 82 || c >= 95; }
    static bool Snowy(int c) { return c >= 71 && c <= 77 || c == 85 || c == 86; }
    void Dress() {
        DateTime d = DateTime.Now;
        Home h = home;
        bool w = L.Weather && h.Weather && Now - h.At < 3600;
        string hat = L.Hat;
        int l = L.Level;
        if (hat == "auto") {
            hat = "";
            if (L.Weather)
                hat = d.Month == 12 && d.Day <= 26                                 ? "santa"
                      : d.Month == 12 && d.Day == 31 || d.Month == 1 && d.Day == 1 ? "party"
                      : d.Hour < 5                                                 ? "night"
                      : w && (Snowy(h.Code) || h.Temp <= -8)                       ? "beanie"
                                                                                   : "";
        }
        if (hat == "none")
            hat = "";
        if (forceHat != "")
            hat = forceHat;
        Look k = B.Look;
        k.Hat = B.Show == "music" && (hat == "party" || hat == "crown") ? "" : hat;
        k.Scarf = w && (Snowy(h.Code) || h.Temp <= -5);
        B.Rain = w && Rainy(h.Code) && h.Temp > -2;
        k.Shades = L.Shades && l >= 3 && forceHat == "" || w && L.Weather && h.Day && h.Code <= 1 && h.Temp >= 24;
        B.HasPet = l >= 5 && L.Pet;
        B.HasBoard = l >= 4 && L.Board;
        k.Jet = l >= 7 && L.Jet && B.Show != "focus";
    }

    // ---------- mornings ----------
    double morningAt = 14;
    bool late;
    void Morning() {
        DateTime d = DateTime.Now;
        string today = d.ToString("yyyy-MM-dd");
        if (d.Hour >= 1 && d.Hour < 5 && !late && L.Weather && W.Away < 60 && Now > 120 && Free && show == "" && B.Chance(.01f)) {
            late = true;
            B.Do("yawn");
            Say("It's " + d.ToString("h:mm tt") + ". Even my pixels are tired. Bed soon?", false);
        }
        if (!L.Morning || L.Day == today || d.Hour < 5 || Now < morningAt || W.Away > 20 || !Free || show != "")
            return;
        if (!Connected && Now < 40)
            return;
        L.Day = today;
        L.Save();
        Rundown(true);
        Safe("rematch", Rematch);
    }
    void Rundown(bool first) {
        DateTime d = DateTime.Now;
        Home h = home;
        bool on = Connected;
        B.Stop();
        B.Wake();
        if (B.On == 0)
            B.Walk(Math.Max(W.L + 90 * scale, Math.Min(W.R - 90 * scale, (W.L + W.R) / 2)));
        B.Do("coffee");
        B.Do("coffee");
        string hi = d.Hour < 12   ? "Good morning"
                    : d.Hour < 18 ? "Good afternoon"
                                  : "Good evening",
               day = d.Month == 12 && d.Day == 24   ? " It's Christmas Eve!"
                     : d.Month == 12 && d.Day == 25 ? " Merry Christmas!"
                     : d.Month == 12 && d.Day == 23 ? " Two days until Christmas."
                     : d.Month == 1 && d.Day == 1   ? " Happy New Year!"
                                                    : "";
        Tell((first ? hi + "! " : "") + "It's " + d.ToString("dddd, MMMM d") + "." + day);
        if (on && h.Weather)
            Tell("Outside in " + h.City + ": " + h.Temp + "\u00b0 and " + Sky(h.Code) +
                 (Math.Abs(h.Feels - h.Temp) >= 3 ? ", but it feels like " + h.Feels + "\u00b0" : "") + "." +
                 (Rainy(h.Code)    ? " Take an umbrella."
                  : h.Feels <= -15 ? " Serious coat weather."
                  : h.Feels <= 0   ? " Wear a coat."
                                   : ""));
        if (on)
            Tell(h.Todo.Count == 0   ? (h.Done.Count > 0 ? "Your reminder list is all done. Suspicious, but nice." : "")
                 : h.Todo.Count == 1 ? "One reminder left: " + Cut(h.Todo[0]) + "."
                 : h.Todo.Count == 2
                     ? "Two reminders left: " + Cut(h.Todo[0]) + ", and " + Cut(h.Todo[1]) + "."
                     : h.Todo.Count + " reminders left. First up: " + Cut(h.Todo[0]) + ", then " + Cut(h.Todo[1]) + ".");
        if (first)
            Tell(L.Xp == 0
                     ? "I earn XP now, when you finish focus timers and reminders or beat my quiz. There are things to unlock."
                     : "I'm " + Status + ". Let's go get some.");
    }
    static string Sky(int c) {
        return c == 0    ? "clear"
               : c <= 2  ? "partly cloudy"
               : c == 3  ? "cloudy"
               : c <= 48 ? "foggy"
               : c <= 57 ? "drizzling"
               : c <= 67 ? "raining"
               : c <= 77 ? "snowing"
               : c <= 82 ? "showery"
               : c <= 86 ? "snowing"
                         : "stormy";
    }

    // ---------- making an entrance ----------
    readonly HashSet<IntPtr> rooms = new HashSet<IntPtr>();
    IntPtr roomH;
    string roomT = "";
    bool roomBig;
    double doorAt, popEnd;
    string lastDoor = "";
    bool roomsKnown;
    static bool NewTab(string t) {
        return Regex.IsMatch(t, "^(new tab|new private tab|start page|speed dial|new incognito tab)\\b", RegexOptions.IgnoreCase);
    }
    bool Big(Win w) {
        double a = (W.R - W.L) * (double)(W.B - W.T);
        Rectangle i = Rectangle.Intersect(w.R, Rectangle.FromLTRB((int)W.L, (int)W.T, (int)W.R, (int)W.B));
        return i.Width * (double)i.Height > a * .8;
    }
    // A new window or a new tab just opened. If it fills the screen, it covers him, so he has to come back in somehow.
    void Doors() {
        if (popEnd > 0 && (Now > popEnd || B.Held || doing != "")) {
            popEnd = 0;
            if (doing != "seek")
                clipY = int.MaxValue;
        }
        if (!roomsKnown) {
            roomsKnown = true;
            foreach (Win w in wins)
                rooms.Add(w.H);
            if (front != null) {
                roomH = front.H;
                roomT = front.Title;
                roomBig = Big(front);
            }
            return;
        }
        if (front == null)
            return;
        Win f = front;
        bool fresh = rooms.Add(f.H), tab = f.H == roomH && f.Title != roomT && NewTab(f.Title);
        bool big = Big(f);
        if (f.H == roomH && big && !roomBig)
            fresh = true;
        roomBig = big;
        roomH = f.H;
        roomT = f.Title;
        if (rooms.Count > 500) {
            rooms.Clear();
            foreach (Win w in wins)
                rooms.Add(w.H);
        }
        if (!fresh && !tab)
            return;
        if (!L.Doors || S.Energy == 0 || Now < doorAt || Now < 12 || doing != "" || Focusing || show != "" || hidden || inTank ||
            leaving || B.Held || B.Air || B.Mode != "" || queue.Count > 0 || mic != null || B.Clock < B.StayUntil ||
            B.Clock < B.HideUntil || chat != null && chat.Visible || maybe != null && Now < maybeUntil || !big)
            return;
        Enter(f, tab, "");
    }
    void Enter(Win f, bool tab, string how) {
        doorAt = Now + (tab ? 18 : 7);
        float w = W.R - W.L, side = B.Chance(.5f) ? -1 : 1, off = side < 0 ? W.L - 34 * scale : W.R + 34 * scale,
              spot = side < 0 ? W.L + w * B.R(.14f, .42f) : W.R - w * B.R(.14f, .42f);
        bubble = "";
        Hush();
        if (how == "") {
            List<string> l =
                new List<string>(new string[] { "walk", "run", "peek", "cartwheel", "umbrella", "drop", "pop", "sneak" });
            if (tab) {
                l.Add("tab");
                l.Add("tab");
                l.Add("tab");
            }
            if (L.Level >= 4 && L.Board)
                l.Add("run");
            if (B.Look.Jet) {
                l.Add("jet");
                l.Add("jet");
            }
            l.Remove(lastDoor);
            how = l[dice.Next(l.Count)];
        }
        lastDoor = how;
        Log.Write("Entrance: " + how);
        string line = B.Chance(S.Chatty == 2 ? 1 : .75f) ? Greeting(f, tab, how) : "";
        Action say = delegate {
            if (line != "")
                Say(line, false);
        };
        switch (how) {
        case "tab":
            B.Appear(Math.Max(W.L + 40 * scale, f.R.Left + Math.Min(300 * dpi, f.R.Width * .3f)),
                     Math.Max(W.T + 62 * scale, f.R.Top + 96 * scale), false);
            B.Emit("star", 3, 0xffe08a);
            Once(1.5, say);
            break;
        case "umbrella":
            B.Appear(W.L + w * B.R(.2f, .8f), W.T - 6 * scale, true);
            Once(1.2, say);
            break;
        case "drop":
            B.Appear(W.L + w * B.R(.2f, .8f), W.T - 10 * scale, false);
            Once(2.6, say);
            break;
        case "pop":
        case "jet": {
            float x = W.L + w * B.R(.15f, .85f);
            clipY = (int)W.B;
            popEnd = Now + 2.4;
            B.Appear(x, W.B + 58 * scale, false);
            B.Fling(0, -(float)Math.Sqrt(2 * 2300 * B.U * (how == "jet" ? 330 : 190) * B.U));
            Once(1.2, say);
            break;
        }
        default:
            B.Wings(off);
            if (how == "peek") {
                B.Wait(.4f);
                B.Walk(side < 0 ? W.L + 4 * scale : W.R - 4 * scale);
                B.Do("peek");
                B.Then(say);
                B.Walk(spot);
                B.Do(B.Pick("wave", "tada"));
            } else if (how == "cartwheel") {
                B.Wait(.3f);
                for (int i = 0; i < 3; i++)
                    B.Do("cartwheel");
                B.Do("tada");
                B.Then(say);
            } else if (how == "sneak") {
                B.Wait(.3f);
                B.Creep(spot);
                B.Do("curious");
                B.Then(say);
                B.Do("nod");
            } else if (how == "run") {
                B.Wait(.3f);
                B.Walk(side < 0 ? W.L + w * B.R(.45f, .7f) : W.R - w * B.R(.45f, .7f));
                B.Then(say);
                B.Do(B.Pick("tada", "bow", "spin"));
            } else {
                B.Wait(.4f);
                B.Walk(side < 0 ? W.L + 60 * scale : W.R - 60 * scale);
                B.Then(say);
                B.Walk(spot);
                B.Do(B.Pick("wave", "inspect", "wave", "point"));
            }
            break;
        }
        B.Noticed();
        poke.Set();
    }
    string Greeting(Win f, bool tab, string how) {
        string t = f.Title.ToLowerInvariant(), p = f.Proc.ToLowerInvariant();
        if (Notice.Private(f.Proc, f.Title))
            return "";
        if (how == "tab")
            return B.Pick("Whoa! Fresh tab. Slippery.", "I was in there!", "You opened that right on top of me.",
                          "New tab, new me.");
        if (how == "drop" && B.Chance(.5f))
            return B.Pick("I meant to do that.", "Stuck the landing. Mostly.");
        if (how == "pop" && B.Chance(.5f))
            return B.Pick("Boo!", "Guess who.", "You can't cover me up that easily.");
        if (how == "jet" && B.Chance(.6f))
            return B.Pick("Coming through!", "Best unlock ever.");
        if (how == "sneak" && B.Chance(.5f))
            return B.Pick("Pretend you didn't see me.", "Just checking what we're doing.");
        if (how == "peek" && B.Chance(.5f))
            return B.Pick("Psst. Whatcha doing?", "Is it safe to come in?", "Knock knock.");
        if (tab)
            return B.Pick("Ooh, a blank page. Where to?", "New tab! Where are we going?", "How many tabs is that now?",
                          "Anything is possible in a new tab.", "Hold on, wait for me!");
        if (Regex.IsMatch(t, "youtube"))
            return B.Pick("Movie time? I'll get the popcorn.", "Save me a seat!");
        if (p.Contains("roblox"))
            return B.Pick("Boss fight time?", "Ooh, are we building today?");
        if (p == "code" || Regex.IsMatch(t, "github|visual studio"))
            return B.Pick("Code! I'll look for bugs. The other kind.", "Ooh, are we shipping something?");
        if (p.Contains("teams") || t.Contains("teams"))
            return B.Pick("Professional face on.", "Meeting? I'll be quiet. Ish.");
        if (p == "winword" || Regex.IsMatch(t, "word|google docs|document"))
            return B.Pick("Essay? I believe in you.", "I'll proofread. For snacks.");
        if (p == "explorer")
            return B.Pick("What are we looking for?", "It's in Downloads. It's always in Downloads.");
        if (Regex.IsMatch(t, "claude|chatgpt|gemini"))
            return B.Pick("Hey, who's that? I'm your AI.", "Oh. Talking to other robots, I see.");
        if (p == "packettracer" || t.Contains("packet tracer"))
            return B.Pick("Routers! My people.", "Don't forget no shutdown.");
        return B.Pick("Wait for me!", "Excuse me, coming through.", "Ooh, what's this one?", "You covered me up, you know.",
                      "I'm here, I'm here!", "Hi again.");
    }

    // ---------- how the laptop is doing ----------
    volatile float cpuNow = 0, memNow = 0;
    double hotT, fullT, hotNext = 90, fullNext = 180, batNext;
    string blame = "", blameMem = "";
    volatile bool wantBlame, blamed;
    Action afterBlame;
    void Watch() {
        long i0, k0, u0;
        Sys.GetSystemTimes(out i0, out k0, out u0);
        while (true) {
            Thread.Sleep(wantBlame ? 100 : 4000);
            try {
                if (wantBlame) {
                    string c, m;
                    Blame(out c, out m);
                    blame = c;
                    blameMem = m;
                    wantBlame = false;
                    blamed = true;
                    continue;
                }
                long i, k, u;
                if (Sys.GetSystemTimes(out i, out k, out u)) {
                    double all = k - k0 + u - u0;
                    if (all > 0)
                        cpuNow = (float)(1 - (i - i0) / all);
                    i0 = i;
                    k0 = k;
                    u0 = u;
                }
                Sys.MEM s = new Sys.MEM();
                if (Sys.GlobalMemoryStatusEx(s))
                    memNow = s.Load / 100f;
            } catch (Exception e) {
                Log.Write("Watch: " + e.Message);
                wantBlame = false;
                Thread.Sleep(60000);
            }
        }
    }
    static void Blame(out string cpu, out string mem) {
        Dictionary<int, double> a = new Dictionary<int, double>();
        foreach (Process p in Process.GetProcesses())
            using (p) try { a[p.Id] = p.TotalProcessorTime.TotalSeconds; } catch {
            }
        Stopwatch t = Stopwatch.StartNew();
        Thread.Sleep(1600);
        double sec = t.Elapsed.TotalSeconds * Math.Max(1, Environment.ProcessorCount);
        Dictionary<string, double> c = new Dictionary<string, double>(), m = new Dictionary<string, double>();
        foreach (Process p in Process.GetProcesses())
            using (p) try {
                if (p.Id <= 4)
                    continue;
                string n = Nice(p.ProcessName);
                double v;
                m.TryGetValue(n, out v);
                m[n] = v + p.WorkingSet64 / 1073741824.0;
                double w;
                if (a.TryGetValue(p.Id, out w)) {
                    c.TryGetValue(n, out v);
                    c[n] = v + (p.TotalProcessorTime.TotalSeconds - w) / sec;
                }
            } catch {}
        cpu = mem = "";
        double best = .08;
        foreach (KeyValuePair<string, double> x in c)
            if (x.Value > best) {
                best = x.Value;
                cpu = x.Key + " is using " + Math.Round(x.Value * 100) + "% of the processor";
            }
        best = .3;
        foreach (KeyValuePair<string, double> x in m)
            if (x.Value > best) {
                best = x.Value;
                mem = x.Key + " is using " + x.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " GB";
            }
    }
    static string Nice(string p) {
        string l = p.ToLowerInvariant();
        switch (l) {
        case "msedgewebview2":
            return "Your wallpaper or another web app";
        case "msmpeng":
            return "Windows' virus scanner";
        case "robloxstudiobeta":
            return "Roblox Studio";
        case "robloxplayerbeta":
            return "Roblox";
        case "ms-teams":
            return "Teams";
        case "code":
            return "VS Code";
        case "searchindexer":
        case "searchhost":
            return "Windows Search";
        case "tiworker":
        case "trustedinstaller":
            return "Windows Update";
        case "dwm":
            return "Windows itself";
        case "svchost":
        case "system":
        case "memcompression":
        case "memory compression":
            return "Windows itself";
        case "msedge":
            return "Edge";
        case "explorer":
            return "File Explorer";
        }
        return l.StartsWith("lively") ? "Your wallpaper" : char.ToUpper(p[0]) + p.Substring(1);
    }
    void Laptop() {
        if (blamed) {
            blamed = false;
            Action a = afterBlame;
            afterBlame = null;
            if (a != null)
                a();
        }
        hotT = cpuNow > .92f ? hotT + .25 : Math.Max(0, hotT - .5);
        fullT = memNow > .955f ? fullT + .25 : 0;
        if (!L.Slow)
            return;
        if (hotT > 30 && Now > hotNext && Free && show == "") {
            hotNext = Now + 2700;
            hotT = 0;
            Look(delegate {
                if (!Free)
                    return;
                Log.Write("Laptop is busy. " + blame);
                B.Stop();
                B.Do("hot");
                B.Do("hot");
                B.Emit("drop", 2, 0x9adcff);
                Tell("Phew. Your laptop has been working flat out for a while." + (blame == "" ? "" : " " + blame + "."));
            });
        } else if (fullT > 60 && Now > fullNext && Free && show == "") {
            fullNext = Now + 7200;
            Look(delegate {
                if (!Free)
                    return;
                B.Do("hot");
                Tell("Memory is " + Math.Round(memNow * 100) + "% full." + (blameMem == "" ? "" : " " + blameMem + ".") +
                     " Closing something would help.");
            });
        }
        PowerStatus p = SystemInformation.PowerStatus;
        if (Now > batNext && Now > 30 && p.PowerLineStatus == PowerLineStatus.Offline && p.BatteryLifePercent > 0 &&
            p.BatteryLifePercent <= .15f && Free) {
            batNext = Now + 1500;
            B.Stop();
            B.Do("faint");
            B.Do("getup");
            Tell("Battery is at " + Math.Round(p.BatteryLifePercent * 100) + "%. Plug us in. Please. I live here.");
        }
    }
    void Look(Action then) {
        if (wantBlame)
            return;
        afterBlame = then;
        wantBlame = true;
    }
    void Report() {
        B.Mode = "";
        B.Stop();
        B.Do("inspect");
        Look(delegate {
            Tell("Processor " + Math.Round(cpuNow * 100) + "%, memory " + Math.Round(memNow * 100) + "%." +
                     (cpuNow > .85  ? " It's working hard."
                      : memNow > .9 ? " Memory is nearly full."
                                    : " Looks healthy to me."),
                 blame == "" && blameMem == ""
                     ? ""
                     : (blame == "" ? "" : blame + ". ") + (blameMem == "" ? "" : blameMem + " of memory."));
        });
    }

    // ---------- focus time ----------
    double ownEnd, wallEnd, focusFrom, offT, warnAt;
    int focusMin, strikes;
    bool wasFocus, pass;
    static readonly Regex Fun =
        new Regex("tiktok|instagram|reddit|twitter|\\bx\\.com\\b|\\/ " +
                      "x\\b|facebook|snapchat|pinterest|9gag|netflix|twitch|hulu|crunchyroll|disney\\+|prime video",
                  RegexOptions.IgnoreCase);
    bool Focusing {
        get { return ownEnd > 0 || L.Guard && wallEnd > Now; }
    }
    void StartFocus(int min) {
        if (doing != "")
            EndPlay("");
        ownEnd = Now + min * 60;
        focusMin = min;
    }
    void Focus() {
        double left = home.FocusLeft;
        if (Now - home.At < 12) {
            if (left > 0) {
                wallEnd = home.At + left;
                if (ownEnd == 0)
                    focusMin = Math.Max(1, home.FocusMs / 60000);
            } else if (home.FocusLeft < 0 && wallEnd > Now + 2)
                wallEnd = 0;
        }
        bool on = Focusing;
        if (on && !wasFocus) {
            wasFocus = true;
            focusFrom = Now;
            strikes = 0;
            offT = 0;
            pass = false;
            warnAt = Now + 8;
            if (!hidden && !inTank) {
                B.Wake();
                if (bubble == "")
                    Say(B.Pick("Focus time. I'll be right here, working too.", "Okay, both of us. Heads down.",
                               "Desk mode. Let's go."),
                        true);
            }
        }
        if (!on && wasFocus) {
            wasFocus = false;
            double min = (Now - focusFrom) / 60;
            bool done = finished || wallEnd > 0 && Now >= wallEnd - .5;
            finished = false;
            wallEnd = 0;
            B.Party("", B.X);
            if (done && min >= 1) {
                int m = (int)Math.Round(min), xp = Math.Min(60, m) + (m >= 20 ? 10 : 0);
                L.Focused += m;
                if (!hidden && !inTank) {
                    B.Stop();
                    B.Do("stretch");
                    B.Do("cheer");
                    Tell(m + (m == 1 ? " minute" : " minutes") + " done! Plus " + xp + " XP." +
                             (strikes == 0 && m >= 15 ? " And not one distraction. Proud of you." : ""),
                         m >= 20 ? "Go get some water. Doctor's orders. I'm not a doctor." : "");
                }
                Gain(xp);
            }
            return;
        }
        if (ownEnd > 0 && Now >= ownEnd) {
            ownEnd = 0;
            finished = true;
            System.Media.SystemSounds.Exclamation.Play();
            return;
        }
        if (!on || hidden || pass || !L.Guard || front == null || doing != "") {
            offT = 0;
            return;
        }
        string t = front.Title, p = front.Proc.ToLowerInvariant();
        bool web = Regex.IsMatch(p, "^(brave|chrome|msedge|firefox|opera|vivaldi)$"),
             fun = web && (Fun.IsMatch(t) ||
                           Regex.IsMatch(t, "youtube", RegexOptions.IgnoreCase) && Sound.Kind(p, t, true) != "music") ||
                   p == "robloxplayerbeta" || see.Kind == "game" && p != "robloxstudiobeta";
        offT = fun ? offT + .25 : 0;
        if (offT > 6 && Now > warnAt && !B.Held && !B.Air && B.Mode == "" && mic == null) {
            warnAt = Now + 45;
            offT = 0;
            strikes++;
            int m = Math.Max(1, (int)Math.Ceiling(((ownEnd > 0 ? ownEnd : wallEnd) - Now) / 60));
            string name = Regex.IsMatch(t, "youtube", RegexOptions.IgnoreCase) ? "YouTube"
                          : p.StartsWith("roblox")                             ? "Roblox"
                                                                               : "That";
            B.Leave();
            B.GoTo(0, Math.Max(W.L + 60 * scale, Math.Min(W.R - 60 * scale, front.R.Left + front.R.Width * .5f)));
            B.Do("stop");
            string left2 = m + (m == 1 ? " minute" : " minutes") + " left";
            queue.Clear();
            if (strikes == 1)
                Tell("Whoa, stop! We said " + focusMin + " minutes. " + left2 + ".",
                     "If it's for class, tell me \"it's for class\".");
            else
                Tell(strikes == 2 ? "Again? " + name + " will still be there in " + m + (m == 1 ? " minute." : " minutes.")
                                  : B.Pick("I'm not mad. I'm disappointed.", "The sign is not a suggestion.",
                                           "Blink twice if " + name + " is holding you hostage.") +
                                        " " + char.ToUpper(left2[0]) + left2.Substring(1) + ".");
        }
    }
    bool finished;

    // ---------- the fish tank ----------
    bool inTank;
    double swimAt = 300, swimT, swimEnd, coverT, seenT;
    int swimStep;
    float swimX, swimY;
    Rectangle tankR;
    bool TankThere(out Rectangle r) {
        r = Rectangle.Empty;
        double[] t = home.Tank;
        if (!Connected || t == null)
            return false;
        Rectangle s = Screen.PrimaryScreen.Bounds;
        r = new Rectangle(s.X + (int)(t[0] * s.Width), s.Y + (int)(t[1] * s.Height), (int)(t[2] * s.Width),
                          (int)(t[3] * s.Height));
        return r.Width > 100 && r.Height > 80;
    }
    bool TankClear(Rectangle r) {
        double a = r.Width * (double)r.Height, c = 0;
        foreach (Win w in wins) {
            Rectangle i = Rectangle.Intersect(w.R, r);
            c = Math.Max(c, i.Width * (double)i.Height / a);
        }
        return c < .2;
    }
    void GoSwim(bool asked) {
        Rectangle r;
        if (!TankThere(out r)) {
            if (asked) {
                B.Do("shrug");
                Say("I can't find the fish tank. Is your wallpaper running?", true);
            }
            return;
        }
        if (!TankClear(r)) {
            if (asked) {
                B.Do("point");
                Say("There's a window in front of the tank. Move it out of the way and ask me again.", true);
            }
            return;
        }
        if (doing != "")
            EndPlay("");
        doing = "swim";
        swimStep = 0;
        swimT = Now;
        tankR = r;
        swimX = Math.Max(W.L + 40 * scale, Math.Min(W.R - 40 * scale, r.Left + r.Width / 2f));
        swimY = r.Top + r.Height * .88f;
        Post("swim", "{\"on\":false,\"soon\":true}");
        quick = true;
        if (B.Show != "")
            B.Party("", B.X);
        B.Stop();
        B.Wake();
        B.GoTo(0, swimX);
        B.Do("wave");
        Say(B.Pick("Cannonball!", "Hold my antenna. I'm going in.", "The fish look hungry. BRB."), true);
        Log.Write("Going for a swim");
    }
    void Tank() {
        Rectangle r;
        bool there = TankThere(out r), clear = there && TankClear(r);
        seenT = clear ? seenT + .25 : 0;
        if (doing == "swim") {
            if (!inTank) {
                if (swimStep == 0 && (!B.Busy && B.On == 0 && Math.Abs(B.X - swimX) < 40 * scale || Now - swimT > 11)) {
                    if (!clear || B.Held || B.On != 0 || B.Y < swimY) {
                        EndPlay("Never mind. Too much stuff in the way.");
                        return;
                    }
                    swimStep = 1;
                    B.Stop();
                    B.Solo = "";
                    B.Fling(0, -(float)Math.Sqrt(2 * 2300 * B.U * (B.Y - swimY + 50 * B.U)));
                    swimT = Now;
                } else if (Now - swimT > 16)
                    EndPlay("");
                return;
            }
            if (swimStep == 3)
                return;
            coverT = clear ? 0 : coverT + .25;
            bool called = Now - swimT > 4 && Now - home.At < 3 && !home.Swim;
            if (Now > swimEnd || coverT > 2 || called || !Connected)
                OutOfTank(coverT > 2 ? ""
                          : called   ? "You called?"
                                     : B.Pick("That shark is a terrible driver.", "I'm soaked. Worth it.",
                                              "The whale says hi. Slow router today, he says.", "Fed the fish. They unionized."));
            return;
        }
        if (L.Swim && S.Energy > 0 && S.Chatty > 0 && seenT > 25 && Now > swimAt && Free && show == "" && W.Away < 240 &&
            B.Show == "") {
            swimAt = Now + 1500 + dice.Next(1200);
            GoSwim(false);
        }
    }
    // The jump itself, checked every frame.
    void Leap() {
        if (swimStep != 1)
            return;
        if (B.Held) {
            EndPlay("");
            return;
        }
        if (B.Air && B.Y > swimY + 8 && B.VY < 0)
            return;
        if (Now - swimT > 2.5 || !B.Air) {
            EndPlay("");
            return;
        }
        Post("swim", "{\"on\":true}");
        inTank = true;
        quick = true;
        swimT = Now;
        swimEnd = Now + 70 + dice.Next(40);
        coverT = 0;
        L.Swims++;
        if (ears != null)
            ears.Deaf = false;
        body.Visible = false;
        bub.Visible = false;
        bubble = "";
        queue.Clear();
    }
    void OutOfTank(string line) {
        if (!inTank)
            return;
        Post("swim", "{\"on\":false}");
        quick = false;
        swimEnd = Now + 99;
        double wait = line == "" ? .2 : 1.1;
        swimStep = 3;
        Once(wait, delegate { BackOut(line); });
    }
    void BackOut(string line) {
        if (!inTank)
            return;
        inTank = false;
        quick = false;
        doing = "";
        swimAt = Math.Max(swimAt, Now + 1200);
        Post("swim", "{\"on\":false}");
        B.Appear(swimX, Math.Min(swimY, W.B - 60 * scale), true);
        if (!hidden) {
            body.Visible = true;
            bub.Visible = true;
            Top();
        }
        B.Emit("drop", 4, 0x9adcff);
        if (line != "")
            Tell(line);
    }

    // ---------- games ----------
    CardBox card;
    CardBox Card {
        get {
            if (card == null) {
                card = new CardBox(dpi);
                card.Pick = delegate(int i) {
                    Safe("card", delegate { Picked(i); });
                };
                card.Next = delegate {
                    Safe("card", NextQ);
                };
                card.Closed2 = delegate {
                    Safe("card", delegate {
                        if (doing == "quiz")
                            EndQuiz();
                        else
                            EndPlay("");
                    });
                };
            }
            return card;
        }
    }
    void ShowCard() {
        CardBox c = Card;
        int y = (int)B.Y - 62 * scale - c.Height;
        Rectangle a = Rectangle.FromLTRB((int)W.L, (int)W.T, (int)W.R, (int)W.B);
        int x = (int)B.X - c.Width / 2;
        if (y < W.T + 4) {
            y = (int)W.T + 4;
            x = B.X > (W.L + W.R) / 2 ? (int)B.X - c.Width - 30 * scale : (int)B.X + 30 * scale;
        }
        if (!c.Visible) {
            c.Put(x, y, a);
            c.Show();
            c.Put(x, y, a);
            N.SetForegroundWindow(c.Handle);
            c.Activate();
        } else
            c.Put(c.Left, c.Top, a);
    }
    void EndPlay(string line) {
        string was = doing;
        if (was == "")
            return;
        if (was == "swim") {
            if (inTank) {
                BackOut(line);
                return;
            }
            Post("swim", "{\"on\":false}");
            quick = false;
        }
        doing = "";
        forceHat = "";
        B.Solo = "";
        B.Carry = false;
        if (card != null)
            card.Done();
        if (ballW != null)
            ballW.Hide();
        ballOn = false;
        if (was == "seek") {
            clipY = int.MaxValue;
            if (seekStep >= 1) {
                B.Appear(B.X, Math.Min(B.Y - 40 * scale, W.B - 70 * scale), false);
                body.Visible = !hidden;
            }
            seekStep = 0;
        }
        Front();
        if (line != "" && !hidden)
            Tell(line);
    }

    // quiz
    Study study;
    List<Q> qs;
    int qi, qr, qMark;
    string qTopic = "";
    readonly List<string> qBad = new List<string>();
    void StartQuiz(string said) {
        if (NoteQuiz(said))
            return;
        string t = Study.Topic(said);
        if (doing != "")
            EndPlay("");
        B.Mode = "";
        if (study == null)
            study = new Study(dice);
        if (t != "") {
            Open(study.Round(t, 8, L.Missed), t);
            return;
        }
        if (!brain.Ready) {
            B.Do("shrug");
            Say("On my own I can only quiz you on networking and security. Plug in my brain for " + said + ".", true);
            return;
        }
        Say("Give me a few seconds, I'm writing questions about " + said + ".", true);
        B.Mode = "think";
        int id = ++asked;
        brain.Quiz(said, delegate(List<Q> l) {
            Ui(delegate {
                if (id != asked)
                    return;
                B.Mode = "";
                if (l == null || l.Count == 0) {
                    B.Do("shrug");
                    Say("I couldn't come up with questions right now. Try again in a minute, or ask me for networking.", true);
                    return;
                }
                Open(l, said);
            });
        });
    }
    void Open(List<Q> l, string topic) {
        qs = l;
        qi = 0;
        qr = 0;
        qTopic = topic;
        qBad.Clear();
        queue.Clear();
        bubble = "";
        doing = "quiz";
        forceHat = "cap";
        if (B.Show != "")
            B.Party("", B.X);
        B.Stop();
        B.Wake();
        B.Solo = "ask";
        Log.Write("Quiz: " +
                  (FromNotes ? "your notes"
                   : Written ? "a topic from the AI"
                             : topic) +
                  ", " + l.Count + " questions");
        ShowQ();
    }
    bool FromNotes {
        get { return qs != null && qs.Count > 0 && qs[0].Id.StartsWith("n:"); }
    }
    bool Written {
        get { return qs != null && qs.Count > 0 && (qs[0].Id == "" || FromNotes); }
    }
    void ShowQ() {
        Q q = qs[qi];
        Card.Ask(q.Ask, q.A,
                 "Question " + (qi + 1) + " of " + qs.Count + (qi > 0 ? ", " + qr + " right so far" : "") +
                     (FromNotes ? ". AI wrote this from your notes, so double-check anything odd."
                      : Written ? ". Written by AI, so double-check anything odd."
                                : ""),
                 true);
        ShowCard();
    }
    void Picked(int i) {
        if (doing == "rps") {
            Throw(i);
            return;
        }
        if (doing != "quiz" || qs == null)
            return;
        Q q = qs[qi];
        bool ok = i == q.Right;
        L.Asked++;
        if (ok) {
            L.Right++;
            qr++;
        } else
            qBad.Add(q.Id);
        if (q.Id.StartsWith("n:")) {
            Note nt = NoteOf(q.Id);
            if (nt != null && !nt.Done.Contains(q.Id))
                nt.Done.Add(q.Id);
        }
        if (q.Id != "") {
            int m;
            L.Missed.TryGetValue(q.Id, out m);
            m = ok ? m - 1 : m + 2;
            if (m <= 0)
                L.Missed.Remove(q.Id);
            else
                L.Missed[q.Id] = Math.Min(m, 6);
        }
        B.Stop();
        B.Do(ok ? B.Pick("cheer", "clap", "tada", "nod") : B.Pick("shake", "facepalm", "shrug"));
        if (ok)
            B.Emit("star", 3, 0xffe08a);
        Card.Answer(q.Right, i, (ok ? B.Pick("Right! ", "Yes! ", "Correct. ") : "Not quite. ") + q.Why,
                    qi + 1 < qs.Count ? "Next" : "Finish");
        ShowCard();
    }
    void NextQ() {
        if (doing != "quiz")
            return;
        qi++;
        if (qi >= qs.Count) {
            EndQuiz();
            return;
        }
        ShowQ();
    }
    void EndQuiz() {
        int n = qs.Count, right = qr;
        bool full = qi >= qs.Count;
        string weak = "";
        Dictionary<string, int> c = new Dictionary<string, int>();
        foreach (string b in qBad)
            if (b != "") {
                string k = Weak(b);
                int v;
                c.TryGetValue(k, out v);
                c[k] = v + 1;
                if (weak == "" || c[k] > c[weak])
                    weak = k;
            }
        if (FromNotes)
            SaveNotes();
        EndPlay("");
        int xp = right * 4;
        if (!full) {
            if (right > 0)
                Gain(xp);
            Say(right > 0 ? "Okay, we'll stop there. " + right + " right, plus " + xp + " XP." : "Okay, another time.", true);
            return;
        }
        B.Do(right == n ? "dance" : right * 2 >= n ? "clap" : "nod");
        Tell(right + " out of " + n +
                 (right == n           ? "! Perfect. I'm calling your professor."
                  : right * 4 >= n * 3 ? "! That's solid."
                  : right * 2 >= n     ? ". Getting there."
                                       : ". That's what practice is for.") +
                 (xp > 0 ? " Plus " + xp + " XP." : ""),
             weak == "" ? "" : "Worth another look: " + weak + ". I'll ask you those again next time.");
        if (xp > 0)
            Gain(xp);
    }

    // rock paper scissors, first to two
    int you, him;
    void StartRps() {
        if (doing != "")
            EndPlay("");
        B.Mode = "";
        queue.Clear();
        bubble = "";
        doing = "rps";
        you = him = 0;
        if (B.Show != "")
            B.Party("", B.X);
        B.Stop();
        B.Wake();
        B.Solo = "idle";
        AskRps();
    }
    void AskRps() {
        if (doing != "rps")
            return;
        Card.Ask("Rock, paper, scissors. First to two wins. What are you throwing?", new string[] { "Rock", "Paper", "Scissors" },
                 "You " + you + ", " + S.Name + " " + him, false);
        ShowCard();
    }
    void Throw(int i) {
        Card.Hide();
        Front();
        int h = dice.Next(3);
        string[] n = { "rock", "paper", "scissors" };
        B.Stop();
        B.Do("shoot");
        B.Then(delegate { B.Emit(n[h], 1, h == 0 ? 0xbdeed6 : h == 1 ? 0xfff2c4 : 0xffd0bf); });
        B.Do("reveal");
        int r = (i - h + 3) % 3;
        if (r == 1)
            you++;
        if (r == 2)
            him++;
        B.Then(delegate {
            if (doing != "rps")
                return;
            string s = r == 0   ? "Both " + n[i] + ". Great minds."
                       : r == 1 ? Up(n[i]) +
                                      (i == 0   ? " breaks scissors"
                                       : i == 1 ? " covers rock"
                                                : " cuts paper") +
                                      ". You got me."
                                : Up(n[h]) +
                                      (h == 0   ? " breaks scissors"
                                       : h == 1 ? " covers rock"
                                                : " cuts paper") +
                                      ". Point for me!";
            if (you < 2 && him < 2) {
                Say(s, true);
                B.Do(r == 2 ? "laugh" : r == 1 ? "facepalm" : "shrug");
                Once(2.6, AskRps);
                return;
            }
            bool won = you == 2;
            EndPlay("");
            B.Do(won ? "tantrum" : "dance");
            Tell(s, won ? B.Pick("You win. I demand a rematch.", "Fine. You win. This time.")
                        : B.Pick("I win! Undefeated. Don't check that.", "Victory! Read my mind next time."));
            if (won)
                Once(1, delegate { Gain(3); });
        });
    }
    static string Up(string s) { return char.ToUpper(s[0]) + s.Substring(1); }

    // fetch
    Ghost ballW;
    Bitmap ballB;
    bool ballReady, ballOn, ballHeld, thrown;
    float bx, by, bvx, bvy, throwX;
    double ballIdle;
    int fetched;
    readonly Queue<double[]> ballTrail = new Queue<double[]>();
    void StartBall() {
        if (doing != "")
            EndPlay("");
        B.Mode = "";
        queue.Clear();
        doing = "ball";
        if (B.Show != "")
            B.Party("", B.X);
        B.Stop();
        B.Wake();
        if (ballW == null) {
            ballW = new Ghost();
            ballW.MouseDown += delegate(object o, MouseEventArgs e) {
                if (doing != "ball" || B.Carry)
                    return;
                if (e.Button == MouseButtons.Right) {
                    EndPlay("Good game.");
                    return;
                }
                ballHeld = true;
                ballTrail.Clear();
                ballW.Capture = true;
                ballIdle = Now;
            };
            ballW.MouseUp += delegate {
                if (!ballHeld)
                    return;
                ballHeld = false;
                ballW.Capture = false;
                Point c = Cursor.Position;
                if (ballTrail.Count > 1) {
                    double[] a = ballTrail.Peek();
                    double t = Math.Max(.016, Now - a[0]);
                    bvx = (float)Math.Max(-2600, Math.Min(2600, (c.X - a[1]) / t));
                    bvy = (float)Math.Max(-2200, Math.Min(2200, (c.Y - a[2]) / t));
                } else
                    bvx = bvy = 0;
                throwX = bx;
                thrown = true;
                ballIdle = Now;
            };
        }
        Figure f = new Figure();
        f.Thing("ball");
        int x0 = 200, y0 = 200, x1 = -1, y1 = -1;
        for (int y = 0; y < Figure.H; y++)
            for (int x = 0; x < Figure.W; x++)
                if (f.Px[y * Figure.W + x] != 0) {
                    x0 = Math.Min(x0, x);
                    x1 = Math.Max(x1, x);
                    y0 = Math.Min(y0, y);
                    y1 = Math.Max(y1, y);
                }
        int q = scale;
        if (ballB != null)
            ballB.Dispose();
        ballB = new Bitmap((x1 - x0 + 1) * q, (y1 - y0 + 1) * q, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < ballB.Height; y++)
            for (int x = 0; x < ballB.Width; x++)
                ballB.SetPixel(x, y, Color.FromArgb(f.Px[(y / q + y0) * Figure.W + x / q + x0]));
        fetched = 0;
        ballOn = true;
        ballHeld = thrown = false;
        float d = B.X > (W.L + W.R) / 2 ? -1 : 1;
        bx = Math.Max(W.L + 30 * scale, Math.Min(W.R - 30 * scale, B.X + d * 60 * scale));
        by = Math.Max(W.T + 60 * scale, W.B - 160 * scale);
        bvx = bvy = 0;
        ballIdle = Now;
        ballW.Show();
        ballReady = false;
        if (B.On != 0)
            B.GoTo(0, B.X);
        B.Solo = "wait";
        Say("Grab the ball and throw it!", true);
    }
    void BallMove(float dt) {
        if (!ballOn || ballW == null)
            return;
        if (B.Carry) {
            if (ballW.Visible)
                ballW.Hide();
            return;
        }
        float r = ballB.Height / 2f, g = 2300 * B.U;
        if (ballHeld) {
            Point c = Cursor.Position;
            bx = c.X;
            by = c.Y + r;
            ballTrail.Enqueue(new double[] { Now, c.X, c.Y });
            while (ballTrail.Count > 0 && Now - ballTrail.Peek()[0] > .09)
                ballTrail.Dequeue();
        } else {
            bvy += g * dt;
            bx += bvx * dt;
            by += bvy * dt;
            if (bx < W.L + r) {
                bx = W.L + r;
                bvx = Math.Abs(bvx) * .6f;
            }
            if (bx > W.R - r) {
                bx = W.R - r;
                bvx = -Math.Abs(bvx) * .6f;
            }
            if (by < W.T + r * 2) {
                by = W.T + r * 2;
                bvy = Math.Abs(bvy) * .5f;
            }
            if (by >= W.B) {
                by = W.B;
                if (bvy > 130 * B.U)
                    bvy = -bvy * .55f;
                else
                    bvy = 0;
                bvx *= bvy == 0 ? Math.Max(0, 1 - 2.6f * dt) : .85f;
            }
        }
        if (!ballW.Visible)
            ballW.Show();
        ballW.Show(ballB, (int)(bx - ballB.Width / 2f), (int)(by - ballB.Height));
        if (!ballReady) {
            ballReady = true;
            ballW.Solid(false);
            ballW.Solid(true);
        }
    }
    void BallMind() {
        if (doing != "ball")
            return;
        if (Now - ballIdle > 50 && !B.Carry) {
            EndPlay(fetched > 0 ? "Good game. " + fetched + (fetched == 1 ? " catch." : " catches.")
                                : "No throwing? I'll put it away.");
            return;
        }
        if (B.Held || B.Air || B.Mode != "" || B.Carry)
            return;
        if (ballHeld) {
            B.Solo = "wait";
            B.Face = bx > B.X ? 1 : -1;
            return;
        }
        if (!thrown) {
            B.Solo = Now - ballIdle < 6 ? "wait" : "idle";
            return;
        }
        B.Solo = "idle";
        if (B.On != 0) {
            if (!B.Busy)
                B.GoTo(0, bx);
            return;
        }
        if (Math.Abs(bx - B.X) < 26 * B.U && by > W.B - 34 * B.U) {
            thrown = false;
            B.Stop();
            B.Do("pickup");
            B.Then(delegate {
                if (doing != "ball")
                    return;
                B.Carry = true;
                float to = Math.Max(W.L + 60 * scale, Math.Min(W.R - 60 * scale, throwX));
                B.Walk(to);
                B.Do("drop");
                B.Then(delegate {
                    B.Carry = false;
                    if (doing != "ball")
                        return;
                    bx = B.X + (B.Face < 0 ? -20 : 20) * B.U;
                    by = W.B;
                    bvx = (B.Face < 0 ? -1 : 1) * 60 * B.U;
                    bvy = -260 * B.U;
                    ballIdle = Now;
                    fetched++;
                    if (fetched <= 5)
                        Gain(1);
                    if (fetched == 1 || B.Chance(.3f))
                        Say(B.Pick("Again! Again!", "Got it! Throw it farther.", "I'm basically a golden retriever.",
                                   "My little legs!"),
                            false);
                });
            });
            return;
        }
        if (B.WalkTo(bx))
            ballIdle = Now;
    }

    // hide and seek
    int seekStep, clipY = int.MaxValue, giggle;
    float seekX, seekLine, seekUp;
    long seekId;
    double seekT, seekEnd;
    void StartSeek() {
        if (doing != "")
            EndPlay("");
        B.Mode = "";
        queue.Clear();
        doing = "seek";
        seekStep = 0;
        seekT = Now;
        if (B.Show != "")
            B.Party("", B.X);
        B.Stop();
        B.Wake();
        B.Solo = "wait";
        Say("Close your eyes and count to five! Click me when you find me.", true);
        Once(3.2, delegate {
            if (doing != "seek" || seekStep != 0)
                return;
            if (B.Held || B.Air) {
                EndPlay("You can't hold me and count. That's cheating.");
                return;
            }
            B.Stop();
            B.Solo = "";
            seekStep = 1;
            seekT = Now + 3;
            bubble = "";
            body.Visible = false;
            PickSpot();
        });
    }
    void PickSpot() {
        List<Surf> l = new List<Surf>();
        foreach (Surf s in W.Surfs)
            if (s.Id > 0 && s.X1 - s.X0 > 60 * scale && s.Y > W.T + 40 * scale && s.Y < W.B - 60 * scale)
                l.Add(s);
        if (l.Count > 0 && dice.Next(4) > 0) {
            Surf s = l[dice.Next(l.Count)];
            seekId = s.Id;
            seekLine = s.Y;
            seekX = s.X0 + 28 * scale + (float)dice.NextDouble() * (s.X1 - s.X0 - 56 * scale);
        } else {
            seekId = 0;
            seekLine = W.B;
            float x;
            int k = 0;
            do
                x = W.L + 30 * scale + (float)dice.NextDouble() * (W.R - W.L - 60 * scale);
            while (Math.Abs(x - B.X) < 220 * scale && k++ < 20);
            seekX = x;
        }
        seekUp = 0;
        giggle = 0;
    }
    void SeekMove(float dt) {
        if (Now < seekT)
            return;
        if (seekStep == 1) {
            seekStep = 2;
            seekEnd = Now + 45;
            body.Visible = true;
            Top();
        }
        if (seekId != 0) {
            Surf s = B.Find(seekId, seekX);
            if (s == null || seekX < s.X0 - 10 || seekX > s.X1 + 10) {
                Found("Hey! You moved my hiding spot.");
                return;
            }
            seekLine = s.Y;
        }
        double t = (Now - seekT) % 6.5;
        bool peek = t > 2.2 && t < 4.8;
        seekUp += ((peek ? 31f : 4f) - seekUp) * Math.Min(1, dt * 7);
        clipY = (int)seekLine;
        B.X = seekX;
        B.Y = seekLine + (54 - seekUp) * scale;
        B.Still(peek && t > 3.6 ? "curious" : "idle", dt);
        int g = (int)((Now - seekT) / 13);
        if (g > giggle) {
            giggle = g;
            if (peek)
                giggle = g;
            B.Emit("note", 1, 0x7dffc0);
            Say(B.Pick("Hehe.", "Cold. Very cold.", "Psst."), true);
        }
        if (Now > seekEnd) {
            EndPlay("You give up? I was right here!");
            B.Do("laugh");
        }
    }
    void Found(string line) {
        if (doing != "seek" || seekStep < 2)
            return;
        double s = Now - seekT;
        EndPlay(line != "" ? line : s < 8 ? "Already?! You peeked." : "You found me! That took " + Math.Round(s) + " seconds.");
        Once(1.5, delegate { Gain(3); });
    }

    // ---------- asking for all this ----------
    bool LifeCommand(string s) {
        Match m;
        if (doing == "quiz" && (m = Regex.Match(s, "^(answer |is it |it's |its |option )?([abcd])$")).Success) {
            B.Mode = "";
            Safe("card", delegate { Picked(m.Groups[2].Value[0] - 'a'); });
            return true;
        }
        if (doing == "quiz" && Regex.IsMatch(s, "^(next|next one|next question)$")) {
            B.Mode = "";
            NextQ();
            return true;
        }
        if (doing == "rps" && Array.IndexOf(new string[] { "rock", "paper", "scissors" }, s) >= 0) {
            B.Mode = "";
            Throw(Array.IndexOf(new string[] { "rock", "paper", "scissors" }, s));
            return true;
        }
        if (doing != "" &&
            Regex.IsMatch(s, "^(stop|quit|end|cancel|exit|i give up|give up)( playing| the game| game| the quiz| quiz| it)?$")) {
            B.Mode = "";
            if (doing == "quiz")
                EndQuiz();
            else
                EndPlay("Okay, we'll stop.");
            return true;
        }
        m = Regex.Match(s, @"^(quiz|test|study|question)( with)?( me| us)?( on| about| for| in)?( my| the)?( .+)?$");
        if (m.Success && (m.Groups[3].Success || m.Groups[4].Success || s == "quiz")) {
            StartQuiz(m.Groups[6].Value.Trim());
            return true;
        }
        if (Regex.IsMatch(s, @"^((let'?s )?play )?(ball|catch|fetch)$|^play with me$|^let'?s play$")) {
            StartBall();
            return true;
        }
        if (Regex.IsMatch(s, @"^((let'?s )?play )?rock,? paper,? scissors$")) {
            StartRps();
            return true;
        }
        if (Regex.IsMatch(s, @"^((let'?s )?play )?hide and seek$")) {
            StartSeek();
            return true;
        }
        if (Regex.IsMatch(s, @"^(go |let'?s go )?(for a )?(swim|swimming)$|^(go |jump |get )(in|into|to) (the |my " +
                                 @")?(wallpaper|tank|fish tank|aquarium|water)$|^feed the fish$")) {
            B.Mode = "";
            GoSwim(true);
            return true;
        }
        if (Focusing &&
            Regex.IsMatch(
                s, @"\b(for|it'?s) (class|school|work|homework)\b|^let me( watch)?$|^(it'?s|this is) (allowed|okay|fine)$")) {
            pass = true;
            B.Mode = "";
            B.Do("nod");
            Say("Okay, I believe you. I'll leave you alone until the timer ends.", true);
            return true;
        }
        if (Regex.IsMatch(s, @"^(stop|end|cancel) (the )?(focus|focusing|focus timer|focus mode)$")) {
            B.Mode = "";
            if (ownEnd > 0) {
                ownEnd = 0;
                Say("Okay, focus time is over.", true);
            } else
                Say(wallEnd > Now ? "That timer is on your wallpaper. Press Reset there to stop it."
                                  : "We're not focusing right now.",
                    true);
            return true;
        }
        m = Regex.Match(s, @"^(start |let'?s |time to )?(a )?(focus|study session)( mode| time| timer| with me)?( for)?( " +
                               @"(\d+))?( ?(m|min|mins|minutes|minute))?$");
        if (m.Success) {
            int n = m.Groups[7].Success ? int.Parse(m.Groups[7].Value) : 25;
            B.Mode = "";
            if (n < 1 || n > 240)
                return false;
            StartFocus(n);
            return true;
        }
        if (Regex.IsMatch(s, @"^(make an entrance|come in|enter)$") && front != null) {
            B.Mode = "";
            Enter(front, false, "");
            return true;
        }
        if (HintCommand(s))
            return true;
        if (Regex.IsMatch(s, @"^((can|could) i |let me |i want to |i'?m going to |i'?ll )?feed (you|him)( .*)?$|^(eat|read) " +
                                 @"(this |my |a |some )?(file|pdf|notes?|slides?|homework)$|^(are you |you )?hungry$")) {
            Ui(PickFile);
            return true;
        }
        if (Regex.IsMatch(s, @"^explain (what i |the )?(highlighted|highlight|selected|selection)( text)?$")) {
            Safe("explain", ExplainThis);
            return true;
        }
        if (test && s.StartsWith("eat ")) {
            Feed(s.Substring(4), 1);
            return true;
        }
        if (test && s.StartsWith("roll ")) {
            string[] z = s.Split(' ');
            Rectangle sb = Screen.PrimaryScreen.Bounds;
            lock (wheelLock) {
                wheel += int.Parse(z[3]);
                wheelX = int.Parse(z[1]) / (float)sb.Width;
                wheelY = int.Parse(z[2]) / (float)sb.Height;
            }
            wheelGo.Set();
            return true;
        }
        if (test && front != null && s.StartsWith("enter ")) {
            Enter(front, false, s.Substring(6));
            return true;
        }
        if (Regex.IsMatch(
                s, @"^(what'?s my day|my day|morning rundown|rundown|give me the rundown|brief me|good morning)( like)?$")) {
            B.Mode = "";
            Rundown(false);
            return true;
        }
        if (Regex.IsMatch(s, @"^(why is |is |how is |how'?s )?(my |the )?(laptop|computer|pc)( so)?( doing| slow| laggy| okay| " +
                                 @"ok)?$|^what'?s slowing (me|my laptop|my computer|it) down$")) {
            Report();
            return true;
        }
        if (Regex.IsMatch(s, @"^(what level are you|your level|what'?s your level|level|xp)$")) {
            B.Mode = "";
            B.Do("tada");
            int l = L.Level;
            Say("I'm " + Status + "." +
                    (l < Story.Steps.Length ? " Next I unlock " + Gifts[l] + "." : " I have everything. I am complete."),
                true);
            return true;
        }
        return false;
    }
    bool LifeAct(string act, string arg, string say) {
        switch (act) {
        case "quiz":
            StartQuiz(arg);
            return true;
        case "play":
            if (arg.Contains("rock") || arg.Contains("rps"))
                StartRps();
            else if (arg.Contains("hide") || arg.Contains("seek"))
                StartSeek();
            else
                StartBall();
            return true;
        case "focus": {
            int n;
            string d = Regex.Match(arg, @"\d+").Value;
            StartFocus(int.TryParse(d, out n) && n > 0 && n <= 240 ? n : 25);
            return true;
        }
        case "swim":
            GoSwim(true);
            return true;
        case "feed":
            PickFile();
            return true;
        case "hint":
            AskHint(arg.Contains("answer"));
            return true;
        case "status":
            Report();
            return true;
        case "day":
            Rundown(false);
            return true;
        }
        return false;
    }

    // ---------- menu ----------
    ToolStripMenuItem mLevel, mOut, mReact;
    readonly List<KeyValuePair<ToolStripMenuItem, Func<bool>>> ticks = new List<KeyValuePair<ToolStripMenuItem, Func<bool>>>();
    ToolStripMenuItem Item(string t, Action a, Func<bool> on) {
        ToolStripMenuItem m = new ToolStripMenuItem(t, null, delegate { Safe("menu", a); });
        if (on != null)
            ticks.Add(new KeyValuePair<ToolStripMenuItem, Func<bool>>(m, on));
        return m;
    }
    void LifeMenu() {
        mLevel = new ToolStripMenuItem("Level 1");
        mLevel.Enabled = false;
        menu.Items.Add(mLevel);
        ToolStripMenuItem p = new ToolStripMenuItem("Play");
        p.DropDownItems.AddRange(
            new ToolStripItem[] { Item("Fetch the ball", StartBall, null), Item("Rock paper scissors", StartRps, null),
                                  Item("Hide and seek", StartSeek, null),
                                  Item("Go for a swim in my wallpaper", delegate { GoSwim(true); }, null),
                                  Item("Feed me your notes...", PickFile, null),
                                  Item("Explain highlighted text" + (explainKey == "" ? "" : " (" + explainKey + ")"), delegate {
                                      Say(explainKey == "" ? "Every shortcut I tried is taken, sorry."
                                                           : "Highlight any text, then press " + explainKey + ".",
                                          true);
                                  }, null), Item("Give me a hint for the wallpaper game", delegate {
                                      AskHint(false);
                                  }, null), Item("Make an entrance", delegate {
                                      if (doing != "")
                                          EndPlay("");
                                      if (front != null)
                                          Enter(front, false, "");
                                  }, null) });
        menu.Items.Add(p);
        ToolStripMenuItem q = new ToolStripMenuItem("Quiz me");
        foreach (string[] t in new string[][] { new string[] { "A mix of networking", "network" },
                                                new string[] { "Subnetting", "subnet" }, new string[] { "Ports", " port" },
                                                new string[] { "Layers and protocols", "osi" },
                                                new string[] { "Switching and routing", "cisco" },
                                                new string[] { "Security", "security" } }) {
            string v = t[1];
            q.DropDownItems.Add(Item(t[0], delegate { StartQuiz(v); }, null));
        }
        q.DropDownItems.Add(Item("My notes", delegate { StartQuiz("my notes"); }, null));
        q.DropDownItems.Add(Item("Something else...", AskTopic, null));
        menu.Items.Add(q);
        ToolStripMenuItem f = new ToolStripMenuItem("Focus with me");
        foreach (int n in new int[] { 15, 25, 50 }) {
            int v = n;
            f.DropDownItems.Add(Item(n + " minutes", delegate { StartFocus(v); }, null));
        }
        f.DropDownItems.Add(Item("Stop focusing", delegate { LifeCommand("stop focus"); }, null));
        f.DropDownItems.Add(new ToolStripSeparator());
        f.DropDownItems.Add(Item("Stop me when I get distracted",
                                 delegate {
                                     L.Guard = !L.Guard;
                                     L.Save();
                                 },
                                 delegate { return L.Guard; }));
        menu.Items.Add(f);
        mOut = new ToolStripMenuItem("Outfit");
        menu.Items.Add(mOut);
        mReact = new ToolStripMenuItem("Reacts to");
        mReact.DropDownItems.AddRange(new ToolStripItem[] { Item("Weather, seasons and late nights",
                                                                 delegate {
                                                                     L.Weather = !L.Weather;
                                                                     L.Save();
                                                                 },
                                                                 delegate { return L.Weather; }),
                                                            Item("New windows and tabs",
                                                                 delegate {
                                                                     L.Doors = !L.Doors;
                                                                     L.Save();
                                                                 },
                                                                 delegate { return L.Doors; }),
                                                            Item("Games on the wallpaper",
                                                                 delegate {
                                                                     L.Games = !L.Games;
                                                                     L.Save();
                                                                 },
                                                                 delegate { return L.Games; }),
                                                            Item("A slow laptop",
                                                                 delegate {
                                                                     L.Slow = !L.Slow;
                                                                     L.Save();
                                                                 },
                                                                 delegate { return L.Slow; }),
                                                            Item("New devices on my Wi-Fi",
                                                                 delegate {
                                                                     L.Wifi = !L.Wifi;
                                                                     L.Save();
                                                                 },
                                                                 delegate { return L.Wifi; }),
                                                            Item("The start of my day",
                                                                 delegate {
                                                                     L.Morning = !L.Morning;
                                                                     L.Save();
                                                                 },
                                                                 delegate { return L.Morning; }),
                                                            Item("An empty desktop (goes swimming)",
                                                                 delegate {
                                                                     L.Swim = !L.Swim;
                                                                     L.Save();
                                                                 },
                                                                 delegate { return L.Swim; }) });
        menu.Items.Add(mReact);
        menu.Items.Add(new ToolStripSeparator());
    }
    void LifeMarks() {
        mLevel.Text = Status;
        foreach (KeyValuePair<ToolStripMenuItem, Func<bool>> t in ticks)
            t.Key.Checked = t.Value();
        mOut.DropDownItems.Clear();
        int l = L.Level;
        string[] id = { "auto", "none", "santa", "beanie", "night", "party", "cowboy", "crown" },
                 nm = { "Pick for me", "No hat", "Santa hat", "Beanie", "Nightcap", "Party hat", "Cowboy hat", "Crown" };
        int[] at = { 0, 0, 0, 0, 0, 2, 6, 8 };
        for (int i = 0; i < id.Length; i++) {
            string h = id[i];
            ToolStripMenuItem m = new ToolStripMenuItem(l >= at[i] ? nm[i] : nm[i] + " (level " + at[i] + ")", null, delegate {
                L.Hat = h;
                L.Save();
            });
            m.Enabled = l >= at[i];
            m.Checked = L.Hat == h;
            mOut.DropDownItems.Add(m);
        }
        mOut.DropDownItems.Add(new ToolStripSeparator());
        Extra("Sunglasses", 3, L.Shades, delegate { L.Shades = !L.Shades; });
        Extra("Skateboard", 4, L.Board, delegate { L.Board = !L.Board; });
        Extra("Pet duck", 5, L.Pet, delegate { L.Pet = !L.Pet; });
        Extra("Jetpack", 7, L.Jet, delegate { L.Jet = !L.Jet; });
    }
    void Extra(string n, int lv, bool on, Action a) {
        bool ok = L.Level >= lv;
        ToolStripMenuItem m = new ToolStripMenuItem(ok ? n : n + " (level " + lv + ")", null, delegate {
            a();
            L.Save();
        });
        m.Enabled = ok;
        m.Checked = ok && on;
        mOut.DropDownItems.Add(m);
    }
    void AskTopic() {
        using (Form f = Dialog("Quiz me", 380, 128)) {
            Lab(f, "What should I quiz you on?", 16, 14, 340, 24);
            TextBox t = new TextBox();
            t.MaxLength = 80;
            t.SetBounds((int)(16 * dpi), (int)(42 * dpi), (int)(348 * dpi), (int)(28 * dpi));
            f.Controls.Add(t);
            Button b = new Button();
            b.Text = "Start";
            b.DialogResult = DialogResult.OK;
            b.SetBounds((int)(274 * dpi), (int)(84 * dpi), (int)(90 * dpi), (int)(30 * dpi));
            f.Controls.Add(b);
            f.AcceptButton = b;
            f.ActiveControl = t;
            if (f.ShowDialog() == DialogResult.OK && t.Text.Trim() != "")
                StartQuiz(t.Text.Trim());
        }
    }
}
}
