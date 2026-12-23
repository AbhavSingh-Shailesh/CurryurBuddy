// His body in the world: gravity, being picked up, walking, climbing, and deciding what to do next.
// Knows nothing about Windows itself, so it can be tested anywhere.
using System;
using System.Collections.Generic;

namespace Curry {
class Surf {
    public float X0, X1, Y, Left;
    public long Id;
}
class World {
    public float L, T, R, B;
    public List<Surf> Surfs = new List<Surf>();
    public long Front;
    public float MouseX, MouseY, Away;
}
class Act {
    public string K, S;
    public float X, Y, T;
    public long Id;
    public Action Go;
    public Act(string k) { K = k; }
}

class Buddy {
    public World W;
    public float X, Y, VX, VY, U = 1, Scale = 2;
    public long On;
    public string Anim = "idle";
    public float T, Face = 0;
    public bool Held, Air, Climbing;
    public Pose Cur = new Pose();
    Pose aim = new Pose();
    public Look Look = new Look();
    public List<Bit> Bits = new List<Bit>();
    public Figure Fig = new Figure();
    public List<Act> Plan = new List<Act>();
    Act now;
    public string Mode = "";
    public float Talk;
    public Action<string, bool> Say;
    public Action Look4;
    public bool Quiet, Glide;
    public int Energy = 1;
    bool leap;
    long hangId;
    float exploreAt = 14, ledgeT, hoverT, chaseAt = 20;
    public float Clock, FallTop, Spin, SpinV, Swing, SwingV, StayUntil, HideUntil;
    float ph, blink = 2, next = 4, left, lastVX, grabDX, grabDY, grabX, grabY, holdV, bitT, face, jumpT, jumpLen, jx, jy, jx0,
              jy0, jh;
    long jid;
    bool guided;
    int drops;
    float dropClock;
    bool asleep;
    Random rnd;
    // Sound: "" nothing, "music" or "video". Level is how loud it is right now.
    public string Show = "";
    public float Level, Seat;
    bool seated;
    float avg, kick, kickAt, scareAt, grooveT;
    public void Party(string kind, float seat) {
        if (Math.Abs(Seat - seat) > 90 * U && kind == "video" && Show == "video")
            seated = false;
        Seat = seat;
        if (Show == kind)
            return;
        string was = Show;
        Show = kind;
        seated = false;
        next = .2f;
        if (Held || Air || Mode != "" || asleep && kind == "")
            return;
        if (kind == "video" || was == "video" || kind == "focus" || was == "focus") {
            Stop();
            if (Anim != "idle" && !Air)
                Set("idle");
        }
        if (asleep) {
            asleep = false;
            Set("startle");
        }
        if (kind == "" && was == "video" && Clock > 20)
            Do(Pick("clap", "stretch", "nod"));
    }
    static bool Sits(string a) { return a == "watch" || a == "munch" || a == "glance" || a == "chuckle" || a == "scare"; }
    void Hear(float dt) {
        avg += (Level - avg) * Math.Min(1, dt * 1.6f);
        if (Show != "" && Level > avg * 1.22f + .015f && Clock - kickAt > .24f) {
            kickAt = Clock;
            kick = 1;
        }
        kick = Math.Max(0, kick - dt * 5.5f);
        if (Show == "video" && seated && Level > .5f && avg < .1f && Clock > scareAt && now == null && Mode == "") {
            scareAt = Clock + 90;
            Do("scare");
            Emit("corn", 7, 0xfff2c4);
        }
    }
    // Set from outside: hold one pose (quiz, games), carry the ball, wear the rain umbrella, own a pet or a skateboard.
    public string Solo = "";
    public bool Carry, Rain, HasPet, HasBoard;
    float petV;
    // Waiting in the wings: he may stand past the edge of the screen until he has walked in.
    public bool Offstage;
    public void Noticed() {
        wantFront = seenFront = W.Front;
        frontT = 0;
    }
    public void Wings(float x) {
        Stop();
        Held = false;
        Climbing = false;
        Air = false;
        guided = false;
        Glide = false;
        asleep = false;
        seated = false;
        Mode = "";
        Solo = "";
        Offstage = true;
        X = x;
        Y = W.B;
        On = 0;
        left = W.L;
        VX = VY = 0;
        Spin = SpinV = 0;
        Cur[Pose.Roll] = 0;
        FallTop = Y;
        Face = x < (W.L + W.R) / 2 ? 1 : -1;
        face = Face;
        Set("idle");
    }
    public void Leave() {
        Stop();
        seated = false;
        if (Anim == "work" || Sits(Anim))
            Set("idle");
    }
    public void Fling(float vx, float vy) {
        Stop();
        Glide = false;
        Drop(vx, vy);
    }
    public void Appear(float x, float y, bool glide) {
        Stop();
        Offstage = false;
        Held = false;
        Climbing = false;
        asleep = false;
        Mode = "";
        Solo = "";
        X = x;
        Y = y;
        Glide = glide;
        Drop(0, -200 * U);
        dropClock = -99;
    }
    public bool WalkTo(float x) {
        if (Air || Held || Climbing)
            return false;
        if (now != null && now.K == "walk" && Math.Abs(now.X - x) < 34 * U)
            return false;
        Plan.Clear();
        now = null;
        Walk(x);
        return true;
    }
    // Only the pose moves; where he is gets decided by the game he is playing.
    public void Still(string a, float dt) {
        Clock += dt;
        T += dt;
        if (Anim != a) {
            Anim = a;
            T = 0;
        }
        Moves.Set(a, T, aim, Look, 0, 0, 0, Clock);
        blink -= dt;
        if (blink < -.12f)
            blink = R(1.6f, 5);
        Look.Blink = blink < 0 ? 1 : 0;
        Look.Talk = 0;
        Look.GazeX = (float)Math.Sin(Clock * 1.7) * .8f;
        Look.GazeY = 0;
        Look.Anten = (float)Math.Sin(Clock * 3) * .1f;
        Look.Pet = "";
        Look.Board = false;
        Look.Flame = 0;
        Cur.Toward(aim, 1 - (float)Math.Exp(-10 * dt));
        TickBits(dt);
        Fig.Draw(Cur, Look, Bits, true);
    }
    void Extras(ref string an, float dt) {
        Look.Board = false;
        if (HasBoard && an == "run" && !Carry && Mode == "") {
            an = "skate";
            Look.Board = true;
        }
    }
    void Gear(Pose p, string an, float dt) {
        if (Carry && Look.Prop == "" && !Air) {
            Look.Prop = "ball";
            p[Pose.ARs] = 1.3f;
            p[Pose.ARe] = .5f;
        }
        if (Rain && Look.Prop == "" && !Held && !Air && !Climbing && Show != "video" &&
            (an == "idle" || an == "walk" || an == "talk" || an == "nod")) {
            Look.Prop = "rain";
            p[Pose.ARs] = .95f;
            p[Pose.ARr] = .12f;
            p[Pose.ARe] = 1.25f;
        }
        float want = Look.Jet && (Air && !Glide && VY < 40 || Climbing && Anim == "climb") ? 1 : 0;
        Look.Flame += (want - Look.Flame) * Math.Min(1, dt * 12);
        if (Look.Flame > .5f)
            Look.Flame = .8f + .25f * (float)Math.Sin(Clock * 40);
        bool pet = HasPet && !Held && !Air && !Climbing && On > -1000 && Show != "video" && Show != "focus" && Solo != "wait";
        if (!pet) {
            Look.Pet = "";
            return;
        }
        if (Look.Pet == "") {
            Look.Pet = "duck";
            Look.PetX = Face > 0 ? -30 : 30;
        }
        float to = Face > .2f ? -30 : Face < -.2f ? 30 : Look.PetX < 0 ? -30 : 30, d = to - Look.PetX;
        petV = Math.Sign(d) * Math.Min(Math.Abs(d) * 4, 55);
        Look.PetX += petV * dt;
        bool moves = Math.Abs(petV) > 6 || an == "walk" || an == "run" || an == "skate";
        Look.PetHop = moves ? Math.Abs((float)Math.Sin(Clock * 11)) * 2.4f : 0;
        Look.PetFace = Math.Abs(petV) > 14 ? Math.Sign(petV) : Math.Abs(VX) > 1 ? Math.Sign(VX) : Look.PetX < 0 ? 1 : -1;
    }
    bool Enjoy(float dt) {
        if (Show == "focus") {
            if (!seated) {
                if (Clock >= StayUntil && (On != 0 || Math.Abs(X - Seat) > 30 * U))
                    GoTo(0, Seat);
                Then(delegate {
                    seated = true;
                    next = R(9, 18);
                    Set("work");
                });
                return true;
            }
            if (Anim != "work")
                Set("work");
            next -= dt;
            if (next < 0) {
                next = R(12, 28);
                Do(Pick("sip", "stretch", "sip", "nod"));
            }
            return true;
        }
        if (Show == "video") {
            if (!seated) {
                if (Clock >= StayUntil && Clock >= HideUntil && (On != 0 || Math.Abs(X - Seat) > 26 * U)) {
                    if (!GoTo(0, Seat))
                        seated = true;
                }
                Do("glasses");
                Then(delegate {
                    Face = X > (W.L + W.R) / 2 ? -1 : 1;
                    face = Face;
                    seated = true;
                    next = 1.5f;
                    Set("watch");
                });
                return true;
            }
            if (Anim != "watch")
                Set("watch");
            next -= dt;
            if (next > 0)
                return true;
            next = R(2.5f, 6.5f);
            double q = rnd.NextDouble();
            Do(q < .74 ? "munch" : q < .9 ? "chuckle" : "glance");
            return true;
        }
        if (Show == "music") {
            grooveT -= dt;
            if (Anim == "groove" && grooveT > 0)
                return true;
            if (Anim == "groove") {
                grooveT = 0;
                if (Chance(Energy == 0 ? .8f : .35f)) {
                    grooveT = R(5, 11);
                    Face = R(-1, 1);
                    return true;
                }
            }
            if (Anim != "groove" && Chance(.4f) || Energy == 0) {
                Set("groove");
                grooveT = R(5, 12);
                return true;
            }
            if (Chance(.14f))
                return false;
            Do(Pick("dance", "dance", "sing", "guitar", "guitar", "disco", "floss", "headbang", "spin"));
            return true;
        }
        return false;
    }
    const float GR = 2300;
    public Buddy(int seed) {
        rnd = new Random(seed);
        Cur.Clear();
    }
    public float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
    public bool Chance(float p) { return rnd.NextDouble() < p; }
    public string Pick(params string[] a) { return a[rnd.Next(a.Length)]; }
    public bool Busy {
        get { return now != null || Plan.Count > 0 || Air || Held; }
    }
    public bool Asleep {
        get { return asleep; }
    }
    void Speak(string s, bool matter) {
        if (Say != null && s != null)
            Say(s, matter);
    }

    // ---------- planning ----------
    public void Stop() {
        Plan.Clear();
        now = null;
        if (Climbing) {
            Climbing = false;
            Drop(0, 0);
        }
        guided = false;
        hangId = 0;
    }
    public void Wake() {
        if (asleep) {
            asleep = false;
            Set("startle");
        }
    }
    public void Do(string anim) { Plan.Add(new Act("do") { S = anim }); }
    public void Walk(float x) { Plan.Add(new Act("walk") { X = x }); }
    public void Creep(float x) { Plan.Add(new Act("sneak") { X = x }); }
    public void Then(Action a) { Plan.Add(new Act("go") { Go = a }); }
    public void Wait(float t) { Plan.Add(new Act("wait") { T = t }); }
    void Jump(float x, float y, long id) { Plan.Add(new Act("jump") { X = x, Y = y, Id = id }); }
    void ClimbTo(float x, float y, float f) { Plan.Add(new Act("climb") { X = x, Y = y, T = f }); }
    public Surf Find(long id, float x) {
        Surf best = null;
        foreach (Surf s in W.Surfs)
            if (s.Id == id && (best == null || Dist(s, x) < Dist(best, x)))
                best = s;
        return best;
    }
    static float Dist(Surf s, float x) { return x < s.X0 ? s.X0 - x : x > s.X1 ? x - s.X1 : 0; }
    static float Cl(float v, float a, float b) { return v < a ? a : v > b ? b : v; }

    float HangY(Surf s) { return s.Y + 74 * U; }
    void Grip(Surf s, float x) { Plan.Add(new Act("leap") { X = x, Y = HangY(s), Id = s.Id }); }
    void Up(Surf s) {
        Do("pullup");
        Plan.Add(new Act("top") { Id = s.Id });
    }

    // Take a trip over lines of text: hop from one to the next, hang on, look around, then come down.
    public bool Explore(List<Surf> found) {
        if (Busy && Plan.Count > 0 || Held || Air || Mode != "" || Solo != "" || Show == "focus" || Show == "video" ||
            found == null)
            return false;
        List<Surf> L = new List<Surf>();
        foreach (Surf s in found)
            if (s.X1 - s.X0 > 58 * U && s.Y > W.T + 84 * U && s.Y < W.B - 50 * U && !Near(s))
                L.Add(s);
        if (L.Count == 0)
            return false;
        // which lines can be reached, and through which others?
        int n = L.Count;
        int[] from = new int[n], deep = new int[n];
        float[] ax = new float[n];
        for (int i = 0; i < n; i++)
            from[i] = -2;
        List<int> q = new List<int>();
        for (int i = 0; i < n; i++) {
            float x;
            if (Can(X, Y, L[i], out x)) {
                from[i] = -1;
                ax[i] = x;
                deep[i] = 1;
                q.Add(i);
            }
        }
        for (int h = 0; h < q.Count; h++) {
            int a = q[h];
            if (deep[a] >= 5)
                continue;
            for (int i = 0; i < n; i++) {
                float x;
                if (from[i] != -2 || i == a ||
                    !Can(ax[a], L[a].Y, L[i], out x) &&
                        !Can(ax[a] < (L[a].X0 + L[a].X1) / 2 ? L[a].X1 - 14 * U : L[a].X0 + 14 * U, L[a].Y, L[i], out x))
                    continue;
                from[i] = a;
                ax[i] = x;
                deep[i] = deep[a] + 1;
                q.Add(i);
            }
        }
        if (q.Count == 0) { // everything is too high, so climb up to the lowest line
            Surf low = L[0];
            foreach (Surf s in L)
                if (s.Y > low.Y)
                    low = s;
            float x = Cl(X, low.X0 + 16 * U, low.X1 - 16 * U);
            if (On != 0)
                return false;
            Walk(x);
            Do("curious");
            ClimbTo(x, HangY(low), Chance(.5f) ? 1 : -1);
            Plan.Add(new Act("hold") { Id = low.Id, T = .7f });
            Up(low);
            Play(low, x);
            Off();
            return true;
        }
        int goal = q[rnd.Next(q.Count)];
        for (int k = 0; k < 2; k++) {
            int o = q[rnd.Next(q.Count)];
            if (deep[o] > deep[goal])
                goal = o;
        }
        List<int> path = new List<int>();
        for (int i = goal; i >= 0; i = from[i])
            path.Insert(0, i);
        float cx = X, cy = Y;
        foreach (int i in path) {
            Surf s = L[i];
            float x = ax[i];
            if (!Can(cx, cy, s, out x))
                x = ax[i];
            if (Math.Abs(cx - x) > 1 && cy - s.Y > 140 * U || Math.Abs(x - cx) > 240 * U) {
                Surf at = Find2(L, cy);
                if (at != null)
                    Walk(Cl(x, at.X0 + 12 * U, at.X1 - 12 * U));
                else if (cy >= W.B - 2)
                    Walk(x);
            }
            if (cy - s.Y > 140 * U) {
                Grip(s, x);
                Plan.Add(new Act("hold") { Id = s.Id, T = R(.3f, 1f) });
                Up(s);
            } else {
                Do("crouch");
                Jump(x, s.Y, s.Id);
            }
            cx = x;
            cy = s.Y;
            if (i != goal && Chance(.3f))
                Do(Pick("curious", "lookdown", "poke"));
        }
        Play(L[goal], cx);
        if (Chance(.35f)) {
            Surf s = L[goal];
            Do(Pick("curious", "point"));
        }
        Off();
        return true;
    }
    static Surf Find2(List<Surf> L, float y) {
        foreach (Surf s in L)
            if (Math.Abs(s.Y - y) < 1)
                return s;
        return null;
    }
    bool Near(Surf s) {
        float dx = W.MouseX < s.X0 ? s.X0 - W.MouseX : W.MouseX > s.X1 ? W.MouseX - s.X1 : 0;
        return dx < 60 * U && Math.Abs(W.MouseY - s.Y + 40 * U) < 85 * U;
    }
    bool Can(float x, float y, Surf s, out float at) {
        float m = 14 * U;
        at = Cl(x + R(-60, 60) * U, s.X0 + m, s.X1 - m);
        float up = y - s.Y, dx = Math.Abs(at - x);
        return up > -380 * U && up < 236 * U && dx < 290 * U && Math.Abs(up) > 12 * U;
    }
    // Things to do once he is up there.
    void Play(Surf s, float x) {
        float a = s.X0 + 14 * U, b = s.X1 - 14 * U, far = x < (a + b) / 2 ? b : a;
        far = Cl(far, x - 260 * U, x + 260 * U);
        int n = 1 + rnd.Next(3);
        for (int i = 0; i < n; i++)
            switch (rnd.Next(8)) {
            case 0:
                Do("read");
                Then(delegate {
                    if (Chance(.22f))
                        Speak(Pick("Hm. I have questions.", "Who wrote this? I like them.", "I read this whole line. Twice."),
                              false);
                });
                break;
            case 1:
                Walk(Cl(R(a, b), x - 200 * U, x + 200 * U));
                Do("inspect");
                break;
            case 2:
                Do("poke");
                Do("startle");
                break;
            case 3:
                Do("lookdown");
                if (Chance(.2f))
                    Then(delegate { Speak(Pick("It's higher than it looks.", "Don't look down. I looked down."), false); });
                break;
            case 4:
                Plan.Add(new Act("sit") { T = R(4, 9) });
                break;
            case 5:
                Plan.Add(new Act("sneak") { X = far });
                Do("curious");
                break;
            case 6:
                Plan.Add(new Act("dip") { Id = s.Id });
                Do("hangout");
                Plan.Add(new Act("shimmy") { X = far, Id = s.Id });
                Up(s);
                break;
            default:
                Do("curious");
                Plan.Add(new Act("hop"));
                break;
            }
    }
    void Off() {
        Then(delegate {
            if (On == 0 || Climbing)
                return;
            double r = rnd.NextDouble();
            if (r < .22) {
                Surf s = Find(On, X);
                if (s != null) {
                    Plan.Add(new Act("dip") { Id = On });
                    Do("hangout");
                    Do("slip");
                    Then(delegate {
                        Climbing = false;
                        hangId = 0;
                        Drop(0, 0);
                    });
                    return;
                }
            }
            if (r < .5) {
                Glide = true;
                float d = Chance(.5f) ? 1 : -1;
                Drop(d * 120 * U, -420 * U);
            } else
                GoTo(0, Cl(X + R(-150, 150) * U, W.L + 20 * U, W.R - 20 * U));
        });
    }

    // Travel to a spot on top of a window (or the floor, id 0).
    public bool GoTo(long id, float x) {
        Surf s = Find(id, x);
        if (s == null)
            return false;
        float m = 16 * U;
        if (s.X1 - s.X0 < 2 * m)
            return false;
        x = Cl(x, s.X0 + m, s.X1 - m);
        if (On == id && Dist(s, X) < 4 && Math.Abs(Y - s.Y) < 4) {
            Walk(x);
            return true;
        }
        float up = Y - s.Y, near = Cl(X, s.X0 + m, s.X1 - m), dx = Math.Abs(near - X);
        if (up < 250 * U && up > -420 * U && dx < 330 * U) {
            Do("crouch");
            Jump(near, s.Y, id);
            Walk(x);
            return true;
        }
        if (up < 0) {
            Do("crouch");
            Jump(Cl(X + (near > X ? 90 : -90) * U, W.L + m, W.R - m), W.B, 0);
            Then(delegate { GoTo(id, x); });
            return true;
        }
        // too high to jump: go down to the floor, then climb its side
        float side;
        bool le = s.X0 - 14 * U > W.L + m, ri = s.X1 + 14 * U < W.R - m;
        if (le && (!ri || Math.Abs(X - s.X0) < Math.Abs(X - s.X1)))
            side = -1;
        else if (ri)
            side = 1;
        else
            side = X < (s.X0 + s.X1) / 2 ? -1 : 1;
        float cx = Cl(side < 0 ? s.X0 - 9 * U : s.X1 + 9 * U, W.L + m, W.R - m);
        if (On != 0) {
            Do("crouch");
            Jump(Cl(X, W.L + m, W.R - m), W.B, 0);
        }
        Walk(cx);
        ClimbTo(cx, s.Y + 26 * U, -side);
        Jump(side < 0 ? s.X0 + 20 * U : s.X1 - 20 * U, s.Y, id);
        Walk(x);
        return true;
    }

    // Get up to a button at the top of the screen or a window, press it, then run "go".
    public void Press(long id, float bx, float by, Action go) {
        Stop();
        Wake();
        Surf s = Find(id, bx);
        if (s != null && Dist(s, bx) < 30 * U && GoTo(id, bx)) {
            Do("stomp");
            Then(go);
            return;
        }
        float side = bx > W.R - 60 * U || bx < W.L + 60 * U ? (bx > (W.L + W.R) / 2 ? 1 : -1) : -1,
              cx = bx > W.R - 60 * U   ? W.R - 13 * U
                   : bx < W.L + 60 * U ? W.L + 13 * U
                                       : bx + 44 * U;
        if (On != 0) {
            Do("crouch");
            Jump(Cl(X, W.L + 20 * U, W.R - 20 * U), W.B, 0);
        }
        Walk(cx);
        ClimbTo(cx, Math.Max(by + 52 * U, W.T + 58 * U), side);
        Do("press");
        Then(go);
        Then(delegate {
            Climbing = false;
            Glide = Chance(.6f);
            Drop(-side * 130 * U, -160 * U);
        });
    }

    // ---------- being picked up ----------
    public void Grab(float mx, float my) {
        Stop();
        Offstage = false;
        asleep = false;
        seated = false;
        Held = true;
        Air = false;
        Glide = false;
        Climbing = false;
        hangId = 0;
        Mode = "";
        grabX = mx;
        grabY = my;
        grabDX = X - mx;
        grabDY = Y - (my + 43 * Scale);
        Swing = 0;
        SwingV = 0;
        Set("held");
        if (Clock - dropClock > 45)
            drops = 0;
        Emit("bang", 1, 0xffd0bf);
    }
    public void Drag(float mx, float my) {
        grabX = mx;
        grabY = my;
    }
    public void Release(float vx, float vy) {
        if (!Held)
            return;
        Held = false;
        drops++;
        dropClock = Clock;
        StayUntil = Clock + 40;
        float a = Swing;
        Drop(Cl(vx, -2600, 2600), Cl(vy, -2200, 2200));
        Spin = a;
        SpinV = Math.Abs(vx) > 500 ? Cl(vx * .009f, -15, 15) : 0;
    }
    void Drop(float vx, float vy) {
        Air = true;
        guided = false;
        VX = vx;
        VY = vy;
        FallTop = Y;
        Spin = 0;
        SpinV = 0;
        On = -1;
        Set(Glide ? "glide" : "fall");
        if (!Glide && W.B - Y > 520 * U && vy > -300 && Chance(.28f))
            Glide = true;
    }

    public void Set(string a) {
        if (Anim == a && Moves.Length(a) == 0)
            return;
        Anim = a;
        T = 0;
    }

    // ---------- one tick ----------
    public void Tick(float dt) {
        if (W == null)
            return;
        Hear(dt);
        Clock += dt;
        T += dt;
        bitT -= dt;
        Talk = Math.Max(0, Talk);
        if (Held)
            TickHeld(dt);
        else if (Air)
            TickAir(dt);
        else
            TickGround(dt);
        Pose p = aim;
        string an = Anim == "stomp" ? (T < .16f ? "crouch" : T < .5f ? "jump" : "land") : Anim;
        float tt = Anim == "stomp" && T >= .5f ? T - .5f : T;
        face += (Face - face) * (1 - (float)Math.Exp(-9 * dt));
        if (Anim == "walk" || Anim == "run")
            ph += dt * (Anim == "run" ? 17f : 10.5f);
        else if (Anim == "climb")
            ph += dt * 10;
        else if (Anim == "sneak")
            ph += dt * 6;
        else if (Anim == "shimmy")
            ph += dt * 8;
        Extras(ref an, dt);
        float gx = 0, gy = 0, dx = W.MouseX - X, dy = W.MouseY - (Y - 60 * Scale / 2),
              d = (float)Math.Sqrt(dx * dx + dy * dy) + 1;
        Moves.Set(an, tt, p, Look, face, ph, Anim == "stomp" ? (T < .33f ? -1 : 1) : VY, Clock);
        if (Anim == "stomp" && T > .16f && T < .5f)
            p[Pose.Lift] = (float)Math.Sin((T - .16f) / .34f * Math.PI) * 17;
        if (an == "idle" || an == "sit" || an == "talk" || an == "held" || an == "listen") {
            float w = d < 700 * U ? 1 : .35f;
            gx = dx / d * w;
            gy = dy / d * w;
            if (an != "held") {
                p[Pose.HYaw] += gx * .5f - p[Pose.Yaw] * .3f;
                p[Pose.HPitch] += gy * .25f;
            }
            Look.GazeX = gx;
            Look.GazeY = gy;
        } else if (an != "think") {
            Look.GazeX = 0;
            Look.GazeY = 0;
        }
        if (Show == "music") {
            Look.Phones = true;
            if (!Held && !Air && !Climbing && !asleep) {
                p[Pose.HPitch] += kick * .17f;
                p[Pose.Squash] -= kick * .045f;
            }
        } else if (Show == "video" && seated && !asleep && !Held && !Air)
            Look.Glasses = true;
        Gear(p, an, dt);
        blink -= dt;
        if (blink < -.12f)
            blink = Chance(.2f) ? .16f : R(1.6f, 5);
        Look.Blink = blink < 0 ? 1 : 0;
        Look.Talk = Talk;
        if (Talk > 0 && (an == "sit" || an == "walk"))
            p[Pose.HPitch] += (float)Math.Sin(Clock * 9) * .05f;
        if (Mode == "think")
            Look.Glow = ((int)(Clock * 5) & 1) == 0;
        // the antenna is springy, so it shows every start and stop
        float ax = Held ? SwingV * 30 : VX;
        aVX += (-(aX * 210) - aVX * 7 - (ax - lastVX) * .11f) * dt * 1f;
        aVX -= (ax - lastVX) * .012f;
        aX += aVX * dt;
        aX = Cl(aX, -.9f, .9f);
        lastVX = ax;
        Look.Anten = aX;
        Cur.Toward(p, 1 - (float)Math.Exp(-Moves.Fast(an) * dt));
        float keep = Cur[Pose.Roll];
        if (Held)
            Cur[Pose.Roll] = Swing;
        else if (Air && !guided && !Glide)
            Cur[Pose.Roll] = Spin + p[Pose.Roll];
        TickBits(dt);
        bool planted = !Held && !(Air && !guided) && !Climbing && Anim != "climb" && Anim != "wallhit" && Anim != "cartwheel";
        Fig.Draw(Cur, Look, Bits, planted);
    }
    float aX, aVX;

    void TickHeld(float dt) {
        float ox = X, k = 1 - (float)Math.Exp(-14 * dt);
        grabDX -= grabDX * k;
        grabDY -= grabDY * k;
        X = grabX + grabDX;
        Y = grabY + 43 * Scale + grabDY;
        float v = (X - ox) / dt, acc = Cl((v - holdV) / dt, -60000, 60000);
        holdV = v;
        SwingV += (-(float)Math.Sin(Swing) * 62 + (float)Math.Cos(Swing) * acc * .0022f - SwingV * 2.2f) * dt;
        Swing = Cl(Swing + SwingV * dt, -1.35f, 1.35f);
        Set("held");
        if (T > 7 && T - dt <= 7)
            Speak(Pick("You can put me down now.", "I have legs, you know.", "Is this fun for you?"), false);
    }

    void TickAir(float dt) {
        if (guided) {
            jumpT += dt;
            float q = Math.Min(1, jumpT / jumpLen);
            Surf s = leap ? null : Find(jid, jx);
            float ty = s != null ? s.Y : jy;
            VX = (jx - jx0) / jumpLen;
            X = jx0 + (jx - jx0) * q;
            float oy = Y;
            Y = jy0 + (ty - jy0) * q - 4 * jh * q * (1 - q);
            VY = (Y - oy) / dt;
            Set("jump");
            if (VX != 0)
                Face = Math.Sign(VX);
            if (q >= 1 && leap) {
                guided = false;
                leap = false;
                if (Find(jid, X) != null) {
                    Air = false;
                    Climbing = true;
                    hangId = jid;
                    On = -1;
                    VX = VY = 0;
                    Set("hang");
                    now = null;
                } else {
                    FallTop = Y;
                    Plan.Clear();
                    now = null;
                    Drop(VX * .3f, 60);
                }
                return;
            }
            if (q >= 1) {
                guided = false;
                if (s != null && Dist(s, X) < 8) {
                    Air = false;
                    On = jid;
                    left = s.Left;
                    Y = s.Y;
                    VX = VY = 0;
                    Set("land");
                    now = null;
                } else {
                    FallTop = Y;
                    Drop(VX * .3f, 60);
                }
            }
            return;
        }
        if (Glide && VY > 60) {
            VY += (150 * U - VY) * Math.Min(1, 5 * dt);
            VX *= 1 - 1.2f * dt;
            VX += (float)Math.Sin(Clock * 3) * 60 * dt;
            Set("glide");
        } else
            VY += GR * U * dt;
        float py = Y;
        X += VX * dt;
        Y += VY * dt;
        Spin += SpinV * dt;
        if (Y < FallTop)
            FallTop = Y;
        float m = 15 * U;
        if (!Glide && Anim != "wallhit")
            Set(Math.Abs(SpinV) > 1 ? "tumble" : "fall");
        if (Anim == "wallhit" && T > .3f)
            Set("tumble");
        if ((X < W.L + m && VX < 0) || (X > W.R - m && VX > 0)) {
            bool hard = Math.Abs(VX) > 520;
            X = Cl(X, W.L + m, W.R - m);
            if (hard) {
                Face = Math.Sign(VX);
                Set("wallhit");
                Emit("star", 4, 0xffe08a);
                Spin = 0;
            }
            VX *= -.42f;
            SpinV *= -.6f;
        }
        if (Y < W.T + 20 * U && VY < 0)
            VY *= -.3f;
        if (VY > 0) {
            Surf hit = null;
            foreach (Surf s in W.Surfs)
                if (py <= s.Y + 3 && Y >= s.Y && X > s.X0 - 5 * U && X < s.X1 + 5 * U && (hit == null || s.Y < hit.Y))
                    hit = s;
            if (hit == null && Y >= W.B)
                hit = new Surf { Y = W.B, Id = 0 };
            if (hit != null)
                Landed(hit);
        }
    }

    void Landed(Surf s) {
        float h = (s.Y - FallTop) / U, hard = Math.Abs(VX) / U;
        Y = s.Y;
        On = s.Id;
        left = s.Left;
        Air = false;
        bool gl = Glide;
        Glide = false;
        float side = VX;
        VX = VY = 0;
        Spin = 0;
        SpinV = 0;
        Cur[Pose.Roll] = 0;
        Plan.Clear();
        now = null;
        if (Math.Abs(side) > 60)
            Face = Math.Sign(side);
        bool byHand = Clock - dropClock < 4;
        if (gl) {
            Do("tada");
            if (byHand && Chance(.7f))
                Speak(Pick("Came prepared.", "Ten out of ten landing.", "Nice try. I have an umbrella."), false);
            return;
        }
        if (hard > 900)
            h += 200;
        if (h < 90) {
            Do("land");
            if (byHand && Chance(.12f))
                Speak(Pick("Thanks for the lift.", "Okay, here works."), false);
        } else if (h < 240) {
            Do("land");
            Emit("puff", 3, 0xbdeed6);
        } else if (h < 440) {
            Do("thud");
            Emit("puff", 5, 0xbdeed6);
            Then(delegate {
                if (byHand && Chance(.55f))
                    Speak(Pick("Oof. My knees.", "A little warning next time?", "Gentle! I'm pixels, not rubber."), false);
            });
            Do("shake");
        } else {
            bool big = h > 640;
            Do("splat");
            Emit("puff", 7, 0xbdeed6);
            Emit("star", 4, 0xffe08a);
            Do("getup");
            if (big)
                Do("dizzy");
            else
                Do("brush");
            Then(delegate {
                if (!byHand)
                    return;
                Speak(drops >= 4 ? Pick("Are you DONE?", "That's it. I'm telling your keyboard.",
                                        "Drop me again and I'm closing your tabs.")
                      : big ? Pick("I saw my whole life. It was all your browser tabs.", "Why would you do that? WHY?",
                                   "Everything is spinning. Is that you, or two of you?", "From the top of the screen? Really?")
                            : Pick("Ow. Rude.", "I felt that in my antenna.", "I'm fine. Emotionally, less so."),
                      true);
            });
            Do(drops >= 4 ? "tantrum" : big ? "facepalm" : "shake");
        }
    }

    void TickGround(float dt) {
        if (Climbing && hangId != 0 && Find(hangId, X) == null) {
            Plan.Clear();
            now = null;
            Climbing = false;
            hangId = 0;
            Drop(0, 0);
            Emit("bang", 1, 0xffd0bf);
            if (Chance(.3f))
                Speak(Pick("Hey, I was holding that!", "No scrolling while I'm up here!"), false);
            return;
        }
        if (On <= -1000 && !Climbing) {
            bool m = Math.Abs(W.MouseX - X) < 34 * U && Math.Abs(W.MouseY - Y + 45 * U) < 70 * U;
            hoverT = m ? hoverT + dt : 0;
            if (hoverT > 4) {
                hoverT = 0;
                Plan.Clear();
                now = null;
                GoTo(0, Cl(X + (Chance(.5f) ? 200 : -200) * U, W.L + 30 * U, W.R - 30 * U));
            }
        }
        if (Offstage) {
            On = 0;
            Y = W.B;
            left = W.L;
            if (X > W.L + 18 * U && X < W.R - 18 * U)
                Offstage = false;
        }
        if (!Climbing && !Offstage) {
            Surf s = null;
            foreach (Surf q in W.Surfs)
                if (q.Id == On && X > q.X0 - 9 * U - Math.Abs(q.Left - left) && X < q.X1 + 9 * U + Math.Abs(q.Left - left)) {
                    s = q;
                    break;
                }
            if (s == null)
                foreach (Surf q in W.Surfs)
                    if (Math.Abs(q.Y - Y) < 5 && X > q.X0 - 4 && X < q.X1 + 4) {
                        s = q;
                        On = q.Id;
                        left = q.Left;
                        break;
                    }
            if (s == null) {
                bool was = On != 0;
                Plan.Clear();
                now = null;
                Mode = Mode == "listen" ? Mode : "";
                bool sl = asleep;
                asleep = false;
                Drop(0, 0);
                if (was && (sl || Chance(.35f)))
                    Speak(
                        sl ? "WHA- I was sleeping there!"
                           : Pick("Hey! I was standing on that.", "Warn me before you do that!", "And the floor is gone. Cool."),
                        false);
                return;
            }
            if (s.Left != left) {
                X += s.Left - left;
                left = s.Left;
            }
            Y = s.Y;
        }
        VX = 0;
        VY = 0;
        if (Mode != "") {
            if (Climbing) {
            } else if (now == null || now.K != "go") {
                Plan.Clear();
                now = null;
                Set(Mode);
                return;
            }
        }
        if (now == null && Plan.Count > 0) {
            now = Plan[0];
            Plan.RemoveAt(0);
            StartAct();
        }
        if (now != null) {
            RunAct(dt);
            return;
        }
        if (Talk > 0 && !asleep && Show == "video" && seated) {
            if (Anim != "glance")
                Set("glance");
            return;
        }
        if (Talk > 0 && !asleep && Anim != "sit" && Solo == "" && Anim != "work") {
            Set("talk");
            return;
        }
        if (Anim == "talk")
            Set("idle");
        Idle(dt);
    }

    void StartAct() {
        switch (now.K) {
        case "do":
            Anim = "";
            Set(now.S);
            if (now.S == "lift" || now.S == "splat")
                bitT = 0;
            break;
        case "leap":
            jx0 = X;
            jy0 = Y;
            jx = now.X;
            jy = now.Y;
            jid = now.Id;
            jh = 30 * U + Math.Abs(jx - jx0) * .05f;
            jumpLen = .38f + (float)Math.Sqrt(Math.Abs(jy - jy0) + Math.Abs(jx - jx0) * .5f) * .018f / (float)Math.Sqrt(U);
            jumpT = 0;
            Air = true;
            guided = true;
            leap = true;
            Climbing = false;
            hangId = 0;
            if (jx != jx0)
                Face = Math.Sign(jx - jx0);
            Anim = "";
            Set("jump");
            break;
        case "dip": {
            Surf d = Find(now.Id, X);
            if (d == null) {
                now = null;
                return;
            }
            Climbing = true;
            hangId = now.Id;
            On = -1;
            Y = HangY(d);
            Anim = "";
            Set("hang");
            break;
        }
        case "hold":
            hangId = now.Id;
            Anim = "";
            Set("hang");
            break;
        case "sit":
            Anim = "";
            Set("sit");
            break;
        case "jump":
            leap = false;
            hangId = 0;
            jx0 = X;
            jy0 = Y;
            Surf s = Find(now.Id, now.X);
            jx = now.X;
            jy = s != null ? s.Y : now.Y;
            jid = now.Id;
            jh = 46 * U + Math.Max(0, jy0 - jy) * .28f + Math.Abs(jx - jx0) * .06f;
            jumpLen = .40f + (float)Math.Sqrt(Math.Abs(jy - jy0) + Math.Abs(jx - jx0) * .5f) * .021f / (float)Math.Sqrt(U);
            jumpT = 0;
            Air = true;
            guided = true;
            Climbing = false;
            Face = Math.Sign(jx - jx0);
            Anim = "";
            Set("jump");
            break;
        case "climb":
            Climbing = true;
            On = -1;
            Face = now.T;
            Anim = "";
            Set("climb");
            break;
        }
    }
    void RunAct(float dt) {
        Act a = now;
        bool done = false;
        switch (a.K) {
        case "walk": {
            float g = a.X - X, ag = Math.Abs(g);
            bool run = ag > 300 * U || Anim == "run" && ag > 40 * U;
            float v = (run ? HasBoard && !Carry ? 420 : 330 : 105) * U;
            if (ag <= v * dt + .5f) {
                X = a.X;
                done = true;
                Set("idle");
            } else {
                Face = Math.Sign(g);
                Set(run ? "run" : "walk");
                VX = Face * v;
                X += VX * dt;
                if (run && bitT < 0) {
                    bitT = .22f;
                    Emit("puff", 1, 0x8fcfb0);
                }
            }
            break;
        }
        case "climb":
            Set("climb");
            Y -= 170 * U * dt;
            if (Y <= a.Y) {
                Y = a.Y;
                done = true;
            }
            break;
        case "do": {
            float L = a.S == "crouch" ? .15f : a.S == "stomp" ? .95f : Moves.Length(a.S);
            if (a.S == "pullup" && hangId != 0) {
                Surf s = Find(hangId, X);
                if (s != null)
                    Y = HangY(s) - (HangY(s) - s.Y) * Math.Min(1, T / .42f);
            }
            if (a.S == "cartwheel" && Offstage)
                X += Face * 210 * U * dt;
            else if (a.S == "cartwheel") {
                X = Cl(X + Face * 210 * U * dt, W.L + 16 * U, W.R - 16 * U);
                if (On != 0) {
                    Surf s = Find(On, X);
                    if (s != null)
                        X = Cl(X, s.X0 + 12 * U, s.X1 - 12 * U);
                }
            }
            if (L == 0)
                L = a.S == "sit" ? 30 : 1.5f;
            Effects(a.S);
            if (T >= L) {
                done = true;
                if (Plan.Count == 0)
                    Set(Show == "video" && seated && Sits(a.S) ? "watch"
                        : Show == "focus" && seated            ? "work"
                        : Solo != ""                           ? Solo
                                                               : "idle");
            }
            break;
        }
        case "dip":
            done = true;
            break;
        case "hold":
            Set("hang");
            if (T >= a.T)
                done = true;
            break;
        case "sit":
            Set("sit");
            if (T >= a.T) {
                done = true;
                Set("idle");
            }
            break;
        case "hop":
            if (T > .5f && Anim == "stomp" || Anim != "stomp") {
                if (Anim != "stomp") {
                    Anim = "";
                    Set("stomp");
                } else if (T > .95f) {
                    done = true;
                    Set("idle");
                }
            }
            break;
        case "sneak":
        case "shimmy": {
            float g = a.X - X, v = (a.K == "sneak" ? 48 : 58) * U;
            Set(a.K);
            if (Math.Abs(g) <= v * dt + .5f) {
                X = a.X;
                done = true;
                if (a.K == "sneak")
                    Set("idle");
            } else {
                Face = Math.Sign(g);
                X += Face * v * dt;
            }
            break;
        }
        case "top": {
            Surf s = Find(a.Id, X);
            if (s != null) {
                Climbing = false;
                hangId = 0;
                On = s.Id;
                left = s.Left;
                Y = s.Y;
                Set("idle");
            }
            done = true;
            break;
        }
        case "wait":
            a.T -= dt;
            if (a.T <= 0)
                done = true;
            break;
        case "go":
            done = true;
            now = null;
            if (a.Go != null)
                a.Go();
            return;
        }
        if (done && now == a)
            now = null;
        if (now == null)
            next = Energy == 0 ? R(3, 8) : R(.5f, 2.6f);
    }

    void Effects(string s) {
        if (bitT > 0)
            return;
        if (s == "dizzy") {
            bitT = .4f;
            Emit("star", 1, 0xffe08a);
        } else if (s == "dance" || s == "sing" || s == "guitar" || s == "disco" || s == "floss" || s == "headbang") {
            bitT = .5f;
            Emit("note", 1, 0x7dffc0);
        } else if (s == "munch") {
            bitT = R(.8f, 1.9f);
            if (Chance(.4f))
                Emit("corn", 1, 0xfff2c4);
        } else if (s == "eat") {
            bitT = .42f;
            Emit("corn", 1, 0xf7fbf9);
        } else if (s == "love") {
            bitT = .28f;
            Emit("heart", 1, 0xff8fa8);
        } else if (s == "lift" && T > 2 && T < 5.2f || s == "jacks" && T > 2.6f) {
            bitT = .45f;
            Emit("drop", 1, 0x9adcff);
        } else if (s == "tantrum") {
            bitT = .2f;
            Emit("puff", 1, 0xbdeed6);
        }
    }

    // Left alone, he keeps himself busy. Mostly calm, so he isn't distracting.
    long wantFront, seenFront;
    float frontT, sitT;
    void Idle(float dt) {
        bool hiding = Clock < HideUntil, stay = Clock < StayUntil;
        if (W.Away > 240 && !asleep && Solo == "" && Show != "video" && Show != "focus" && (Show == "" || W.Away > 1500)) {
            asleep = true;
            Set("sleep");
        }
        if (asleep) {
            Set("sleep");
            if (bitT < 0) {
                bitT = 1.5f;
                Emit("z", 1, 0xbdeed6);
            }
            if (W.Away < 3 && T > 5) {
                asleep = false;
                Do("startle");
                Do("stretch");
                Then(delegate {
                    if (Chance(.5f))
                        Speak(Pick("I wasn't asleep. I was thinking with my eyes closed.",
                                   "You're back! I guarded everything. Mostly.", "Five more minutes... fine."),
                              false);
                });
            }
            return;
        }
        if (Solo != "") {
            asleep = false;
            Set(Solo);
            return;
        }
        if (Show != "" && !asleep && (Show == "video" || Show == "focus" || W.Front == seenFront) && Enjoy(dt))
            return;
        if (W.Front != seenFront) {
            seenFront = W.Front;
            frontT = 0;
        } else
            frontT += dt;
        if (frontT > .9f && wantFront != seenFront) {
            wantFront = seenFront;
            if (!hiding && !stay && wantFront != 0) {
                Follow(wantFront);
                return;
            }
        }
        if (Anim == "sit") {
            sitT -= dt;
            if (sitT < 0) {
                Do("land");
                next = R(4, 9);
            }
            return;
        }
        if (Anim != "idle")
            Set("idle");
        next -= dt;
        if (next > 0) {
            if (Chance(dt * .5f))
                Face = R(-1, 1);
            return;
        }
        bool calm = Energy == 0;
        next = calm ? R(7, 18) : R(1.2f, 4.5f);
        if (hiding || Quiet) {
            Set("sit");
            sitT = 40;
            return;
        }
        Surf s = Find(On, X);
        if (s == null)
            return;
        float a = Math.Max(s.X0, W.L) + 22 * U, b = Math.Min(s.X1, W.R) - 22 * U;
        if (!calm && !stay && Clock > exploreAt && Look4 != null) {
            exploreAt = Clock + R(16, 34);
            Do("curious");
            Look4();
            return;
        }
        // the mouse stopped somewhere close: go and see what it is
        if (!calm && !stay && Clock > chaseAt && W.Away > 1.5f && On == 0 && Math.Abs(W.MouseX - X) < 620 * U &&
            W.MouseY > W.B - 420 * U) {
            chaseAt = Clock + R(35, 80);
            float mx = Cl(W.MouseX + (W.MouseX > X ? -34 : 34) * U, a, b);
            Walk(mx);
            Then(delegate { Face = W.MouseX > X ? 1 : -1; });
            Do("curious");
            if (W.MouseY > W.B - 150 * U)
                Do("poke");
            else
                Plan.Add(new Act("hop"));
            return;
        }
        double r = rnd.NextDouble();
        if (calm) {
            if (r < .3 && !stay && b > a)
                Walk(Cl(X + R(-260, 260) * U, a, b));
            else if (r < .6) {
                Set("sit");
                sitT = R(12, 32);
            } else
                Do(Pick("sip", "type", "stretch", "yawn", "inspect", "read"));
            return;
        }
        if (r < .42 && b > a && !stay) {
            float to = Cl(X + (Chance(.5f) ? 1 : -1) * R(120, 560) * U, a, b);
            if (Math.Abs(to - X) < 60 * U)
                to = Cl(X < (a + b) / 2 ? X + 300 * U : X - 300 * U, a, b);
            if (Chance(.18f))
                Plan.Add(new Act("sneak") { X = Cl(to, X - 180 * U, X + 180 * U) });
            else
                Walk(to);
            if (Chance(.6f))
                Do(Pick("curious", "inspect", "lookdown", "poke", "peek", "shrug", "wave"));
            if (Chance(.25f))
                Plan.Add(new Act("hop"));
        } else if (r < .50) {
            Face = X < (a + b) / 2 ? 1 : -1;
            if (b - a > 260 * U) {
                Do("cartwheel");
                if (Chance(.4f))
                    Do("cartwheel");
                if (Chance(.4f))
                    Do("tada");
            } else
                Do("spin");
        } else if (r < .57) {
            Plan.Add(new Act("hop"));
            Plan.Add(new Act("hop"));
        } else if (r < .66) {
            Set("sit");
            sitT = R(5, 13);
        } else if (r < .72)
            Do("sip");
        else if (r < .77)
            Do("type");
        else if (r < .81)
            Do("stretch");
        else if (r < .84)
            Do("yawn");
        else if (r < .88)
            Do("lift");
        else if (r < .92)
            Do("dance");
        else if (r < .94)
            Do("jacks");
        else if (r < .97)
            Do("spin");
        else
            Do("sing");
    }
    void Follow(long id) {
        float x = R(.25f, .8f);
        Surf s = Find(id, X);
        if (s != null && id != 0) {
            if (GoTo(id, Cl(X, s.X0 + 30 * U, s.X1 - 90 * U) + R(-40, 40) * U))
                Do(Pick("inspect", "nod", "wave", "stretch"));
        } else {
            if (On != 0 && Find(On, X) == null)
                return;
            if (Chance(.55f)) {
                GoTo(0, W.L + (W.R - W.L) * x);
                Do(Pick("inspect", "peek", "nod", "think"));
            }
        }
    }

    // ---------- floating symbols ----------
    public void Emit(string kind, int n, int col) {
        for (int i = 0; i < n; i++) {
            Bit b = new Bit();
            b.Kind = kind;
            b.Col = col;
            b.Life = 1.1f;
            float hx = Fig.HeadX == 0 ? 60 : Fig.HeadX, hy = Fig.HeadX == 0 ? 50 : Fig.HeadY;
            if (kind == "corn") {
                b.X = 60 + R(-6, 6);
                b.Y = 74;
                b.VX = R(-34, 34);
                b.VY = R(-62, -30);
                b.Life = .9f;
            } else if (kind == "puff") {
                b.X = 60 + R(-8, 8);
                b.Y = 92;
                b.VX = R(-34, 34);
                b.VY = R(-16, -4);
                b.Life = .45f;
            } else if (kind == "star") {
                b.X = hx + R(-14, 14);
                b.Y = hy - 12;
                b.VX = R(-40, 40);
                b.VY = R(-34, -10);
                b.Life = .8f;
            } else if (kind == "drop") {
                b.X = hx + (Chance(.5f) ? -15 : 15);
                b.Y = hy - 6;
                b.VX = Math.Sign(b.X - hx) * 12;
                b.VY = 8;
                b.Life = .7f;
            } else if (kind == "z") {
                b.X = hx + 13;
                b.Y = hy - 12;
                b.VX = 5;
                b.VY = -9;
                b.Life = 2.4f;
            } else if (kind == "rock" || kind == "paper" || kind == "scissors") {
                b.X = hx + 24;
                b.Y = hy - 14;
                b.VY = -3;
                b.Life = 2.4f;
            } else if (kind == "bang" || kind == "what" || kind == "bulb") {
                b.X = hx + 17;
                b.Y = hy - 14;
                b.VY = -5;
                b.Life = 1f;
            } else {
                b.X = hx + R(-18, 18);
                b.Y = hy - 13;
                b.VX = R(-7, 7);
                b.VY = -20;
                b.Life = 1.3f;
            }
            Bits.Add(b);
        }
    }
    void TickBits(float dt) {
        for (int i = Bits.Count - 1; i >= 0; i--) {
            Bit b = Bits[i];
            b.T += dt;
            b.X += b.VX * dt;
            b.Y += b.VY * dt;
            if (b.Kind == "puff" || b.Kind == "star") {
                b.VX *= 1 - 3 * dt;
            }
            if (b.Kind == "drop")
                b.VY += 90 * dt;
            if (b.Kind == "corn")
                b.VY += 150 * dt;
            if (b.T > b.Life)
                Bits.RemoveAt(i);
        }
    }
}
}
