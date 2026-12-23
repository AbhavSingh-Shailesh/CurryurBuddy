// Knows what is on the laptop: every app Windows lists (Store apps too), and your own folders and files.
// Only names are kept, only in memory, and they are never sent anywhere.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Curry {
class Hit {
    public string Name = "", Target = "", Kind = "";
    public double Score;
}
class Finder {
    class Item {
        public string Name, Target;
        public long Time;
        public bool Dir;
    }
    volatile List<Item> apps = new List<Item>(), files = new List<Item>();
    public volatile bool Ready;
    public int Files {
        get { return files.Count; }
    }
    DateTime scanned = DateTime.MinValue;
    int busy;
    static readonly string[,] Sites = {
        { "youtube", "https://www.youtube.com" },       { "gmail", "https://mail.google.com" },
        { "google", "https://www.google.com" },         { "github", "https://github.com" },
        { "linkedin", "https://www.linkedin.com" },     { "claude", "https://claude.ai" },
        { "chatgpt", "https://chatgpt.com" },           { "netflix", "https://www.netflix.com" },
        { "reddit", "https://www.reddit.com" },         { "spotify", "https://open.spotify.com" },
        { "instagram", "https://www.instagram.com" },   { "tiktok", "https://www.tiktok.com" },
        { "amazon", "https://www.amazon.com" },         { "google docs", "https://docs.google.com" },
        { "google drive", "https://drive.google.com" }, { "notion", "https://www.notion.so" }
    };
    static readonly string[,] Also = {
        { "vs code", "visual studio code" }, { "code", "visual studio code" },    { "teams", "microsoft teams" },
        { "edge", "microsoft edge" },        { "chrome", "google chrome" },       { "files", "file explorer" },
        { "explorer", "file explorer" },     { "photoshop", "adobe photoshop" },  { "calc", "calculator" },
        { "command prompt", "cmd" },         { "roblox studio", "robloxstudio" }, { "snip", "snipping tool" }
    };
    static readonly string[] Plain = { "notepad",      "notepad.exe",   "calculator",    "calc.exe",   "paint",
                                       "mspaint.exe",  "file explorer", "explorer.exe",  "settings",   "ms-settings:",
                                       "task manager", "taskmgr.exe",   "control panel", "control.exe" };

    public void Start() {
        Thread t = new Thread(delegate() {
            try {
                Apps();
            } catch (Exception e) {
                Log.Write("Apps: " + e.Message);
            }
            Ready = true;
            Thread.Sleep(20000);
            Walk();
        });
        t.SetApartmentState(ApartmentState.STA);
        t.IsBackground = true;
        t.Priority = ThreadPriority.BelowNormal;
        t.Start();
    }
    public string[] AppNames() {
        List<string> r = new List<string>();
        foreach (Item a in apps) {
            string n = Words(a.Name);
            if (n.Length > 2 && n.Split(' ').Length <= 4 && !Junk(n) && !r.Contains(n))
                r.Add(n);
            if (n.StartsWith("microsoft ") && !r.Contains(n.Substring(10)))
                r.Add(n.Substring(10));
            if (r.Count > 160)
                break;
        }
        return r.ToArray();
    }
    static object Call(object o, string n, BindingFlags f, params object[] a) {
        return o.GetType().InvokeMember(n, f, null, o, a);
    }
    static bool Junk(string n) {
        return Regex.IsMatch(n, @"\b(uninstall|readme|release notes|license|documentation|website|manual)\b");
    }
    void Apps() {
        List<Item> l = new List<Item>();
        int store = 0;
        try {
            object sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")),
                   dir = Call(sh, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder"),
                   items = Call(dir, "Items", BindingFlags.InvokeMethod);
            int n = Convert.ToInt32(Call(items, "Count", BindingFlags.GetProperty));
            for (int i = 0; i < n; i++)
                try {
                    object it = Call(items, "Item", BindingFlags.InvokeMethod, i);
                    string name = (string)Call(it, "Name", BindingFlags.GetProperty),
                           id = (string)Call(it, "Path", BindingFlags.GetProperty);
                    if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(id) && !id.StartsWith("http")) {
                        Add(l, name, "shell:AppsFolder\\" + id, false, 0);
                        store++;
                    }
                } catch {}
        } catch (Exception e) {
            Log.Write("App list: " + (e.InnerException ?? e).Message);
        }
        if (store < 5)
            try {
                System.Diagnostics.ProcessStartInfo pi = new System.Diagnostics.ProcessStartInfo(
                    "powershell", "-NoProfile -NonInteractive -Command \"[Console]::OutputEncoding=[Text.Encoding]::UTF8; " +
                                      "Get-StartApps | ForEach-Object { $_.Name + [char]9 + $_.AppID }\"");
                pi.UseShellExecute = false;
                pi.CreateNoWindow = true;
                pi.RedirectStandardOutput = true;
                pi.StandardOutputEncoding = Encoding.UTF8;
                using (System.Diagnostics.Process p =
                           System.Diagnostics.Process.Start(pi)) foreach (string x in p.StandardOutput.ReadToEnd().Split('\n')) {
                    string[] c = x.Trim().Split('\t');
                    if (c.Length == 2 && c[1] != "" && !c[1].StartsWith("http")) {
                        Add(l, c[0], "shell:AppsFolder\\" + c[1], false, 0);
                        store++;
                    }
                }
            } catch (Exception e) {
                Log.Write("App list 2: " + e.Message);
            }
        foreach (Environment.SpecialFolder sf in new Environment.SpecialFolder[] {
                     Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms,
                     Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory
                 })
            try {
                bool desk =
                    sf == Environment.SpecialFolder.DesktopDirectory || sf == Environment.SpecialFolder.CommonDesktopDirectory;
                foreach (string p in new string[] { "*.lnk", "*.url" })
                    foreach (string f in Directory.GetFiles(Environment.GetFolderPath(sf), p,
                                                            desk ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories)) {
                        string n = Path.GetFileNameWithoutExtension(f);
                        if (!l.Exists(delegate(Item x) { return x.Name == n; }))
                            Add(l, n, f, false, 0);
                    }
            } catch {}
        if (l.Count > 0)
            apps = l;
        Log.Write("Knows " + l.Count + " apps (" + store + " from Windows' own list)");
    }
    static void Add(List<Item> l, string n, string t, bool dir, long time) {
        Item i = new Item();
        i.Name = n;
        i.Target = t;
        i.Dir = dir;
        i.Time = time;
        l.Add(i);
    }
    static List<string> Roots() {
        List<string> r = new List<string>();
        string u = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (string s in new string[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                                            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                                            Path.Combine(u, "Downloads"),
                                            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                                            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
                                            Path.Combine(u, "Videos"), Path.Combine(u, "OneDrive") })
            if (s != "" && Directory.Exists(s) && !r.Contains(s))
                r.Add(s);
        return r;
    }
    void Walk() {
        if (Interlocked.Exchange(ref busy, 1) == 1)
            return;
        try {
            List<Item> l = new List<Item>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Queue<KeyValuePair<string, int>> q = new Queue<KeyValuePair<string, int>>();
            foreach (string r in Roots()) {
                q.Enqueue(new KeyValuePair<string, int>(r, 0));
                Add(l, Path.GetFileName(r), r, true, 0);
            }
            int c = 0;
            while (q.Count > 0 && l.Count < 60000) {
                KeyValuePair<string, int> d = q.Dequeue();
                if (!seen.Add(d.Key))
                    continue;
                try {
                    foreach (FileSystemInfo f in new DirectoryInfo(d.Key).EnumerateFileSystemInfos()) {
                        if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0 || f.Name.StartsWith(".") ||
                            f.Name.StartsWith("~$"))
                            continue;
                        bool dir = (f.Attributes & FileAttributes.Directory) != 0;
                        if (dir &&
                            Regex.IsMatch(f.Name, @"^(node_modules|__pycache__|venv|site-packages|bin|obj|dist|build|packages)$",
                                          RegexOptions.IgnoreCase))
                            continue;
                        Add(l, f.Name, f.FullName, dir, f.LastWriteTimeUtc.Ticks);
                        if (dir && d.Value < 8 && (f.Attributes & FileAttributes.ReparsePoint) == 0)
                            q.Enqueue(new KeyValuePair<string, int>(f.FullName, d.Value + 1));
                    }
                } catch {}
                if (++c % 25 == 0)
                    Thread.Sleep(5);
            }
            files = l;
            scanned = DateTime.Now;
            Log.Write("Knows " + l.Count + " files and folders");
        } catch (Exception e) {
            Log.Write("Files: " + e.Message);
        } finally {
            busy = 0;
        }
    }

    // ---------- matching ----------
    public static string Words(string s) {
        s = Regex.Replace(s, "(?<=[a-z])(?=[A-Z])", " ").ToLowerInvariant().Replace("&", " and ").Replace("'", "");
        return Regex.Replace(Regex.Replace(s, @"[^\p{L}\p{Nd}+#]+", " "), " +", " ").Trim();
    }
    static double Same(string a, string b) {
        int n = a.Length, m = b.Length;
        if (n == 0 || m == 0)
            return 0;
        if (Math.Abs(n - m) > Math.Max(n, m) * .35)
            return 0;
        int[] p = new int[m + 1], c = new int[m + 1];
        for (int j = 0; j <= m; j++)
            p[j] = j;
        for (int i = 1; i <= n; i++) {
            c[0] = i;
            for (int j = 1; j <= m; j++)
                c[j] = Math.Min(Math.Min(c[j - 1], p[j]) + 1, p[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            int[] t = p;
            p = c;
            c = t;
        }
        return 1 - p[m] / (double)Math.Max(n, m);
    }
    public static double Score(string q, string n) {
        if (q == n)
            return 100;
        string qs = q.Replace(" ", ""), ns = n.Replace(" ", "");
        if (qs == ns)
            return 98;
        string[] a = q.Split(' '), b = n.Split(' ');
        int extra = Math.Max(0, b.Length - a.Length);
        double cost = Math.Min(18, extra * 3);
        if (n.StartsWith(q + " "))
            return 91 - cost;
        int whole = 0, pre = 0, near = 0;
        foreach (string w in a) {
            double best = 0;
            foreach (string v in b) {
                double s = v == w                                                             ? 3
                           : w.Length > 2 && v.StartsWith(w)                                  ? 2
                           : w.Length > 3 && v.Length > 3 && v[0] == w[0] && Same(w, v) >= .7 ? 1
                                                                                              : 0;
                if (s > best)
                    best = s;
            }
            if (best == 3)
                whole++;
            if (best >= 2)
                pre++;
            if (best >= 1)
                near++;
        }
        if (whole == a.Length)
            return 85 - cost;
        if (pre == a.Length)
            return 76 - cost;
        double sim = qs.Length > 3 ? Same(qs, ns) : 0, r = sim >= .72 ? sim * 84 : 0;
        if (near == a.Length)
            r = Math.Max(r, 68 - cost);
        if (n.Length > 4 && (" " + q + " ").Contains(" " + n + " "))
            r = Math.Max(r, 66);
        return r;
    }
    static readonly string[,] Types = { { "pdf", ".pdf" },
                                        { "spreadsheet", ".xlsx.xls.csv" },
                                        { "excel", ".xlsx.xls.csv" },
                                        { "presentation", ".pptx.ppt" },
                                        { "powerpoint", ".pptx.ppt" },
                                        { "slides", ".pptx.ppt" },
                                        { "picture", ".png.jpg.jpeg.heic.webp" },
                                        { "photo", ".png.jpg.jpeg.heic.webp" },
                                        { "image", ".png.jpg.jpeg.heic.webp" },
                                        { "video", ".mp4.mov.mkv" },
                                        { "song", ".mp3.wav.m4a" } };
    // Programs and scripts found among your files are shown, not run, in case he heard the wrong name.
    public static bool Runs(string f) {
        return Regex.IsMatch(
            f,
            @"\.(exe|msi|msix|appx|bat|cmd|com|scr|ps1|vbs|vbe|js|jse|wsf|hta|reg|jar|py|pyw|sh|lnk|url|cpl|gadget|application)$",
            RegexOptions.IgnoreCase);
    }
    public Hit Find(string said) {
        string q = Words(said);
        bool dir = Regex.IsMatch(q, @"\bfolder\b"), file = !dir && Regex.IsMatch(q, @"\b(file|document|doc)\b");
        string types = "";
        for (int i = 0; i < Types.GetLength(0); i++)
            if (Regex.IsMatch(q, @"\b" + Types[i, 0] + "s?$") && q.Contains(" ") &&
                !Regex.IsMatch(q, "^(microsoft|my|the) " + Types[i, 0] + "$")) {
                types += Types[i, 1];
                q = Regex.Replace(q, " " + Types[i, 0] + "s?$", "");
            }
        q = Regex.Replace(q, @"^((up|the|my|a|an|file|folder|app|document|called|named) )+", "");
        q = Regex.Replace(q, @"( (app|application|program|website|site|file|folder|document|doc|for me|please|again))+$", "");
        if (q.Length < 2)
            return null;
        Hit best = new Hit();
        string q2 = "";
        for (int i = 0; i < Also.GetLength(0); i++)
            if (Also[i, 0] == q)
                q2 = Also[i, 1];
        if (!dir && !file && types == "") {
            foreach (Item a in apps) {
                string n = Words(a.Name);
                if (Junk(n) && !Junk(q))
                    continue;
                double s = Math.Max(Score(q, n), q2 == "" ? 0 : Score(q2, n));
                if (n.StartsWith("microsoft "))
                    s = Math.Max(s, Score(q, n.Substring(10)) - 1);
                if (s > best.Score)
                    Take(best, a.Name, a.Target, "app", s);
            }
            for (int i = 0; i + 1 < Plain.Length; i += 2) {
                double s = Score(q2 == "" ? q : q2, Plain[i]) - 2;
                if (s >= 90 && s > best.Score)
                    Take(best, Plain[i], Plain[i + 1], "app", s);
            }
            for (int i = 0; i < Sites.GetLength(0); i++) {
                double s = Score(q, Sites[i, 0]) - 3;
                if (s >= 60 && s > best.Score)
                    Take(best, Sites[i, 0], Sites[i, 1], "site", s);
            }
            if (best.Score >= 82)
                return best;
        }
        if (files.Count == 0)
            Walk();
        long now = DateTime.UtcNow.Ticks;
        Hit f = new Hit();
        foreach (Item a in files) {
            if (dir && !a.Dir)
                continue;
            if ((file || types != "") && a.Dir)
                continue;
            string ext = "";
            try {
                ext = Path.GetExtension(a.Name).ToLowerInvariant();
            } catch {}
            if (types != "" && (ext == "" || (types + ".").IndexOf(ext + ".", StringComparison.Ordinal) < 0))
                continue;
            string n = Words(a.Dir || ext == "" || ext.Length > 6 ? a.Name : a.Name.Substring(0, a.Name.Length - ext.Length));
            if (n == "")
                continue;
            double s = Score(q, n);
            if (s < 50)
                continue;
            double days = (now - a.Time) / 864e9;
            s += a.Dir && !file ? 1.5 : 0;
            if (a.Time > 0)
                s += 3 / (1 + Math.Max(0, days) / 20);
            if (Runs(a.Name))
                s -= 4;
            if (s > f.Score)
                Take(f, a.Name, a.Target, a.Dir ? "folder" : Runs(a.Name) ? "show" : "file", s);
        }
        if ((DateTime.Now - scanned).TotalMinutes > 10) {
            Thread t = new Thread(delegate() {
                try {
                    Apps();
                } catch {}
                Walk();
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Priority = ThreadPriority.BelowNormal;
            t.Start();
        }
        if (f.Score > best.Score + (best.Score >= 70 ? 12 : 0))
            best = f;
        return best.Score >= 55 ? best : null;
    }
    static void Take(Hit h, string n, string t, string k, double s) {
        h.Name = n;
        h.Target = t;
        h.Kind = k;
        h.Score = s;
    }
}
}
