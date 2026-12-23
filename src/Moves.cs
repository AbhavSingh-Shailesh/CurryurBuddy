// Every way he can move. Each move writes a pose for a moment in time; the engine blends between them.
using System;

namespace Curry {
class Moves {
    static float S(double x) { return (float)Math.Sin(x); }
    static float C(double x) { return (float)Math.Cos(x); }
    static float Sm(float a, float b, float x) {
        x = (x - a) / (b - a);
        x = x < 0 ? 0 : x > 1 ? 1 : x;
        return x * x * (3 - 2 * x);
    }
    static float Bump(float a, float b, float x) { return Sm(a, (a + b) / 2, x) * (1 - Sm((a + b) / 2, b, x)); }
    static void Arms(Pose p, float s, float r, float e) {
        p[Pose.ALs] = p[Pose.ARs] = s;
        p[Pose.ALr] = p[Pose.ARr] = r;
        p[Pose.ALe] = p[Pose.ARe] = e;
    }
    static void Legs(Pose p, float s, float k) {
        p[Pose.LLs] = p[Pose.LRs] = s;
        p[Pose.LLk] = p[Pose.LRk] = k;
    }
    static void Crouch(Pose p, float d) {
        Legs(p, d * .95f, d * 1.75f);
        p[Pose.Bend] = d * .35f;
    }

    // How long the one-shot moves last. 0 means it goes on until something else happens.
    public static float Length(string a) {
        switch (a) {
        case "stop":
            return 4.2f;
        case "hot":
            return 3.6f;
        case "shoot":
            return 1.9f;
        case "reveal":
            return 2.4f;
        case "drop":
            return .7f;
        case "pickup":
            return .5f;
        case "coffee":
            return 5f;
        case "faint":
            return 2.6f;
        case "munch":
            return 3.4f;
        case "glance":
            return 2.6f;
        case "chuckle":
            return 2f;
        case "scare":
            return 1.1f;
        case "glasses":
            return 2f;
        case "guitar":
            return 6.5f;
        case "disco":
            return 6f;
        case "floss":
            return 5.5f;
        case "headbang":
            return 4.5f;
        case "wave":
            return 2.4f;
        case "stretch":
            return 3f;
        case "spin":
            return 1.1f;
        case "dance":
            return 6f;
        case "lift":
            return 6.5f;
        case "sip":
            return 4.2f;
        case "type":
            return 7f;
        case "inspect":
            return 4.5f;
        case "cheer":
            return 2f;
        case "clap":
            return 2.2f;
        case "facepalm":
            return 2.6f;
        case "shrug":
            return 1.9f;
        case "nod":
            return 1.3f;
        case "shake":
            return 1.4f;
        case "point":
            return 2.2f;
        case "tantrum":
            return 2.4f;
        case "laugh":
            return 2.4f;
        case "press":
            return .7f;
        case "land":
            return .45f;
        case "thud":
            return .9f;
        case "splat":
            return 1.7f;
        case "getup":
            return 1.25f;
        case "dizzy":
            return 3f;
        case "brush":
            return 1.9f;
        case "bow":
            return 2f;
        case "startle":
            return .8f;
        case "sing":
            return 6f;
        case "jacks":
            return 4.8f;
        case "yawn":
            return 2.6f;
        case "wallhit":
            return .55f;
        case "love":
            return 2.2f;
        case "tada":
            return 1.8f;
        case "peek":
            return 3.4f;
        case "read":
            return 4.6f;
        case "eat":
            return 3.4f;
        case "curious":
            return 2.6f;
        case "cartwheel":
            return .8f;
        case "lookdown":
            return 2.4f;
        case "poke":
            return 1.5f;
        case "hangout":
            return 2.8f;
        case "pullup":
            return .45f;
        case "slip":
            return .7f;
        }
        return 0;
    }

    // fast = how quickly he snaps into the move
    public static float Fast(string a) {
        switch (a) {
        case "land":
        case "splat":
        case "press":
        case "wallhit":
        case "startle":
        case "thud":
            return 34;
        case "walk":
        case "run":
        case "climb":
        case "fall":
        case "tumble":
        case "jump":
        case "held":
            return 18;
        case "sleep":
        case "sit":
            return 6;
        case "hang":
        case "shimmy":
        case "hangout":
        case "pullup":
        case "slip":
        case "cartwheel":
            return 20;
        }
        return 12;
    }

    // f: facing, -1 left, 0 you, 1 right.  sp: speed.  ph: step counter.
    public static void Set(string a, float t, Pose p, Look k, float f, float ph, float vy, float clock) {
        p.Clear();
        k.Eyes = "open";
        k.Mouth = "smile";
        k.Prop = "";
        k.PropT = t;
        k.Glow = k.Glasses = k.Phones = k.Corn = k.Snorkel = false;
        float br = S(clock * 2.1);
        p[Pose.Squash] = 1 + br * .012f;
        p[Pose.HRoll] = S(clock * .7) * .04f;
        p[Pose.ALr] = p[Pose.ARr] = .18f + br * .03f;
        switch (a) {
        case "idle":
            p[Pose.Yaw] = f * .5f;
            p[Pose.LLr] = p[Pose.LRr] = .06f;
            break;
        case "walk":
        case "run":
        case "sneak": {
            bool run = a == "run", sn = a == "sneak";
            float q = run ? 1.05f : sn ? .5f : .72f;
            p[Pose.Yaw] = f * 1.05f;
            for (int s = 0; s < 2; s++) {
                float o = ph + s * (float)Math.PI, sw = S(o);
                p[s == 0 ? Pose.LLs : Pose.LRs] = sw * q + (sn ? .5f : .1f);
                p[s == 0 ? Pose.LLk : Pose.LRk] = Math.Max(0, C(o)) * (run ? 1.7f : 1.15f) + (sn ? .9f : .08f);
                p[s == 0 ? Pose.ALs : Pose.ARs] = -sw * (run ? 1.2f : .75f);
                p[s == 0 ? Pose.ALe : Pose.ARe] = run ? 1.5f : sn ? 1.7f : .5f;
            }
            p[Pose.Lift] = Math.Abs(S(ph)) * (run ? 2.6f : 1f);
            p[Pose.Bend] = run ? .34f : sn ? .4f : .07f;
            p[Pose.Roll] = S(ph) * (run ? .05f : .075f);
            p[Pose.HRoll] = -S(ph) * .07f;
            p[Pose.HPitch] = run ? -.15f : S(ph * 2) * .04f;
            if (sn) {
                k.Eyes = "squint";
                k.Mouth = "smirk";
                p[Pose.HYaw] = S(t * 1.5) * .5f;
            }
            if (run)
                k.Mouth = "grin";
            break;
        }
        case "climb": {
            p[Pose.Yaw] = f * 2.45f;
            for (int s = 0; s < 2; s++) {
                float o = S(ph + s * Math.PI);
                p[s == 0 ? Pose.ALs : Pose.ARs] = 2.35f + o * .55f;
                p[s == 0 ? Pose.ALe : Pose.ARe] = .35f - o * .3f;
                p[s == 0 ? Pose.LLs : Pose.LRs] = .85f - o * .5f;
                p[s == 0 ? Pose.LLk : Pose.LRk] = 1.35f - o * .4f;
            }
            p[Pose.Roll] = S(ph) * .09f;
            p[Pose.HPitch] = -.45f;
            p[Pose.HYaw] = -f * .7f;
            k.Mouth = "flat";
            break;
        }
        // movie night: on the floor with his back to you, popcorn next to him
        case "watch":
        case "munch":
        case "glance":
        case "chuckle":
        case "scare": {
            float d = f < 0 ? -1 : 1;
            k.Side = d;
            k.Glasses = true;
            k.Prop = "popcorn";
            k.Mouth = "smile";
            p[Pose.Yaw] = d * 2.62f;
            p[Pose.LLs] = p[Pose.LRs] = 1.42f;
            p[Pose.LLk] = .35f;
            p[Pose.LRk] = .15f;
            p[Pose.LLr] = p[Pose.LRr] = .22f;
            p[Pose.Bend] = -.1f + br * .015f;
            p[Pose.HPitch] = -.2f;
            p[Pose.HRoll] = S(clock * .5) * .07f;
            Arms(p, -.45f, .3f, .1f);
            int As = d < 0 ? Pose.ALs : Pose.ARs;
            if (a == "munch") {
                float u = t % 1.7f, dip = Bump(0, .7f, u), eat = Sm(.55f, .9f, u) * (1 - Sm(1.2f, 1.6f, u));
                p[As] = .1f + eat * 1.0f;
                p[As + 1] = .3f + .75f * dip * (1 - eat) + 1.0f * eat;
                p[As + 2] = .15f + 1.75f * eat;
                p[Pose.HYaw] = d * .35f * eat;
                k.Corn = u > .4f && u < 1.1f;
                p[Pose.HPitch] = -.2f + (u > 1.05f ? S(u * 22) * .05f : 0);
            }
            if (a == "glance") {
                float q = Sm(0, .3f, t);
                p[Pose.Yaw] = d * (2.62f - .75f * q);
                p[Pose.HYaw] = -d * 1.5f * q;
                p[Pose.HPitch] = -.02f;
                p[Pose.HRoll] = -d * .12f * q;
                k.Mouth = "grin";
            }
            if (a == "chuckle") {
                p[Pose.Bend] = -.12f + S(t * 21) * .05f;
                p[Pose.HPitch] = -.35f + S(t * 21) * .06f;
                p[Pose.Squash] = 1 + S(t * 21) * .02f;
            }
            if (a == "scare") {
                float q = Bump(0, .6f, t);
                p[Pose.Lift] = 11 * q;
                Arms(p, 1.2f, 1.5f, .3f);
                p[Pose.LLr] = p[Pose.LRr] = .5f;
                p[Pose.HPitch] = -.3f;
                p[Pose.Squash] = 1.08f;
            }
            break;
        }
        case "glasses": {
            float q = Sm(0, .45f, t) * (1 - Sm(1f, 1.35f, t));
            p[Pose.Yaw] = f * .25f;
            Arms(p, 1.5f * q, -.12f * q + .1f, 1.15f * q);
            p[Pose.Reach] = 1 + .4f * q;
            k.Glasses = t > .5f;
            k.Mouth = t > 1f ? "grin" : "smile";
            if (t > 1.1f) {
                p[Pose.HRoll] = .2f;
                p[Pose.ARs] = .5f;
                p[Pose.ARe] = 1.3f;
            }
            break;
        }
        // studying, working, playing
        case "work": {
            p[Pose.Yaw] = .5f;
            p[Pose.LLs] = p[Pose.LRs] = 1.35f;
            p[Pose.LLk] = p[Pose.LRk] = 1.3f;
            p[Pose.LLr] = p[Pose.LRr] = .1f;
            p[Pose.Bend] = .1f;
            float q = S(clock * .23);
            bool th = q > .72f;
            Arms(p, 1.15f, .02f, .5f);
            if (!th) {
                p[Pose.ALs] += S(clock * 13) * .1f;
                p[Pose.ARs] += S(clock * 13 + 1.7) * .1f;
                p[Pose.HPitch] = .16f;
                p[Pose.HYaw] = S(clock * .9) * .12f;
            } else {
                p[Pose.ARs] = 1.3f;
                p[Pose.ARe] = 1.75f;
                p[Pose.HPitch] = -.12f;
                p[Pose.HRoll] = .16f;
                p[Pose.HYaw] = .25f;
            }
            k.Eyes = th ? "open" : "unamused";
            k.Mouth = "flat";
            k.Prop = "desk";
            break;
        }
        case "stop": {
            p[Pose.Yaw] = f * .3f;
            float q = Sm(0, .3f, t);
            p[Pose.ARs] = 1.1f * q;
            p[Pose.ARr] = .5f * q;
            p[Pose.ARe] = .7f;
            p[Pose.ALs] = -.1f;
            p[Pose.ALr] = .75f;
            p[Pose.ALe] = 1.5f;
            p[Pose.HPitch] = .06f;
            p[Pose.HYaw] = S(t * 9) * .16f * Bump(.6f, 1.8f, t);
            p[Pose.LRs] = Math.Max(0, S(t * 12)) * .25f;
            k.Eyes = "angry";
            k.Mouth = "flat";
            k.Prop = "stop";
            break;
        }
        case "ask": {
            p[Pose.Yaw] = f * .35f;
            Arms(p, 1.05f, -.05f, .75f);
            k.Side = f * .35f;
            p[Pose.HPitch] = -.05f;
            p[Pose.HRoll] = S(clock * 1.3) * .1f;
            k.Prop = "card";
            k.Mouth = "smile";
            break;
        }
        case "hot": {
            p[Pose.Yaw] = f * .3f;
            p[Pose.Bend] = .14f + S(t * 6) * .04f;
            p[Pose.HPitch] = -.1f;
            float q = Bump(.3f, 1.6f, t) + Bump(1.9f, 3.2f, t);
            p[Pose.ARs] = .3f + 2.0f * q;
            p[Pose.ARe] = .4f + 1.1f * q;
            p[Pose.HRoll] = S(t * 5) * .12f * q;
            p[Pose.ALs] = .1f;
            k.Eyes = "sad";
            k.Mouth = S(t * 6) > 0 ? "big" : "mid";
            break;
        }
        case "shoot": {
            float b = Math.Abs(S(t * Math.PI / .6));
            p[Pose.Yaw] = f * .4f;
            p[Pose.ARs] = .5f + b * .9f;
            p[Pose.ARe] = 1.0f + b * .5f;
            p[Pose.ALs] = .7f;
            p[Pose.ALe] = 1.5f;
            p[Pose.Squash] = 1 + b * .04f;
            k.Eyes = "squint";
            k.Mouth = "smirk";
            break;
        }
        case "reveal": {
            float q = Sm(0, .12f, t);
            p[Pose.Yaw] = f * .4f;
            p[Pose.ARs] = 1.6f * q;
            p[Pose.ARe] = .1f;
            p[Pose.Reach] = 1.15f;
            p[Pose.Bend] = .08f;
            p[Pose.ALs] = -.2f;
            p[Pose.ALr] = .6f;
            k.Eyes = "wide";
            k.Mouth = "grin";
            break;
        }
        case "pickup":
            Crouch(p, .8f * Bump(0, .5f, t));
            p[Pose.Yaw] = f * .9f;
            p[Pose.ARs] = 1.1f;
            k.Eyes = "happy";
            break;
        case "drop": {
            p[Pose.Yaw] = f * .8f;
            p[Pose.ARs] = 1.4f;
            p[Pose.Bend] = .2f;
            k.Eyes = "happy";
            k.Mouth = "grin";
            break;
        }
        case "wait": {
            float b = Math.Abs(S(clock * 6));
            p[Pose.Yaw] = f * .5f;
            p[Pose.Lift] = b * 5;
            p[Pose.Squash] = .97f + b * .05f;
            Arms(p, .7f, .5f, 1.3f);
            k.Eyes = "happy";
            k.Mouth = "grin";
            break;
        }
        case "coffee": {
            float q = Bump(1.2f, 3f, t);
            p[Pose.Yaw] = .2f;
            p[Pose.ARs] = .75f + .75f * q;
            p[Pose.ARe] = 1.2f + .45f * q;
            p[Pose.HPitch] = -.18f * q;
            p[Pose.ALs] = -.1f;
            p[Pose.ALr] = .7f;
            p[Pose.ALe] = 1.4f;
            k.Eyes = q > .4f ? "closed" : "sleepy";
            k.Prop = "mug";
            break;
        }
        case "faint": {
            float q = Sm(.5f, 1f, t);
            p[Pose.Yaw] = .3f;
            p[Pose.Pivot] = 0;
            p[Pose.Pitch] = -1.12f * q;
            p[Pose.ARs] = 2.2f;
            p[Pose.ARe] = 1.2f;
            p[Pose.LLr] = p[Pose.LRr] = .25f;
            k.Eyes = t < .5f ? "sad" : "x";
            k.Mouth = "frown";
            break;
        }
        case "skate": {
            p[Pose.Yaw] = f * 1.25f;
            Crouch(p, .28f + S(clock * 3) * .05f);
            p[Pose.LLs] += .22f;
            p[Pose.LRs] -= .3f;
            p[Pose.Bend] = .16f;
            p[Pose.Roll] = S(clock * 3) * .06f;
            p[Pose.ALs] = .8f;
            p[Pose.ALr] = .7f;
            p[Pose.ARs] = -.8f;
            p[Pose.ARr] = .7f;
            p[Pose.ALe] = p[Pose.ARe] = .3f;
            k.Mouth = "grin";
            break;
        }
        // in the fish tank
        case "swim": {
            p[Pose.Yaw] = f * 1.35f;
            p[Pose.Pitch] = 1.15f;
            p[Pose.Pivot] = 12;
            p[Pose.HPitch] = -1.0f;
            float o = clock * 7;
            for (int s = 0; s < 2; s++) {
                float sw = S(o + s * Math.PI);
                p[s == 0 ? Pose.LLs : Pose.LRs] = sw * .5f;
                p[s == 0 ? Pose.LLk : Pose.LRk] = .25f + Math.Max(0, -sw) * .5f;
            }
            float a1 = clock * 3.5f;
            p[Pose.ALs] = 1.7f + S(a1) * 1.1f;
            p[Pose.ARs] = 1.7f + S(a1 + Math.PI) * 1.1f;
            p[Pose.ALr] = p[Pose.ARr] = .35f;
            p[Pose.ALe] = p[Pose.ARe] = .3f;
            p[Pose.Roll] = S(a1) * .06f;
            k.Snorkel = true;
            k.Mouth = "grin";
            break;
        }
        case "ride": {
            p[Pose.Yaw] = f * 1.1f;
            p[Pose.LLs] = p[Pose.LRs] = .55f;
            p[Pose.LLr] = p[Pose.LRr] = .75f;
            p[Pose.LLk] = p[Pose.LRk] = 1.1f;
            float b = S(clock * 7);
            p[Pose.Bend] = .08f - b * .08f;
            p[Pose.ARs] = 2.5f + b * .3f;
            p[Pose.ARr] = .3f;
            p[Pose.ARe] = .2f;
            p[Pose.ALs] = .95f;
            p[Pose.ALe] = .4f;
            p[Pose.HRoll] = b * .07f;
            k.Eyes = "happy";
            k.Mouth = b > 0 ? "big" : "grin";
            break;
        }
        case "feed": {
            p[Pose.Yaw] = f * .7f;
            float b = S(clock * 3.5);
            p[Pose.LLs] = S(clock * 7) * .35f;
            p[Pose.LRs] = -S(clock * 7) * .35f;
            p[Pose.LLk] = p[Pose.LRk] = .3f;
            p[Pose.ALs] = .8f;
            p[Pose.ALe] = 1.1f;
            p[Pose.ARs] = 1.1f + b * .7f;
            p[Pose.ARr] = .5f;
            p[Pose.ARe] = .5f - b * .4f;
            k.Prop = "flakes";
            k.Snorkel = true;
            k.Mouth = "smile";
            break;
        }
        case "hello": {
            p[Pose.Yaw] = f * .3f;
            p[Pose.LLs] = S(clock * 7) * .35f;
            p[Pose.LRs] = -S(clock * 7) * .35f;
            p[Pose.LLk] = p[Pose.LRk] = .3f;
            p[Pose.ALr] = .9f + S(clock * 3.5) * .2f;
            p[Pose.ARs] = .2f;
            p[Pose.ARr] = 2.5f + S(clock * 7) * .35f;
            k.Snorkel = true;
            k.Mouth = "grin";
            break;
        }
        // music
        case "groove": {
            p[Pose.Yaw] = f * .4f + S(clock * 1.7) * .15f;
            p[Pose.Roll] = S(clock * 3.4) * .06f;
            p[Pose.HRoll] = -S(clock * 3.4) * .16f;
            p[Pose.ALs] = p[Pose.ARs] = .55f;
            p[Pose.ALe] = p[Pose.ARe] = 1.2f;
            p[Pose.ALr] = .3f + S(clock * 3.4) * .12f;
            p[Pose.ARr] = .3f - S(clock * 3.4) * .12f;
            Legs(p, .12f, .22f);
            k.Eyes = S(clock * .8) > -.2 ? "happy" : "closed";
            break;
        }
        case "guitar": {
            float b = t * 9;
            p[Pose.Yaw] = f * .25f + S(t * 1.6) * .25f;
            p[Pose.Roll] = S(b / 2) * .08f;
            p[Pose.HPitch] = .1f + Math.Abs(S(b / 2)) * .25f;
            p[Pose.HRoll] = S(t * 2) * .2f;
            p[Pose.ALs] = 1.05f;
            p[Pose.ALr] = .65f + S(t * 2.3) * .14f;
            p[Pose.ALe] = .5f;
            p[Pose.ARs] = .75f + S(b * 2) * .22f;
            p[Pose.ARr] = -.05f;
            p[Pose.ARe] = 1.1f;
            p[Pose.LLr] = p[Pose.LRr] = .3f;
            Legs(p, .15f, .3f);
            k.Prop = "guitar";
            k.Eyes = S(t * 1.4) > 0 ? "closed" : "happy";
            k.Mouth = S(b / 2) > .3 ? "big" : "grin";
            break;
        }
        case "disco": {
            bool u = S(t * 7.4 / 2) > 0;
            float d = S(t * 7.4 / 4) > 0 ? 1 : -1;
            p[Pose.Yaw] = d * .35f;
            int A = d > 0 ? Pose.ARs : Pose.ALs;
            p[A] = .4f;
            p[A + 1] = u ? 2.35f : -.45f;
            p[A + 2] = u ? .05f : .9f;
            int B = d > 0 ? Pose.ALs : Pose.ARs;
            p[B] = .3f;
            p[B + 1] = .6f;
            p[B + 2] = 1.7f;
            p[Pose.Roll] = (u ? d : -d) * .13f;
            p[Pose.HYaw] = d * (u ? .35f : -.3f);
            p[Pose.HPitch] = u ? -.2f : .15f;
            p[Pose.LLr] = p[Pose.LRr] = .25f;
            k.Eyes = "happy";
            k.Mouth = "grin";
            break;
        }
        case "floss": {
            float b = t * 8.2f, q = S(b);
            p[Pose.ALr] = .35f + q * .75f;
            p[Pose.ARr] = .35f - q * .75f;
            p[Pose.ALs] = p[Pose.ARs] = S(b * .5) > 0 ? .45f : -.45f;
            p[Pose.ALe] = p[Pose.ARe] = .02f;
            p[Pose.Roll] = -q * .13f;
            p[Pose.HRoll] = q * .12f;
            p[Pose.LLr] = .15f - q * .1f;
            p[Pose.LRr] = .15f + q * .1f;
            Legs(p, .12f, .25f);
            k.Eyes = "open";
            k.Mouth = "flat";
            break;
        }
        case "headbang": {
            float q = S(t * 11);
            p[Pose.HPitch] = .15f + q * .5f;
            p[Pose.Bend] = .25f + q * .12f;
            p[Pose.ARs] = .4f;
            p[Pose.ARr] = 2.4f;
            p[Pose.ARe] = .1f;
            p[Pose.ALs] = .4f;
            p[Pose.ALe] = 1.2f;
            Legs(p, .25f, .45f);
            p[Pose.LLr] = p[Pose.LRr] = .3f;
            k.Eyes = "closed";
            k.Mouth = q > 0 ? "big" : "grin";
            break;
        }
        // holding on to a line of text with both hands
        case "hang":
        case "hangout":
        case "shimmy":
        case "slip": {
            bool go = a == "shimmy", sl = a == "slip";
            float sw = go ? S(ph) * .13f : S(clock * 2.6) * (a == "hangout" ? .26f : .1f);
            p[Pose.Pivot] = 40;
            p[Pose.Roll] = sw;
            p[Pose.Yaw] = go ? f * .5f : S(clock * .9) * .3f;
            p[Pose.Squash] = 1.05f;
            p[Pose.ALr] = p[Pose.ARr] = 2.62f;
            p[Pose.ALe] = p[Pose.ARe] = .05f;
            if (go) {
                p[Pose.ALr] += S(ph) * .28f;
                p[Pose.ARr] += S(ph) * .28f;
            }
            if (sl) {
                p[Pose.ARr] = .7f + S(clock * 26) * .5f;
                p[Pose.Roll] = .3f;
            }
            p[Pose.LLs] = .25f + S(clock * 3.1) * .4f;
            p[Pose.LRs] = .25f - S(clock * 3.1) * .4f;
            p[Pose.LLk] = .5f;
            p[Pose.LRk] = .6f;
            k.Eyes = sl ? "wide" : go ? "squint" : "open";
            k.Mouth = sl ? "o" : go ? "smirk" : "grin";
            break;
        }
        case "pullup": {
            float q = Sm(0, .4f, t);
            Arms(p, .4f * q, 2.5f - 1.9f * q, .4f + 1.2f * Bump(0, .45f, t));
            Legs(p, .9f * Bump(0, .45f, t), 1.6f * Bump(0, .45f, t));
            k.Eyes = "squint";
            k.Mouth = "flat";
            break;
        }
        case "eat": {
            float u = t % .85f, q = Bump(0, .85f, u);
            p[Pose.Yaw] = f * .3f;
            Arms(p, 1.05f + q * .3f, .06f, 1.0f + q * .25f);
            p[Pose.HPitch] = .1f + q * .28f;
            p[Pose.Bend] = .08f + q * .08f;
            k.Prop = "meal";
            k.Side = 0;
            k.Eyes = q > .5f ? "happy" : "wide";
            k.Mouth = q > .45f ? "flat" : "big";
            break;
        }
        case "read": {
            float q = (t % 1.5f) / 1.5f;
            p[Pose.Yaw] = f * .25f;
            p[Pose.ALs] = p[Pose.ARs] = -.55f;
            p[Pose.ALr] = p[Pose.ARr] = .12f;
            p[Pose.ALe] = p[Pose.ARe] = .2f;
            p[Pose.Bend] = .3f;
            p[Pose.HPitch] = .3f;
            p[Pose.HYaw] = -.55f + 1.1f * Math.Min(1, q * 1.25f);
            k.Eyes = "squint";
            k.Mouth = t > 3.4f ? "o" : "flat";
            break;
        }
        case "curious":
            p[Pose.Yaw] = f * .7f;
            p[Pose.Bend] = .3f;
            p[Pose.HPitch] = -.1f;
            p[Pose.HRoll] = .38f * (t % 1.3f < .65f ? 1 : -1);
            p[Pose.ARs] = .7f;
            p[Pose.ARe] = 1.5f;
            p[Pose.ALs] = .6f;
            p[Pose.ALe] = 1.5f;
            Legs(p, .1f, .25f);
            k.Eyes = "wide";
            k.Mouth = "o";
            break;
        case "lookdown": {
            float q = Bump(0, 2.4f, t) * 1.6f;
            if (q > 1)
                q = 1;
            p[Pose.Yaw] = f * 1.1f;
            Crouch(p, .7f * q);
            p[Pose.Bend] = .75f * q;
            p[Pose.HPitch] = .55f * q;
            Arms(p, -.5f * q, .7f * q, .2f);
            k.Eyes = "wide";
            k.Mouth = "o";
            break;
        }
        case "poke": {
            float q = Math.Max(0, S(t * 9));
            p[Pose.Yaw] = f * 1.1f;
            p[Pose.Bend] = .2f;
            p[Pose.HRoll] = .2f;
            p[Pose.ARs] = 1.1f + .3f * q;
            p[Pose.ARe] = .9f - .9f * q;
            p[Pose.ALs] = -.3f;
            k.Eyes = "wide";
            k.Mouth = q > .5f ? "o" : "smile";
            break;
        }
        case "cartwheel": {
            float q = Sm(0, .8f, t);
            p[Pose.Pivot] = 22;
            p[Pose.Roll] = f * q * 6.283f;
            Arms(p, 0, 2.4f, .05f);
            p[Pose.LLr] = p[Pose.LRr] = .7f;
            p[Pose.Lift] = Bump(0, .8f, t) * 3;
            k.Eyes = "happy";
            k.Mouth = "grin";
            break;
        }
        case "crouch":
            p[Pose.Yaw] = f * .8f;
            Crouch(p, .85f);
            Arms(p, -.9f, .2f, .3f);
            p[Pose.HPitch] = -.25f;
            k.Mouth = "flat";
            break;
        case "jump": {
            bool up = vy < 0;
            p[Pose.Yaw] = f * .85f;
            Arms(p, up ? 2.5f : 1.2f, up ? .3f : 1.1f, .2f);
            p[Pose.LLs] = up ? .1f : .7f;
            p[Pose.LRs] = up ? .75f : .5f;
            p[Pose.LLk] = up ? .5f : .8f;
            p[Pose.LRk] = up ? 1.3f : .7f;
            p[Pose.Squash] = up ? 1.1f : 1.03f;
            p[Pose.Pitch] = up ? .18f : -.08f;
            p[Pose.HPitch] = up ? -.35f : .3f;
            k.Eyes = up ? "open" : "wide";
            k.Mouth = up ? "grin" : "o";
            break;
        }
        case "fall": {
            float w = clock * 21;
            p[Pose.Yaw] = f * .35f;
            p[Pose.ALs] = .3f + S(w) * .5f;
            p[Pose.ARs] = .3f + S(w + 2) * .5f;
            p[Pose.ALr] = 2.1f + S(w * .9f) * .5f;
            p[Pose.ARr] = 2.1f + S(w * .9f + 1.4f) * .5f;
            p[Pose.ALe] = p[Pose.ARe] = .3f;
            p[Pose.LLs] = S(w * .8f) * .75f;
            p[Pose.LRs] = -S(w * .8f) * .75f;
            p[Pose.LLk] = .6f + S(w) * .4f;
            p[Pose.LRk] = .6f - S(w) * .4f;
            p[Pose.Roll] = S(clock * 6) * .16f;
            p[Pose.Squash] = 1.08f;
            p[Pose.HPitch] = .32f;
            k.Eyes = "wide";
            k.Mouth = "big";
            break;
        }
        case "tumble":
            Arms(p, .9f, 1.3f, .7f);
            p[Pose.LLs] = 1.1f;
            p[Pose.LRs] = .7f;
            p[Pose.LLk] = 1.2f;
            p[Pose.LRk] = .8f;
            p[Pose.Pivot] = 24;
            k.Eyes = "wide";
            k.Mouth = "wavy";
            break;
        case "glide":
            p[Pose.Yaw] = .3f * f;
            p[Pose.ARs] = 2.95f;
            p[Pose.ARr] = .1f;
            p[Pose.ARe] = .1f;
            p[Pose.ALr] = .9f;
            p[Pose.ALe] = .4f;
            p[Pose.LLs] = .25f + S(t * 3) * .16f;
            p[Pose.LRs] = .25f - S(t * 3) * .16f;
            p[Pose.LLk] = p[Pose.LRk] = .35f;
            p[Pose.Roll] = S(t * 3) * .1f;
            k.Prop = "umbrella";
            k.Eyes = "happy";
            k.Mouth = "smirk";
            break;
        case "held": {
            float w = clock * 5;
            p[Pose.Pivot] = 44;
            p[Pose.ALr] = .5f + S(w) * .16f;
            p[Pose.ARr] = .5f + S(w + 1) * .16f;
            p[Pose.LLs] = .12f + S(w * .8f) * .3f;
            p[Pose.LRs] = .12f - S(w * .8f) * .3f;
            p[Pose.LLk] = .3f;
            p[Pose.LRk] = .4f;
            p[Pose.Squash] = 1.05f;
            if (t > 6) {
                k.Eyes = "unamused";
                k.Mouth = "flat";
                Arms(p, 1.05f, -.35f, 1.5f);
            } else if (t > 1.2f) {
                k.Eyes = "open";
                k.Mouth = "flat";
            } else {
                k.Eyes = "wide";
                k.Mouth = "o";
            }
            break;
        }
        case "land": {
            float q = 1 - Sm(0, .45f, t);
            Crouch(p, .95f * q);
            p[Pose.Squash] = 1 - .16f * q;
            Arms(p, .2f, .2f + .7f * q, .3f);
            p[Pose.Yaw] = f * .5f;
            break;
        }
        case "thud": {
            float q = 1 - Sm(.35f, .9f, t);
            Crouch(p, 1.25f * q);
            p[Pose.Squash] = 1 - .24f * (1 - Sm(0, .3f, t));
            Arms(p, .5f * q, .3f + .5f * q, .3f);
            p[Pose.HPitch] = .4f * q;
            k.Eyes = "squint";
            k.Mouth = "wavy";
            p[Pose.Yaw] = f * .4f;
            break;
        }
        case "splat": {
            p[Pose.Pitch] = 1.5f;
            p[Pose.Yaw] = f * .95f;
            Arms(p, 2.2f, .7f, 0);
            p[Pose.LLr] = p[Pose.LRr] = .25f;
            float kick = Sm(0, .2f, t) * (1 - Sm(1.2f, 1.6f, t));
            p[Pose.LLk] = 1.5f * kick + S(t * 9) * .12f;
            p[Pose.LRk] = 1.1f * kick - S(t * 9) * .12f;
            p[Pose.HPitch] = -1.05f * Sm(.45f, .9f, t);
            p[Pose.Lift] = Bump(.02f, .3f, t) * 5;
            k.Eyes = "x";
            k.Mouth = "wavy";
            break;
        }
        case "getup": {
            float q = 1 - Sm(.15f, .85f, t);
            p[Pose.Pitch] = 1.4f * q;
            p[Pose.Yaw] = f * (.4f + .5f * q);
            Arms(p, 1.55f * q, .3f, .2f);
            Legs(p, 1.5f * Bump(.1f, 1f, t), 1.9f * Bump(.1f, 1f, t));
            p[Pose.HPitch] = -.5f * q;
            k.Eyes = "squint";
            k.Mouth = "wavy";
            break;
        }
        case "dizzy":
            p[Pose.Roll] = S(t * 4) * .15f;
            p[Pose.Pitch] = C(t * 4) * .1f;
            p[Pose.HRoll] = S(t * 4 + .8) * .3f;
            p[Pose.HPitch] = C(t * 4 + .8) * .18f;
            Arms(p, .3f, .55f, .3f);
            p[Pose.LLr] = p[Pose.LRr] = .2f;
            k.Eyes = "dizzy";
            k.Mouth = "wavy";
            break;
        case "wallhit":
            p[Pose.Yaw] = f * 1.57f;
            Arms(p, 1.6f, .8f, 0);
            p[Pose.Pitch] = .1f;
            p[Pose.LLs] = .9f;
            p[Pose.LRs] = .4f;
            p[Pose.Squash] = 1.05f;
            p[Pose.Pivot] = 24;
            k.Eyes = "x";
            k.Mouth = "o";
            break;
        case "brush": {
            p[Pose.Yaw] = f * .4f;
            p[Pose.ALs] = .8f + S(t * 16) * .25f;
            p[Pose.ALr] = -.2f;
            p[Pose.ALe] = 1.1f;
            p[Pose.ARs] = .8f - S(t * 16) * .25f;
            p[Pose.ARr] = -.2f;
            p[Pose.ARe] = 1.1f;
            p[Pose.HPitch] = .35f;
            k.Eyes = "unamused";
            k.Mouth = "flat";
            break;
        }
        case "press": {
            float q = Bump(0, .6f, t);
            p[Pose.Yaw] = f * 1.3f;
            p[Pose.ARs] = p[Pose.ALs] = 1.1f;
            p[f > 0 ? Pose.ALs : Pose.ARs] = 1.55f;
            p[f > 0 ? Pose.ALe : Pose.ARe] = 1.1f - 1.1f * q;
            p[Pose.Bend] = .1f + q * .25f;
            k.Mouth = "smirk";
            break;
        }
        case "sit": {
            p[Pose.Yaw] = f * .3f;
            p[Pose.LLs] = p[Pose.LRs] = 1.5f;
            p[Pose.LLk] = 1.45f + S(clock * 3.1) * .3f;
            p[Pose.LRk] = 1.45f - S(clock * 3.1) * .3f;
            p[Pose.LLr] = p[Pose.LRr] = .1f;
            Arms(p, -.35f, .4f, .1f);
            p[Pose.Bend] = -.06f;
            p[Pose.Lift] = -8f;
            break;
        }
        case "sleep": {
            float b = S(clock * 1.4);
            p[Pose.Yaw] = f * .35f;
            p[Pose.LLs] = p[Pose.LRs] = 1.45f;
            p[Pose.LLk] = p[Pose.LRk] = .1f;
            p[Pose.LLr] = p[Pose.LRr] = .28f;
            p[Pose.Bend] = .2f + b * .05f;
            p[Pose.HPitch] = .42f + b * .07f;
            p[Pose.HRoll] = .24f;
            Arms(p, .5f, .05f, .7f);
            p[Pose.Squash] = 1 + b * .025f;
            k.Eyes = "closed";
            k.Mouth = b > .3f ? "o" : "flat";
            break;
        }
        case "wave":
            p[Pose.Yaw] = f * .2f;
            p[Pose.ARr] = 2.45f + S(t * 11) * .38f;
            p[Pose.ARe] = .1f;
            p[Pose.HRoll] = -.16f;
            p[Pose.Roll] = -.05f;
            k.Eyes = "happy";
            k.Mouth = "grin";
            break;
        case "stretch": {
            float q = Sm(.2f, 1.1f, t) * (1 - Sm(2.3f, 2.9f, t));
            Arms(p, 0, .2f + 2.35f * q, .1f);
            p[Pose.Squash] = 1 + .13f * q;
            p[Pose.Roll] = S(t * 2.4) * .2f * q;
            p[Pose.HPitch] = -.3f * q;
            k.Eyes = "closed";
            k.Mouth = q > .5f ? "big" : "flat";
            break;
        }
        case "yawn": {
            float q = Bump(.2f, 2.4f, t);
            p[Pose.ARs] = 1.35f * q;
            p[Pose.ARe] = 1.1f * q;
            p[Pose.ARr] = -.35f * q;
            p[Pose.Reach] = 1 + .45f * q;
            p[Pose.HPitch] = -.25f * q;
            k.Eyes = q > .4f ? "closed" : "sleepy";
            k.Mouth = q > .35f ? "big" : "flat";
            break;
        }
        case "spin":
            p[Pose.Yaw] = Sm(0, 1f, t) * 6.283f;
            Arms(p, 0, 1.4f * Bump(0, 1.05f, t) + .2f, .1f);
            p[Pose.Lift] = Bump(.1f, .9f, t) * 7;
            k.Eyes = "happy";
            k.Mouth = "grin";
            break;
        case "dance": {
            float b = t * 7.4f;
            p[Pose.Yaw] = S(b / 4) * .6f;
            p[Pose.Roll] = S(b / 2) * .14f;
            p[Pose.HRoll] = -S(b / 2) * .28f;
            p[Pose.ALr] = 1.2f + S(b) * .9f;
            p[Pose.ARr] = 1.2f - S(b) * .9f;
            p[Pose.ALe] = p[Pose.ARe] = .9f;
            p[Pose.ALs] = p[Pose.ARs] = .4f;
            float d = .4f + .4f * Math.Abs(S(b / 2));
            p[Pose.LLs] = d * .95f + S(b / 2) * .3f;
            p[Pose.LRs] = d * .95f - S(b / 2) * .3f;
            p[Pose.LLk] = p[Pose.LRk] = d * 1.75f;
            k.Eyes = "happy";
            k.Mouth = "grin";
            break;
        }
        case "jacks": {
            float q = .5f - .5f * C(t * 9.5);
            Arms(p, 0, .2f + 2.35f * q, .05f);
            p[Pose.LLr] = p[Pose.LRr] = .55f * q;
            p[Pose.Lift] = Math.Abs(S(t * 9.5)) * 4;
            k.Eyes = t > 3 ? "squint" : "open";
            k.Mouth = t > 3 ? "wavy" : "grin";
            break;
        }
        case "lift": {
            float q = Sm(1.2f, 1.9f, t) * (1 - Sm(5.4f, 5.9f, t)), wob = t > 2 && t < 5.4f ? S(t * 24) * .035f : 0;
            Arms(p, .75f + 2.2f * q, .22f, .3f - .2f * q);
            p[Pose.Reach] = 1 + .7f * q;
            Crouch(p, .7f * (1 - q));
            p[Pose.Roll] = wob;
            k.Prop = "weights";
            k.Eyes = q > .5f && t < 4.6f ? "squint" : q > .5f ? "happy" : "open";
            k.Mouth = q > .5f && t < 4.6f ? "wavy" : "grin";
            break;
        }
        case "sip": {
            float q = Sm(.5f, 1.1f, t) * (1 - Sm(2.8f, 3.3f, t));
            p[Pose.Yaw] = f * .35f;
            p[Pose.ARs] = .8f + .5f * q;
            p[Pose.ARe] = 1f + .1f * q;
            p[Pose.ARr] = -.1f - .32f * q;
            p[Pose.Reach] = 1.1f + .4f * q;
            p[Pose.HPitch] = -.2f * q;
            k.Prop = "mug";
            k.Eyes = q > .4f ? "closed" : t > 3.2f ? "happy" : "open";
            break;
        }
        case "type": {
            p[Pose.LLs] = p[Pose.LRs] = 1.5f;
            p[Pose.LLk] = p[Pose.LRk] = .15f;
            p[Pose.LLr] = p[Pose.LRr] = .3f;
            p[Pose.ALs] = .95f + S(t * 23) * .13f;
            p[Pose.ARs] = .95f + S(t * 19 + 1) * .13f;
            p[Pose.ALe] = p[Pose.ARe] = .7f;
            p[Pose.ALr] = p[Pose.ARr] = -.06f;
            p[Pose.HPitch] = .22f + S(t * 5) * .03f;
            p[Pose.Yaw] = f * .55f + .001f;
            k.Prop = "laptop";
            k.Eyes = "squint";
            k.Mouth = "flat";
            break;
        }
        case "inspect":
            p[Pose.Yaw] = f * .9f;
            p[Pose.ARs] = 1.75f;
            p[Pose.ARe] = .9f;
            p[Pose.ARr] = -.35f;
            p[Pose.Bend] = .3f;
            p[Pose.HPitch] = .08f;
            p[Pose.HYaw] = S(t * 1.7) * .4f;
            Legs(p, .25f, .4f);
            k.Prop = "lens";
            k.Eyes = "wide";
            k.Mouth = "flat";
            break;
        case "cheer":
            Arms(p, 0, 2.4f + S(t * 14) * .2f, .1f);
            p[Pose.Lift] = Math.Abs(S(t * 8)) * 8;
            Legs(p, .1f, .3f);
            k.Eyes = "happy";
            k.Mouth = "grin";
            break;
        case "tada": {
            float q = Sm(0, .3f, t);
            Arms(p, .3f, 1.75f * q, .05f);
            p[Pose.LRr] = .5f * q;
            p[Pose.Roll] = -.12f * q;
            p[Pose.HRoll] = .2f * q;
            k.Eyes = "wink";
            k.Mouth = "grin";
            break;
        }
        case "clap":
            Arms(p, 1.35f, -.12f - .22f * Math.Abs(S(t * 13)), .55f);
            p[Pose.HRoll] = S(t * 6) * .1f;
            k.Eyes = "happy";
            break;
        case "love":
            Arms(p, 1.2f, -.35f, 1.25f);
            p[Pose.Roll] = S(t * 4) * .09f;
            p[Pose.HRoll] = S(t * 4) * .2f;
            k.Eyes = "heart";
            break;
        case "facepalm": {
            float q = Sm(.1f, .4f, t);
            p[Pose.ARs] = 1.45f * q;
            p[Pose.ARe] = 1.25f * q;
            p[Pose.ARr] = -.42f * q;
            p[Pose.Reach] = 1 + .55f * q;
            p[Pose.HPitch] = .25f * q;
            p[Pose.HYaw] = S(t * 6) * .12f * q;
            k.Eyes = "closed";
            k.Mouth = "flat";
            break;
        }
        case "shrug": {
            float q = Sm(0, .3f, t) * (1 - Sm(1.4f, 1.8f, t));
            Arms(p, .5f * q, .75f * q + .15f, 1.5f * q);
            p[Pose.HRoll] = .28f * q;
            k.Eyes = "unamused";
            k.Mouth = "smirk";
            break;
        }
        case "nod":
            p[Pose.HPitch] = .16f + S(t * 13) * .2f;
            k.Eyes = "happy";
            break;
        case "shake":
            p[Pose.HYaw] = S(t * 12) * .45f;
            k.Eyes = "unamused";
            k.Mouth = "flat";
            break;
        case "point":
            p[Pose.Yaw] = f * .8f;
            p[Pose.ARs] = 1.7f;
            p[Pose.ARe] = 0;
            p[Pose.ARr] = .1f;
            p[Pose.ALs] = -.2f;
            p[Pose.ALr] = .5f;
            p[Pose.ALe] = 1.2f;
            p[Pose.HYaw] = -f * .4f;
            k.Mouth = "o";
            break;
        case "tantrum": {
            p[Pose.LLs] = Math.Max(0, S(t * 15)) * .9f;
            p[Pose.LRs] = Math.Max(0, -S(t * 15)) * .9f;
            p[Pose.LLk] = p[Pose.LLs] * 1.6f;
            p[Pose.LRk] = p[Pose.LRs] * 1.6f;
            Arms(p, .3f + S(t * 15) * .5f, .5f, .9f);
            p[Pose.HPitch] = .1f;
            p[Pose.Roll] = S(t * 15) * .06f;
            k.Eyes = "angry";
            k.Mouth = "frown";
            break;
        }
        case "laugh": {
            float q = S(t * 19);
            p[Pose.HPitch] = -.32f + q * .08f;
            p[Pose.Bend] = -.1f + q * .05f;
            Arms(p, .75f, -.2f, 1.2f);
            p[Pose.Squash] = 1 + q * .02f;
            k.Eyes = "happy";
            k.Mouth = q > 0 ? "big" : "grin";
            break;
        }
        case "bow": {
            float q = Bump(.1f, 1.9f, t);
            p[Pose.Bend] = 1.05f * q;
            p[Pose.ARs] = .9f * q;
            p[Pose.ARe] = 1.7f * q;
            p[Pose.ARr] = -.4f * q;
            p[Pose.ALr] = .9f * q;
            p[Pose.HPitch] = .3f * q;
            k.Eyes = "closed";
            break;
        }
        case "startle": {
            float q = 1 - Sm(.2f, .8f, t);
            p[Pose.Lift] = Bump(0, .35f, t) * 11;
            Arms(p, .2f, .2f + 1.7f * q, .3f);
            p[Pose.Squash] = 1 + .08f * q;
            k.Eyes = "wide";
            k.Mouth = "o";
            break;
        }
        case "listen":
            p[Pose.Yaw] = f * .25f;
            p[Pose.ARs] = .25f;
            p[Pose.ARr] = 2.1f;
            p[Pose.ARe] = .5f;
            p[Pose.HRoll] = .24f + S(t * 2) * .04f;
            p[Pose.Roll] = .06f;
            p[Pose.Bend] = .08f;
            k.Glow = true;
            k.Eyes = "wide";
            break;
        case "think":
            p[Pose.Yaw] = f * .3f;
            p[Pose.ARs] = 1.2f;
            p[Pose.ARe] = 1.2f;
            p[Pose.ARr] = -.4f;
            p[Pose.Reach] = 1.4f;
            p[Pose.ALs] = .7f;
            p[Pose.ALr] = -.4f;
            p[Pose.ALe] = 1f;
            p[Pose.HRoll] = .2f;
            p[Pose.HPitch] = -.16f + S(t * 2) * .04f;
            k.GazeX = .8f;
            k.GazeY = -.9f;
            k.Glow = ((int)(t * 4) & 1) == 0;
            k.Mouth = "flat";
            break;
        case "talk":
            p[Pose.Yaw] = f * .25f;
            p[Pose.ARs] = .7f + S(clock * 3.3) * .35f;
            p[Pose.ARe] = 1.1f + S(clock * 4.1) * .4f;
            p[Pose.ARr] = .35f;
            p[Pose.ALs] = .25f + S(clock * 2.3) * .2f;
            p[Pose.ALe] = .6f;
            p[Pose.HRoll] = S(clock * 2.7) * .1f;
            p[Pose.HPitch] = S(clock * 5.1) * .06f;
            break;
        case "sing": {
            float b = t * 5;
            p[Pose.ARs] = 1.25f;
            p[Pose.ARe] = .95f;
            p[Pose.ARr] = -.36f;
            p[Pose.Reach] = 1.4f;
            p[Pose.ALr] = 1.2f + S(b) * .3f;
            p[Pose.ALe] = .3f;
            p[Pose.Roll] = S(b / 2) * .13f;
            p[Pose.HPitch] = -.15f;
            k.Prop = "mic";
            k.Eyes = "closed";
            k.Mouth = S(b * 1.7) > 0 ? "big" : "mid";
            break;
        }
        case "peek": {
            float q = Sm(0, .5f, t) * (1 - Sm(2.9f, 3.4f, t));
            p[Pose.Roll] = f * .5f * q;
            p[Pose.HRoll] = f * .1f;
            k.Eyes = "open";
            k.Mouth = "flat";
            break;
        }
        }
    }
}
}
