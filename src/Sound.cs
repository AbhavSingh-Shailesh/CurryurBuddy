// Notices when music or a video is playing. It only reads how loud each program is, the same numbers the Windows volume mixer shows.
// It never records or saves any sound.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

namespace Curry {
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevices {
    [PreserveSig]
    int EnumAudioEndpoints(int flow, int mask, out IntPtr list);
    [PreserveSig]
    int GetDefaultAudioEndpoint(int flow, int role, out IDevice d);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDevice {
    [PreserveSig]
    int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}
[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISessions {
    [PreserveSig]
    int GetAudioSessionControl(IntPtr g, int f, out IntPtr c);
    [PreserveSig]
    int GetSimpleAudioVolume(IntPtr g, int f, out IntPtr v);
    [PreserveSig]
    int GetSessionEnumerator(out ISessionList l);
}
[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISessionList {
    [PreserveSig]
    int GetCount(out int n);
    [PreserveSig]
    int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s);
}
[ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISession {
    [PreserveSig]
    int GetState(out int s);
    [PreserveSig]
    int GetDisplayName(out IntPtr p);
    [PreserveSig]
    int SetDisplayName(IntPtr p, IntPtr g);
    [PreserveSig]
    int GetIconPath(out IntPtr p);
    [PreserveSig]
    int SetIconPath(IntPtr p, IntPtr g);
    [PreserveSig]
    int GetGroupingParam(out Guid g);
    [PreserveSig]
    int SetGroupingParam(IntPtr a, IntPtr b);
    [PreserveSig]
    int RegisterAudioSessionNotification(IntPtr p);
    [PreserveSig]
    int UnregisterAudioSessionNotification(IntPtr p);
    [PreserveSig]
    int GetSessionIdentifier(out IntPtr p);
    [PreserveSig]
    int GetSessionInstanceIdentifier(out IntPtr p);
    [PreserveSig]
    int GetProcessId(out uint pid);
}
[ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMeter {
    [PreserveSig]
    int GetPeakValue(out float v);
}

[ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IVolume {
    [PreserveSig]
    int SetMasterVolume(float v, ref Guid g);
    [PreserveSig]
    int GetMasterVolume(out float v);
}

class Sound {
    class Src {
        public string Proc;
        public IMeter M;
        public object O;
        public float Vol = -1;
    }
    // While you talk to him, whatever is playing gets quieter so he can hear you. The old volume is written down first, so it always comes back, even after a crash.
    public volatile bool Quieter;
    bool ducked;
    DateTime duckAt;
    static string Note {
        get { return System.IO.Path.Combine(Settings.Dir, "curry-volume.txt"); }
    }
    void Duck(List<Src> l, bool down) {
        Guid g = Guid.Empty;
        ducked = down;
        if (down) {
            duckAt = DateTime.Now;
            List<string> n = new List<string>();
            foreach (Src s in l) {
                float v;
                s.Vol = -1;
                if (((IVolume)s.O).GetMasterVolume(out v) == 0 && v > .05f) {
                    s.Vol = v;
                    n.Add(s.Proc + "|" + v.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
            }
            System.IO.File.WriteAllLines(Note, n.ToArray());
            foreach (Src s in l)
                if (s.Vol > 0)
                    ((IVolume)s.O).SetMasterVolume(s.Vol * .15f, ref g);
        } else {
            foreach (Src s in l)
                if (s.Vol > 0) {
                    ((IVolume)s.O).SetMasterVolume(s.Vol, ref g);
                    s.Vol = -1;
                }
            System.IO.File.Delete(Note);
        }
    }
    void Mend(List<Src> l) {
        if (ducked || !System.IO.File.Exists(Note))
            return;
        Guid g = Guid.Empty;
        bool any = false;
        foreach (string x in System.IO.File.ReadAllLines(Note)) {
            string[] p = x.Split('|');
            float v;
            if (p.Length == 2 && float.TryParse(p[1], System.Globalization.NumberStyles.Float,
                                                System.Globalization.CultureInfo.InvariantCulture, out v))
                foreach (Src s in l)
                    if (s.Proc == p[0]) {
                        ((IVolume)s.O).SetMasterVolume(v, ref g);
                        any = true;
                    }
        }
        if (any)
            System.IO.File.Delete(Note);
    }
    public void Restore() {
        Quieter = false;
        for (int i = 0; i < 15 && ducked; i++)
            Thread.Sleep(40);
    }
    volatile string proc = "";
    volatile float level;
    DateTime heard = DateTime.MinValue, since = DateTime.MinValue;
    readonly object gate = new object();
    bool told, on;
    public float Level {
        get { return level; }
    }
    // The program that is playing, once it has been playing for a moment. Short pauses between songs don't count.
    // Something is coming out of the speakers right now.
    public bool Now {
        get { lock (gate) return proc != "" && (System.DateTime.Now - heard).TotalSeconds < 2.5; }
    }
    public string Playing {
        get {
            lock (gate) return proc != "" && (heard - since).TotalSeconds > 2 && (System.DateTime.Now - heard).TotalSeconds < 5
                ? proc
                : "";
        }
    }
    public void Start() {
        if (on)
            return;
        on = true;
        Thread t = new Thread(Run);
        t.SetApartmentState(ApartmentState.MTA);
        t.IsBackground = true;
        t.Start();
    }
    static readonly Regex Ignore =
        new Regex("^(curry|teams|ms-teams|msteams|discord|zoom|slack|skype|webex.*|whatsapp.*|telegram|signal|phonelink|" +
                      "yourphone|explorer|lively.*|shellexperiencehost|searchhost|system|idle|audiodg|obs64)$",
                  RegexOptions.IgnoreCase);
    void Run() {
        List<Src> list = new List<Src>();
        DateTime listed = DateTime.MinValue;
        while (true) {
            try {
                bool want = Quieter && list.Count > 0 && proc != "";
                if (want && !ducked && (System.DateTime.Now - duckAt).TotalSeconds > 1)
                    Duck(list, true);
                else if (ducked && (!Quieter || (System.DateTime.Now - duckAt).TotalSeconds > 20)) {
                    Quieter = false;
                    Duck(list, false);
                }
                if (!ducked && (System.DateTime.Now - listed).TotalSeconds > (Playing == "" ? 3 : 5)) {
                    listed = DateTime.Now;
                    Free(list);
                    list = Sessions();
                    Mend(list);
                }
                float top = 0;
                string who = "";
                foreach (Src s in list) {
                    float v;
                    if (s.M.GetPeakValue(out v) == 0 && v > top) {
                        top = v;
                        who = s.Proc;
                    }
                }
                lock (gate) {
                    level = top;
                    if (top > .006f) {
                        if (who != proc && (proc == "" || (System.DateTime.Now - heard).TotalSeconds > 1.5)) {
                            proc = who;
                            since = DateTime.Now;
                        }
                        if (who == proc) {
                            if ((System.DateTime.Now - heard).TotalSeconds > 6)
                                since = DateTime.Now;
                            heard = DateTime.Now;
                        }
                    } else if ((System.DateTime.Now - heard).TotalSeconds > 8)
                        proc = "";
                }
                Thread.Sleep(proc != "" || ducked ? 45 : 400);
            } catch (Exception e) {
                if (!told) {
                    told = true;
                    Log.Write("Sound: " + e.Message);
                }
                listed = DateTime.Now.AddSeconds(10);
                ducked = false;
                Free(list);
                list = new List<Src>();
                Thread.Sleep(3000);
            }
        }
    }
    static void Free(List<Src> l) {
        foreach (Src s in l)
            try {
                Marshal.ReleaseComObject(s.O);
            } catch {}
        l.Clear();
    }
    static List<Src> Sessions() {
        List<Src> r = new List<Src>();
        IDevices e = (IDevices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
        IDevice d;
        if (e.GetDefaultAudioEndpoint(0, 1, out d) != 0 || d == null) {
            Marshal.ReleaseComObject(e);
            return r;
        }
        object o;
        Guid g = typeof(ISessions).GUID;
        if (d.Activate(ref g, 23, IntPtr.Zero, out o) == 0 && o != null) {
            ISessionList l;
            if (((ISessions)o).GetSessionEnumerator(out l) == 0 && l != null) {
                int n;
                l.GetCount(out n);
                for (int i = 0; i < n; i++) {
                    object s;
                    if (l.GetSession(i, out s) != 0 || s == null)
                        continue;
                    bool keep = false;
                    try {
                        uint pid;
                        int st;
                        ISession c = (ISession)s;
                        if (c.GetState(out st) == 0 && st != 2 && c.GetProcessId(out pid) >= 0 && pid != 0) {
                            string name;
                            using (Process p = Process.GetProcessById((int)pid)) name = p.ProcessName;
                            if (!Ignore.IsMatch(name)) {
                                r.Add(new Src { Proc = name, M = (IMeter)s, O = s });
                                keep = true;
                            }
                        }
                    } catch {}
                    if (!keep)
                        Marshal.ReleaseComObject(s);
                }
                Marshal.ReleaseComObject(l);
            }
            Marshal.ReleaseComObject(o);
        }
        Marshal.ReleaseComObject(d);
        Marshal.ReleaseComObject(e);
        return r;
    }

    static Regex Rx(string s) { return new Regex(s, RegexOptions.IgnoreCase); }
    static readonly Regex
        Browser = Rx("^(brave|chrome|msedge|firefox|opera|vivaldi|arc|zen)$"),
        Player = Rx("^(vlc|mpv|mpc-hc64|mpc-hc|mpc-be64|potplayer.*|video\\.ui|kmplayer.*|netflix|plex.*|stremio)$"),
        Tunes = Rx("^(spotify|applemusic|itunes|musicbee|foobar2000|aimp|winamp|tidal|deezer|amazon music|youtube music)$"),
        Either = Rx("^(microsoft\\.media\\.player|wmplayer|mediaplayer)$"),
        MusicSite =
            Rx("youtube music|spotify|soundcloud|apple music|pandora|tidal|deezer|bandcamp|last\\.fm|jiosaavn|gaana|wynk"),
        VideoSite = Rx("youtube|netflix|twitch|crunchyroll|hulu|disney\\+|prime " +
                       "video|\\bmax\\b|vimeo|tiktok|dailymotion|bilibili|hotstar|peacock|paramount|plex|tubi|\\banime\\b|" +
                       "\\bepisode\\b|\\bwatch\\b|movie"),
        Call = Rx("google meet|\\bmeet\\b|zoom|teams|webex|discord"),
        Song = Rx("official (hd |4k )?(music |lyric |audio |video " +
                  ")*(video|audio)|\\blyrics?\\b|\\bfeat\\b|\\bft\\b|remix|playlist|lo-?fi|\\bbeats\\b|\\bmix(tape)?\\b|" +
                  "karaoke|instrumental|\\bsongs?\\b|\\balbum\\b|soundtrack|\\bost\\b|visuali[sz]er|slowed|reverb|\\bvevo\\b|" +
                  "nightcore|bass boosted|\\bmusic\\b|acoustic|unplugged|\\braga\\b|bhajan");
    // Music or video? Decided from the program and the window's title.
    public static string Kind(string p, string title, bool seen) {
        if (p == "")
            return "";
        if (Tunes.IsMatch(p))
            return "music";
        if (Player.IsMatch(p) || Either.IsMatch(p))
            return Rx("\\.(mp3|flac|wav|m4a|ogg|aac|wma)\\b").IsMatch(title) ||
                           (Either.IsMatch(p) && !Rx("\\.(mp4|mkv|mov|avi|webm|wmv)\\b").IsMatch(title))
                       ? "music"
                       : "video";
        if (!Browser.IsMatch(p))
            return "";
        if (Call.IsMatch(title))
            return "";
        if (MusicSite.IsMatch(title))
            return "music";
        if (VideoSite.IsMatch(title))
            return Song.IsMatch(title) ? "music" : seen ? "video" : "music";
        return "music";
    }
    public static string Clean(string t) {
        t = Regex.Replace(t, @"^\(\d+\)\s*", "");
        return Regex
            .Replace(
                t,
                @"\s+[-\u2013\u2014|]\s+(YouTube( Music)?|Brave|Google Chrome|Microsoft.? ?Edge|Mozilla " +
                    @"Firefox|Opera|Vivaldi|Twitch|Netflix|VLC media player|Personal|Profile \d+)(?=\s*($|[-\u2013\u2014|]))",
                "", RegexOptions.IgnoreCase)
            .Trim();
    }
}
}
