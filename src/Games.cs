// The games on the wallpaper: he watches, comments and gives hints. And two-finger scrolling for the lists there.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Curry {
class Play {
    public string Game = "", Ans = "", Tip = "";
    public bool Open;
    public List<string> G = new List<string>();
    public int Score, Best, Over;
    public bool Won {
        get { return G.Count > 0 && G[G.Count - 1] == Ans; }
    }
    public bool Done {
        get { return Won || G.Count > 5; }
    }
}

partial class App {
    Play lastPlay;
    string hintFor = "", want = "";
    int hints;
    bool greeted;
    volatile bool playing, fetch;
    readonly List<int> shown = new List<int>();
    string told = "";
    static Play ReadPlay(IDictionary d) {
        if (d == null)
            return null;
        Play p = new Play { Game = V(d, "game") as string ?? "",
                            Ans = V(d, "ans") as string ?? "",
                            Tip = V(d, "tip") as string ?? "",
                            Open = V(d, "open") is bool && (bool)V(d, "open"),
                            Score = I(V(d, "score")),
                            Best = I(V(d, "best")),
                            Over = I(V(d, "over")) };
        object[] g = V(d, "g") as object[];
        if (g != null)
            foreach (object o in g) {
                string w = o as string;
                if (w != null && w.Length == 5)
                    p.G.Add(w);
            }
        return p;
    }

    // ---------- comments ----------
    void Games(Home h) {
        Play p = h.Play, o = lastPlay;
        lastPlay = p;
        playing = p != null && p.Open;
        if (p != null && p.Open && p.Game == "word" && p.Ans.Length == 5 && !p.Done && clueFor != p.Ans && brain.Ready)
            GetClue(p.Ans, null);
        if (want != "" && p != null) {
            string w = want;
            want = "";
            Hint(p, w == "answer");
            return;
        }
        if (p == null || o == null || !L.Games)
            return;
        if (doing != "" || Focusing || hidden || inTank || leaving || mic != null || B.Held || B.Mode != "" ||
            chat != null && chat.Visible)
            return;
        if (p.Open && !o.Open && !greeted) {
            greeted = true;
            Say(B.Pick("Game time! Ask me for a hint if you get stuck.", "Ooh, are we playing? I can give hints."), false);
            return;
        }
        if (p.Game != o.Game)
            return;
        if (p.Game == "word" && p.Ans == o.Ans && p.G.Count > o.G.Count) {
            string g = p.G[p.G.Count - 1], up = p.Ans.ToUpperInvariant();
            if (p.Won) {
                B.Do(B.Pick("cheer", "tada", "clap"));
                Say(p.G.Count == 1   ? "First try?! Who told you?"
                    : p.G.Count == 2 ? "Two guesses! Show-off."
                    : p.G.Count == 6 ? "Last guess! My circuits can't take that."
                                     : B.Pick(up + "! Nice one.", "Got it in " + p.G.Count + ". Smart human."),
                    false);
                return;
            }
            if (p.G.Count > 5) {
                B.Do("facepalm");
                Say("It was " + up + ". " +
                        B.Pick("We don't have to tell anyone.", "I was about to say that.", "Rude word, honestly."),
                    false);
                return;
            }
            if (S.Chatty == 0 || !B.Chance(S.Chatty == 2 ? .9f : .5f))
                return;
            int[] m = Marks(g, p.Ans);
            int hit = 0, near = 0;
            foreach (int v in m) {
                if (v == 2)
                    hit++;
                if (v == 1)
                    near++;
            }
            string again = "";
            for (int i = 0; i < 5; i++)
                if (p.Ans.IndexOf(g[i]) < 0)
                    for (int k = 0; k < p.G.Count - 1; k++)
                        if (p.G[k].IndexOf(g[i]) >= 0)
                            again = g.Substring(i, 1).ToUpperInvariant();
            if (hit >= 4)
                Say(B.Pick("One letter. ONE letter.", "So close it hurts."), false);
            else if (again != "")
                Say(B.Pick("You already tried " + again + ". It's still not in there.", again + " again? Bold."), false);
            else if (hit + near == 0)
                Say(B.Pick("Zero letters. That's kind of impressive.", "Well, now we know what it isn't."), false);
            else if (hit >= 2)
                Say(B.Pick("Ooh, warm.", "Now we're talking."), false);
            else if (near >= 3)
                Say(B.Pick("Right letters, wrong seats.", "Shuffle those around."), false);
            else if (p.G.Count == 5)
                Say("Last guess. No pressure. Want a hint?", false);
            return;
        }
        if (p.Game == "snake" && p.Over != 0 && o.Over == 0) {
            B.Do(p.Score > 0 && p.Score >= p.Best ? "cheer" : B.Pick("facepalm", "laugh"));
            Say(p.Score == 0        ? "Zero apples. The wall says hi."
                : p.Score >= p.Best ? "New best, " + p.Score + "! Snake royalty."
                                    : p.Score + (p.Score == 1 ? " apple" : " apples") + ". " +
                                          B.Pick("You bit yourself, didn't you?", "Your best is " + p.Best + ". Again?",
                                                 "That wall came out of nowhere."),
                false);
            return;
        }
        if (p.Game == "mines" && p.Over != o.Over && p.Over != 0) {
            B.Do(p.Over > 0 ? "cheer" : "faint");
            Say(p.Over > 0 ? B.Pick("Network clean! Hire this human.", "Not one infection. Future security pro.")
                           : B.Pick("Boom. That one was a phishing link.", "And that's how ransomware gets in.",
                                    "We'll restore from backup."),
                false);
        }
    }
    static int[] Marks(string w, string a) {
        int[] m = new int[5];
        char[] l = a.ToCharArray();
        for (int i = 0; i < 5; i++)
            if (w[i] == a[i]) {
                m[i] = 2;
                l[i] = ' ';
            }
        for (int i = 0; i < 5; i++)
            if (m[i] == 0) {
                int k = Array.IndexOf(l, w[i]);
                if (k >= 0) {
                    m[i] = 1;
                    l[k] = ' ';
                }
            }
        return m;
    }

    // ---------- hints ----------
    // A few words for his brain, so he knows what is on the wallpaper. Never the answer.
    string GameNow() {
        Play p = lastPlay;
        if (p == null || !Connected || !p.Open && front != null)
            return "";
        string n = p.Game == "word"    ? "a Wordle-style word game"
                   : p.Game == "snake" ? "Snake"
                                       : "Malware hunt, which is like Minesweeper";
        return ". " + (p.Open ? "They are playing " : "There is also ") + n + " on their wallpaper" +
               (p.Game == "word" && p.G.Count > 0
                    ? (p.Done ? ", which is finished" : ", guesses so far: " + string.Join(", ", p.G.ToArray()))
                    : "") +
               ". You don't know the answer; use hint for help with it";
    }
    // The first clue is written as soon as the game opens, so it is there the moment they ask.
    string clueFor = "", clue = "";
    bool clueBusy;
    readonly List<Action<string>> clueWait = new List<Action<string>>();
    void GetClue(string a, Action<string> done) {
        if (clueFor == a && !clueBusy && clue != "") {
            if (done != null)
                done(clue);
            return;
        }
        if (done != null)
            clueWait.Add(done);
        if (clueFor == a && clueBusy)
            return;
        clueFor = a;
        clue = "";
        clueBusy = true;
        brain.Clue(a, delegate(string c) {
            Ui(delegate {
                if (clueFor != a)
                    return;
                clue = c;
                clueBusy = false;
                List<Action<string>> l = new List<Action<string>>(clueWait);
                clueWait.Clear();
                foreach (Action<string> x in l)
                    x(c);
            });
        });
    }
    bool HintCommand(string s) {
        if (doing == "quiz" || front != null && front.Title.ToLowerInvariant().Contains("wordle"))
            return false;
        bool named = Regex.IsMatch(s, @"\b(wordle|word game|malware hunt|minesweeper|snake)\b"),
             answer = Regex.IsMatch(
                 s, @"^(ok |okay |just )*(tell me|give me|reveal|show me|what'?s|what is)( me)? (the )?(word|answer|solution)( " +
                        @"to| for| of)?( the| my| this)?( wordle| word| word game| game)?( today)?$");
        bool ask =
            Regex.IsMatch(s, @"^(give me |get me |i need |i want |can i (get|have) |do you have |got )?(a |an |another " +
                                 @"|one more |any |the |some |next )?(little |small )?(hint|clue)s?( .*)?$|^i'?m stuck$") ||
            named && Regex.IsMatch(s, @"\b(hints?|clues?|help|stuck|solve|figure|guess|letters?|can'?t)\b");
        if (named && Regex.IsMatch(s, @"\banswer\b"))
            answer = true;
        if (!ask && !answer)
            return false;
        if (!named && (lastPlay == null || !Connected))
            return false;
        AskHint(answer);
        return true;
    }
    void AskHint(bool answer) {
        B.Mode = "";
        if (!Connected) {
            B.Do("shrug");
            Say("I can't see your wallpaper right now, so I can't see the game.", true);
            return;
        }
        want = answer ? "answer" : "hint";
        fetch = true;
        ring.Set();
        Once(4, delegate {
            if (want == "")
                return;
            want = "";
            B.Do("shrug");
            Say("I can't see the game. Open it on your wallpaper and ask me again.", true);
        });
    }
    void Hint(Play p, bool answer) {
        if (p.Game == "snake") {
            Say(B.Pick("Hug the walls and leave yourself a way out.", "Go up and down in long rows. Boring, but it works.",
                       "Don't chase the apple. Plan the way out first."),
                true);
            return;
        }
        if (p.Game == "mines") {
            Say(p.Over != 0   ? "That round is over. Start a new one and I'll help."
                : p.Tip != "" ? p.Tip
                              : "Click anywhere first. The first one is always safe.",
                true);
            return;
        }
        if (p.Ans.Length != 5) {
            Say("I can't read the word right now.", true);
            return;
        }
        string a = p.Ans, up = a.ToUpperInvariant();
        if (p.Done) {
            Say(p.Won ? "You already solved it. It was " + up + "." : "That one's over. It was " + up + ". Press New word.",
                true);
            return;
        }
        if (hintFor != a) {
            hintFor = a;
            hints = 0;
            shown.Clear();
            told = "";
        }
        if (answer) {
            B.Do("sneak");
            Say("Fine. It's " + up + ". I never said that.", true);
            return;
        }
        int n = hints++;
        bool[] known = new bool[5];
        HashSet<char> have = new HashSet<char>();
        foreach (string g in p.G) {
            int[] m = Marks(g, a);
            for (int i = 0; i < 5; i++) {
                if (m[i] == 2)
                    known[i] = true;
                if (m[i] > 0)
                    have.Add(g[i]);
            }
        }
        foreach (int i in shown) {
            known[i] = true;
            have.Add(a[i]);
        }
        foreach (char c in told)
            have.Add(c);
        if (n == 0 && brain.Ready) {
            B.Do("think");
            bool late = false;
            Action<string> tell = delegate(string c) {
                if (late || hintFor != a || leaving)
                    return;
                late = true;
                Say(c != "" ? "Hint: " + c : Shape(a), true);
            };
            GetClue(a, tell);
            if (!late)
                Once(3.5, delegate { tell(""); });
            return;
        }
        if (n == (brain.Ready ? 1 : 0)) {
            Say(Shape(a), true);
            return;
        }
        if (n == (brain.Ready ? 2 : 1))
            foreach (char c in a)
                if (!have.Contains(c)) {
                    told += c;
                    Say("There's " + An(c) + " in it. I won't say where.", true);
                    return;
                }
        List<int> left = new List<int>();
        for (int i = 0; i < 5; i++)
            if (!known[i])
                left.Add(i);
        if (left.Count > 1) {
            int i = left[0];
            shown.Add(i);
            string[] nth = { "first", "second", "third", "fourth", "lastPlay" };
            Say("The " + nth[i] + " letter is " + char.ToUpperInvariant(a[i]) + ".", true);
            return;
        }
        Say("One more hint and I'm playing it for you. If you give up, ask me for the answer.", true);
    }
    static string An(char c) { return ("aefhilmnorsx".IndexOf(c) >= 0 ? "an " : "a ") + char.ToUpperInvariant(c); }
    static string Shape(string a) {
        int v = 0;
        bool twice = false;
        for (int i = 0; i < 5; i++) {
            if ("aeiou".IndexOf(a[i]) >= 0)
                v++;
            if (a.IndexOf(a[i]) != i)
                twice = true;
        }
        return (v == 0   ? "No vowels in this one. Think Y."
                : v == 1 ? "It has just one vowel."
                         : "It has " + v + " vowels.") +
               (twice ? " And one letter shows up twice." : " No letter repeats.");
    }

    // ---------- scrolling on the wallpaper ----------
    // Windows does not send the scroll wheel to a wallpaper. While the mouse is over the desktop, he passes it on. Anywhere else he does not listen.
    delegate IntPtr HookProc(int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint thread);
    [DllImport("user32.dll")]
    static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")]
    static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")]
    static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string n);
    IntPtr wheelHook;
    HookProc keep;
    int wheel;
    float wheelX, wheelY;
    bool wheelTold, deskTold, padTold, failTold;
    double hookAt = -9;
    static volatile int listeners = -1;
    readonly object wheelLock = new object();
    readonly AutoResetEvent wheelGo = new AutoResetEvent(false);
    static bool OnDesk(Point p) {
        IntPtr h = WindowFromPoint(p);
        if (h == IntPtr.Zero)
            return false;
        h = GetAncestor(h, 2);
        StringBuilder c = new StringBuilder(64);
        N.GetClassName(h, c, 64);
        string s = c.ToString();
        return s == "Progman" || s == "WorkerW";
    }
    void WheelStart() {
        Thread t = new Thread(WheelWatch);
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        Thread p = new Thread(WheelSend);
        p.IsBackground = true;
        p.Start();
    }
    void WheelWatch() {
        try {
            keep = Wheel;
            Touchpad tp = null;
            try {
                tp = new Touchpad();
                tp.Rolled = delegate(int d) {
                    if (Now - hookAt < 1)
                        return;
                    Rolled(Cursor.Position, Reverse ? -d : d);
                };
            } catch (Exception e) {
                Log.Write("Touchpad: " + e.Message);
            }
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 150;
            t.Tick += delegate {
                try {
                    bool on = Connected && L.Scroll && !leaving && OnDesk(Cursor.Position);
                    if (on && !deskTold) {
                        deskTold = true;
                        Log.Write("Scrolling: mouse is over the desktop, " + Touchpad.Count() + " precision touchpad(s), " +
                                  listeners + " wallpaper(s) listening");
                    }
                    if (tp != null && !tp.Listen(on) && !padTold) {
                        padTold = true;
                        Log.Write("Scrolling: can't listen to the touchpad, " + Marshal.GetLastWin32Error());
                    }
                    if (on && wheelHook == IntPtr.Zero) {
                        wheelHook = SetWindowsHookEx(14, keep, GetModuleHandle(null), 0);
                        if (wheelHook == IntPtr.Zero && !wheelTold) {
                            wheelTold = true;
                            Log.Write("Can't pass on scrolling: " + Marshal.GetLastWin32Error());
                        }
                    } else if (!on && wheelHook != IntPtr.Zero) {
                        UnhookWindowsHookEx(wheelHook);
                        wheelHook = IntPtr.Zero;
                    }
                } catch {}
            };
            t.Start();
            Application.Run();
        } catch (Exception e) {
            Log.Write("Scrolling: " + e.Message);
        }
    }
    IntPtr Wheel(int n, IntPtr w, IntPtr l) {
        try {
            if (n >= 0 && w.ToInt64() == 0x20A) {
                Point p = new Point(Marshal.ReadInt32(l, 0), Marshal.ReadInt32(l, 4));
                hookAt = Now;
                Rolled(p, (short)(Marshal.ReadInt32(l, 8) >> 16));
            }
        } catch {}
        return CallNextHookEx(wheelHook, n, w, l);
    }
    // Your own choice in Windows' touchpad settings: does moving your fingers down scroll up (the normal setting) or down?
    static bool Reverse {
        get {
            try {
                object v = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad", "ScrollDirection", -1);
                return v is int && (int)v == 0;
            } catch {
                return false;
            }
        }
    }
    void Rolled(Point p, int d) {
        Rectangle s = Screen.PrimaryScreen.Bounds;
        if (!s.Contains(p) || !OnDesk(p))
            return;
        lock (wheelLock) {
            wheel += d;
            wheelX = (p.X - s.X) / (float)s.Width;
            wheelY = (p.Y - s.Y) / (float)s.Height;
        }
        wheelGo.Set();
    }
    void WheelSend() {
        System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
        while (true) {
            wheelGo.WaitOne();
            int d;
            float x, y;
            lock (wheelLock) {
                d = wheel;
                wheel = 0;
                x = wheelX;
                y = wheelY;
            }
            if (d == 0)
                continue;
            if (!wheelTold) {
                wheelTold = true;
                Log.Write("Passing on scrolling to the wallpaper");
            }
            try {
                Web("/api/wheel",
                    "{\"x\":" + x.ToString("0.0000", c) + ",\"y\":" + y.ToString("0.0000", c) + ",\"d\":" + d + "}");
            } catch (Exception e) {
                if (!failTold) {
                    failTold = true;
                    Log.Write("Scrolling: the wallpaper did not take it, " + e.Message);
                }
            }
        }
    }
}
}
