// Listens for his name, using the speech recognition built into Windows. It works offline.
// Sound is only passed on after he hears "Hey Curry".
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
#if EARS
using System.Speech.Recognition;
using System.Speech.AudioFormat;
#endif

namespace Curry {
class Ears {
    // kind, words, where the call starts in the microphone's sound, where the call ends
    public Action<string, string, long, long> Heard;
    public Action Maybe;
    public Func<string[]> Names;
    public volatile bool Deaf, Loud, Smart;
    public string Problem = "";
    public bool Ready;
    public static readonly string[] Commands = { "close this",
                                                 "close this tab",
                                                 "close the tab",
                                                 "close this window",
                                                 "minimize this",
                                                 "go away",
                                                 "come here",
                                                 "be quiet",
                                                 "go to sleep",
                                                 "turn off",
                                                 "goodbye",
                                                 "dance",
                                                 "spin",
                                                 "sing",
                                                 "wave",
                                                 "jump",
                                                 "lift weights",
                                                 "jumping jacks",
                                                 "explore",
                                                 "quiz me",
                                                 "give me a hint",
                                                 "give me another hint",
                                                 "what's the answer",
                                                 "play ball",
                                                 "rock paper scissors",
                                                 "hide and seek",
                                                 "go swimming",
                                                 "start focus",
                                                 "stop focus",
                                                 "what's my day",
                                                 "how is my laptop",
                                                 "play",
                                                 "pause",
                                                 "pause the music",
                                                 "next song",
                                                 "volume up",
                                                 "volume down",
                                                 "mute",
                                                 "open brave",
                                                 "open teams",
                                                 "open discord",
                                                 "open spotify",
                                                 "open youtube",
                                                 "open notepad",
                                                 "open claude",
                                                 "open notion",
                                                 "open github",
                                                 "open calculator",
                                                 "timer 5 minutes",
                                                 "timer 10 minutes",
                                                 "timer 25 minutes",
                                                 "voice on",
                                                 "voice off" };
    DateTime near = DateTime.MinValue;
    // Decides if that was really for him. If he half-heard his name a moment ago, he trusts the second try more.
    // Windows only knows a short list of phrases, so anything else you say gets squeezed into the closest one. With a brain plugged in, he only trusts
    // that list when it is nearly certain. Everything else, and opening apps, goes to the brain, which hears real sentences.
    public string Judge(string k, string text, float c, float name) {
        string r = Judge2(k, text, c, name);
        return r == "command" && Smart && (c < .9f || text.IndexOf(" open ", StringComparison.OrdinalIgnoreCase) >= 0) ? "ask"
                                                                                                                       : r;
    }
    string Judge2(string k, string text, float c, float name) {
        // A video or a song is playing, and it can say things that sound like his name. Only a clear call counts.
        if (Loud && k != "bare") {
            near = DateTime.MinValue;
            if (name < .86f)
                return "";
            return k == "wake" ? (c >= .7f ? k : "") : k == "command" ? (c >= .7f ? k : "ask") : name >= .9f ? "ask" : "";
        }
        bool again = (DateTime.Now - near).TotalSeconds < 9;
        string r = "";
        if (k == "bare")
            r = c >= .55f ? k : "";
        else if (k == "wake")
            r = Math.Max(c, name) >= (again ? .3f : .5f) ? k : "";
        else {
            bool sure = name >= (again ? .28f : .45f);
            if (k == "command") {
                if (sure && c >= .55f)
                    r = k;
                else if (sure || c >= .75f)
                    r = "ask";
            } else if (sure)
                r = "ask";
        }
        if (k != "bare")
            near = r == "" && Math.Max(k == "wake" ? c : 0, name) >= .18f ? DateTime.Now : DateTime.MinValue;
        return r;
    }
#if EARS
    SpeechRecognitionEngine en;
    Grammar bare;
    volatile bool off;
    Mic.Pipe pipe;
    Mic mic;
    public void Start(string name, Mic m) {
        mic = m;
        Thread t = new Thread(delegate() {
            try {
                RecognizerInfo best = null;
                foreach (RecognizerInfo r in SpeechRecognitionEngine.InstalledRecognizers())
                    if (r.Culture.TwoLetterISOLanguageName == "en" && (best == null || r.Culture.Name == "en-US"))
                        best = r;
                if (best == null) {
                    Problem = "language";
                    return;
                }
                SpeechRecognitionEngine e = new SpeechRecognitionEngine(best);
                // different ways his name can sound to Windows
                List<string> calls = new List<string>();
                List<string> names = new List<string>();
                names.Add(name);
                if (name.ToLowerInvariant() == "curry")
                    names.AddRange(new string[] { "currie", "Cory", "Carrie", "Kari", "curried" });
                foreach (string x in names)
                    foreach (string h in new string[] { "hey", "hi", "hello", "okay", "yo" })
                        calls.Add(h + " " + x);
                Func<Choices> wake = delegate {
                    return new Choices(calls.ToArray());
                };
                GrammarBuilder a = new GrammarBuilder();
                a.Culture = best.Culture;
                a.Append(wake());
                Grammar g1 = new Grammar(a);
                g1.Name = "wake";
                g1.Priority = 1;
                GrammarBuilder b = new GrammarBuilder();
                b.Culture = best.Culture;
                b.Append(wake());
                b.Append(new Choices(Commands));
                Grammar g2 = new Grammar(b);
                g2.Name = "command";
                g2.Priority = 2;
                GrammarBuilder c = new GrammarBuilder();
                c.Culture = best.Culture;
                c.Append(wake());
                c.AppendWildcard();
                Grammar g3 = new Grammar(c);
                g3.Name = "ask";
                GrammarBuilder d = new GrammarBuilder();
                d.Culture = best.Culture;
                d.Append(new Choices(Commands));
                bare = new Grammar(d);
                bare.Name = "bare";
                bare.Enabled = false;
                // everyday words, so they don't get mistaken for his name
                GrammarBuilder n = new GrammarBuilder();
                n.Culture = best.Culture;
                n.Append(new Choices("hey", "hey there", "hurry up", "sorry", "hey guys", "okay", "okay sorry", "very",
                                     "hey Siri", "okay Google"));
                Grammar g4 = new Grammar(n);
                g4.Name = "noise";
                g4.Weight = .5f;
                e.LoadGrammar(g1);
                e.LoadGrammar(g2);
                e.LoadGrammar(g3);
                e.LoadGrammar(bare);
                e.LoadGrammar(g4);
                // "open" plus the name of any app on this laptop
                if (!Smart)
                    try {
                        string[] an = Names == null ? new string[0] : Names();
                        if (an.Length > 0) {
                            GrammarBuilder f = new GrammarBuilder();
                            f.Culture = best.Culture;
                            f.Append(wake());
                            f.Append("open");
                            f.Append(new Choices(an));
                            Grammar g5 = new Grammar(f);
                            g5.Name = "command";
                            g5.Priority = 1;
                            e.LoadGrammar(g5);
                        }
                    } catch (Exception x) {
                        Log.Write("App names: " + x.Message);
                    }
                e.EndSilenceTimeout = TimeSpan.FromSeconds(.4);
                e.EndSilenceTimeoutAmbiguous = TimeSpan.FromSeconds(.5);
                try {
                    e.UpdateRecognizerSetting("CFGConfidenceRejectionThreshold", 15);
                } catch {}
                e.SpeechRecognized += delegate(object o, SpeechRecognizedEventArgs v) {
                    Got(v.Result, false);
                };
                e.SpeechRecognitionRejected += delegate(object o, SpeechRecognitionRejectedEventArgs v) {
                    Got(v.Result, true);
                };
                e.SpeechHypothesized += delegate(object o, SpeechHypothesizedEventArgs v) {
                    try {
                        if (!Deaf && !off && Maybe != null && v.Result != null && v.Result.Words.Count > 1 &&
                            v.Result.Words[1].Confidence > .5f && v.Result.Grammar != null && v.Result.Grammar.Name != "noise" &&
                            v.Result.Grammar.Name != "bare")
                            Maybe();
                    } catch {}
                };
                en = e;
                string how = "shared line";
                bool plain = mic == null;
                if (!plain) {
                    pipe = new Mic.Pipe(mic);
                    e.SetInputToAudioStream(pipe,
                                            new SpeechAudioFormatInfo(16000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
                    if (off) {
                        e.Dispose();
                        return;
                    }
                    e.RecognizeAsync(RecognizeMode.Multiple);
                    Thread.Sleep(5000);
                    if (off)
                        return;
                    if (pipe.Used == 0) {
                        plain = true;
                        pipe.Off = true;
                        pipe = null;
                        e.RecognizeAsyncCancel();
                        Thread.Sleep(500);
                    }
                }
                if (plain) {
                    how = "own line";
                    try {
                        e.SetInputToDefaultAudioDevice();
                    } catch (InvalidOperationException) {
                        Problem = "microphone";
                        return;
                    }
                    if (off) {
                        e.Dispose();
                        return;
                    }
                    e.RecognizeAsync(RecognizeMode.Multiple);
                }
                Ready = true;
                Log.Write("Listening for his name (" + best.Culture.Name + ", " + how + ")");
            } catch (Exception x) {
                Problem = "error";
                Log.Write("Ears: " + x.Message);
            }
        });
        t.IsBackground = true;
        t.Start();
    }
    void Got(RecognitionResult r, bool shaky) {
        try {
            if (Deaf || off || r == null)
                return;
            RecognizedPhrase p = r;
            if (shaky || p.Grammar == null || p.Grammar.Name == "noise") {
                p = null;
                foreach (RecognizedPhrase q in r.Alternates)
                    if (q.Grammar != null && q.Grammar.Name != null && q.Grammar.Name != "noise") {
                        p = q;
                        break;
                    }
            }
            if (p == null || p.Grammar == null || p.Words.Count == 0)
                return;
            string k = p.Grammar.Name;
            float c = p.Confidence, name = c;
            if (k == "command")
                for (int i = 2; i < p.Words.Count; i++)
                    c = Math.Min(c, p.Words[i].Confidence + .08f);
            if (k != "bare") {
                if (p.Words.Count < 2)
                    return;
                name = Math.Max(p.Words[1].Confidence, (p.Words[0].Confidence + p.Words[1].Confidence) / 2);
            }
            string v =
                shaky && Loud || k != "bare" && mic != null && mic.Level > 450 && name < .86f ? "" : Judge(k, p.Text, c, name);
            if (!shaky || name > .1f || c > .1f)
                Log.Write("Ears: " + k + " " + c.ToString("0.00") + " name " + name.ToString("0.00") + (shaky ? " shaky" : "") +
                          (Loud ? " while playing" : "") +
                          (v == ""  ? " (ignored)"
                           : v != k ? " -> " + v
                                    : "") +
                          (mic != null ? ", loudness " + mic.Level.ToString("0") : ""));
            if (v == "")
                return;
            long a = -1, z = -1;
            if (mic != null) {
                double len = r.Audio == null ? 2 : r.Audio.Duration.TotalSeconds;
                if (pipe != null && r.Audio != null) {
                    a = pipe.Place(r.Audio.AudioPosition);
                    z = a + (long)(len * 32000);
                } else {
                    z = mic.Pos - 14000;
                    a = z - (long)((len + .4) * 32000);
                }
                a -= 6400;
            }
            if (Heard != null)
                Heard(v,
                      v == "command" ? string.Join(" ", p.Text.Split(' '), 2, p.Words.Count - 2)
                      : v == "bare"  ? p.Text
                                     : "",
                      a, z);
        } catch (Exception x) {
            Log.Write("Ears: " + x.Message);
        }
    }
    public void Bare(bool on) {
        try {
            if (bare != null && bare.Enabled != on)
                bare.Enabled = on;
        } catch {}
    }
    public void Stop() {
        off = true;
        Ready = false;
        if (pipe != null)
            pipe.Off = true;
        SpeechRecognitionEngine e = en;
        en = null;
        if (e != null)
            ThreadPool.QueueUserWorkItem(delegate {
                try {
                    e.RecognizeAsyncCancel();
                    Thread.Sleep(700);
                    e.Dispose();
                } catch {}
            });
    }
#else
    public void Start(string name, Mic m) { Problem = "missing"; }
    public void Bare(bool on) {}
    public void Stop() { Ready = false; }
#endif
}
}
