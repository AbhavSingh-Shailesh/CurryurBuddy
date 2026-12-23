// The character himself: a small 3D robot, drawn in chunky pixels by our own tiny renderer.
// x = right, y = toward you, z = up. One unit is one chunky pixel.
using System;
using System.Collections.Generic;

namespace Curry {
struct M {
    public float a, b, c, d, e, f, g, h, i, x, y, z;
    public static M Id {
        get {
            M m = new M();
            m.a = m.e = m.i = 1;
            return m;
        }
    }
    public static M T(float x, float y, float z) {
        M m = Id;
        m.x = x;
        m.y = y;
        m.z = z;
        return m;
    }
    public static M S(float x, float y, float z) {
        M m = new M();
        m.a = x;
        m.e = y;
        m.i = z;
        return m;
    }
    static float C(float r) { return (float)Math.Cos(r); }
    static float N(float r) { return (float)Math.Sin(r); }
    public static M Yaw(float r) {
        M m = Id;
        m.a = C(r);
        m.b = N(r);
        m.d = -N(r);
        m.e = C(r);
        return m;
    } // front turns to the right
    public static M Pitch(float r) {
        M m = Id;
        m.e = C(r);
        m.f = N(r);
        m.h = -N(r);
        m.i = C(r);
        return m;
    } // top tips toward the front
    public static M Roll(float r) {
        M m = Id;
        m.a = C(r);
        m.c = N(r);
        m.g = -N(r);
        m.i = C(r);
        return m;
    } // top tips to the right
    public static M operator *(M p, M q) {
        M m = new M();
        m.a = p.a * q.a + p.b * q.d + p.c * q.g;
        m.b = p.a * q.b + p.b * q.e + p.c * q.h;
        m.c = p.a * q.c + p.b * q.f + p.c * q.i;
        m.d = p.d * q.a + p.e * q.d + p.f * q.g;
        m.e = p.d * q.b + p.e * q.e + p.f * q.h;
        m.f = p.d * q.c + p.e * q.f + p.f * q.i;
        m.g = p.g * q.a + p.h * q.d + p.i * q.g;
        m.h = p.g * q.b + p.h * q.e + p.i * q.h;
        m.i = p.g * q.c + p.h * q.f + p.i * q.i;
        m.x = p.a * q.x + p.b * q.y + p.c * q.z + p.x;
        m.y = p.d * q.x + p.e * q.y + p.f * q.z + p.y;
        m.z = p.g * q.x + p.h * q.y + p.i * q.z + p.z;
        return m;
    }
}

class Mesh {
    public float[] v, n;
    public int[] t;
    // A box with rounded edges. A big r makes a capsule or a ball.
    public static Mesh Box(float hx, float hy, float hz, float r, int seg) {
        int U = seg * 4, V = seg * 2;
        List<float> v = new List<float>(), n = new List<float>();
        List<int> t = new List<int>();
        r = Math.Min(r, Math.Min(hx, Math.Min(hy, hz)));
        for (int j = 0; j <= V + 1; j++)
            for (int i = 0; i <= U + 3; i++) {
                // duplicate the seam rows, so flat sides stay flat
                int jj = j <= V / 2 ? j : j - 1, sideZ = j <= V / 2 ? -1 : 1;
                int q = i / (seg + 1), k = i - q * (seg + 1);
                double ph = -Math.PI / 2 + Math.PI * jj / V, th = (q * seg + k) * Math.PI / 2 / seg;
                float nx = (float)(Math.Cos(ph) * Math.Cos(th)), ny = (float)(Math.Cos(ph) * Math.Sin(th)),
                      nz = (float)Math.Sin(ph);
                float sx = q == 0 || q == 3 ? 1 : -1, sy = q < 2 ? 1 : -1;
                v.Add(sx * (hx - r) + nx * r);
                v.Add(sy * (hy - r) + ny * r);
                v.Add(sideZ * (hz - r) + nz * r);
                n.Add(nx);
                n.Add(ny);
                n.Add(nz);
            }
        int W = U + 4;
        for (int j = 0; j <= V; j++)
            for (int i = 0; i < W; i++) {
                int a = j * W + i, b = j * W + (i + 1) % W, c = a + W, d = b + W;
                t.AddRange(new int[] { a, b, d, a, d, c });
            }
        // flat caps
        for (int s = 0; s < 2; s++) {
            int o = s == 0 ? 0 : (V + 1) * W;
            t.AddRange(new int[] { o, o + seg + 1, o + 2 * (seg + 1), o, o + 2 * (seg + 1), o + 3 * (seg + 1) });
        }
        Mesh m = new Mesh();
        m.v = v.ToArray();
        m.n = n.ToArray();
        m.t = t.ToArray();
        return m;
    }
    public static Mesh Dome(float r, float h, int U) {
        List<float> v = new List<float>(), n = new List<float>();
        List<int> t = new List<int>();
        int V = 5;
        for (int j = 0; j <= V; j++)
            for (int i = 0; i < U; i++) {
                double p = Math.PI / 2 * j / V, a = i * 2 * Math.PI / U;
                double rr = Math.Sin(p) * r * (j == V && i % 2 == 1 ? .93 : 1);
                v.Add((float)(rr * Math.Cos(a)));
                v.Add((float)(rr * Math.Sin(a)));
                v.Add((float)(Math.Cos(p) * h));
                n.Add((float)(Math.Sin(p) * Math.Cos(a)));
                n.Add((float)(Math.Sin(p) * Math.Sin(a)));
                n.Add((float)Math.Cos(p));
            }
        for (int j = 0; j < V; j++)
            for (int i = 0; i < U; i++) {
                int a = j * U + i, b = j * U + (i + 1) % U;
                t.AddRange(new int[] { a, b, b + U, a, b + U, a + U });
            }
        Mesh m = new Mesh();
        m.v = v.ToArray();
        m.n = n.ToArray();
        m.t = t.ToArray();
        return m;
    }
}

// Every joint as one number, so any two poses can be blended.
class Pose {
    public const int Yaw = 0, Pitch = 1, Roll = 2, Lift = 3, Squash = 4, HYaw = 5, HPitch = 6, HRoll = 7, ALs = 8, ALr = 9,
                     ALe = 10, ARs = 11, ARr = 12, ARe = 13, LLs = 14, LLk = 15, LRs = 16, LRk = 17, LLr = 18, LRr = 19,
                     Pivot = 20, Bend = 21, Reach = 22, N = 23;
    public float[] v = new float[N];
    public Pose() { v[Squash] = v[Reach] = 1; }
    public float this[int i] {
        get {
            return v[i];
        }
        set {
            v[i] = value;
        }
    }
    public void Clear() {
        Array.Clear(v, 0, N);
        v[Squash] = v[Reach] = 1;
        v[ALr] = v[ARr] = .16f;
        v[ALe] = v[ARe] = .25f;
    }
    public void Toward(Pose o, float k) {
        for (int i = 0; i < N; i++)
            v[i] += (o.v[i] - v[i]) * k;
    }
}

class Look {
    public string Eyes = "open", Mouth = "smile", Prop = "";
    public float GazeX, GazeY, Blink, Talk, Anten, AntenY, PropT;
    public bool Glow, Glasses, Phones, Corn;
    public float Side;
    // what he is wearing; these stay on until something changes them
    public string Hat = "", Pet = "";
    public bool Shades, Scarf, Jet, Board, Snorkel;
    public float Flame, PetX = -26, PetHop, PetFace = 1;
}

class Bit {
    public string Kind;
    public float X, Y, VX, VY, T, Life;
    public int Col;
}

class Figure {
    public const int W = 120, H = 120, OX = 60, OY = 94;
    public int[] Px = new int[W * H];
    float[] zb = new float[W * H];
    const float CP = .974f, SP = .225f;
    static int[] R(params int[] c) { return c; }
    static readonly int[] GREEN = R(0x0b4a30, 0x12734a, 0x1fa467, 0x35d98a, 0x8ff7c1),
                          PALE = R(0x5b9c80, 0x8fcfb0, 0xbdeed6, 0xdefcee, 0xffffff),
                          DARK = R(0x04120b, 0x071c12, 0x0a2417, 0x12382a, 0x1d5340),
                          CORAL = R(0x8c3322, 0xc4513a, 0xf0785a, 0xff9d7f, 0xffd0bf),
                          GREY = R(0x2f3d3a, 0x4b5f5a, 0x6f8781, 0x9db3ad, 0xd5e3df),
                          LIT = R(0x2bf58f, 0x2bf58f, 0x7dffc0, 0xb8ffdd, 0xf0fff8),
                          WOOD = R(0x59351d, 0x7c4c29, 0xa3683a, 0xc98a54, 0xe8b683);
    static readonly int[] RED = R(0x6b1420, 0x9c1f2c, 0xd2303d, 0xf2525a, 0xffa0a0),
                          CYAN = R(0x0b4a66, 0x12749c, 0x1fa8d8, 0x49d0f5, 0xb8f0ff),
                          WHITE = R(0x8fa39b, 0xb9cbc3, 0xdfeae5, 0xf7fbf9, 0xffffff),
                          CORN = R(0xb08a3a, 0xd9b45c, 0xf5dd96, 0xfff2c4, 0xffffff);
    static readonly Mesh gFrame = Mesh.Box(11.6f, .8f, 4.4f, .8f, 1), gLens = Mesh.Box(4.4f, .7f, 3f, .6f, 1),
                         gArm = Mesh.Box(.6f, 5.4f, .9f, .5f, 1), stripe = Mesh.Box(1.45f, 1.45f, 4.6f, .2f, 1),
                         kern = Mesh.Box(1.7f, 1.7f, 1.5f, 1.3f, 2), cup = Mesh.Box(2f, 5f, 5.4f, 2f, 2),
                         band = Mesh.Box(8.4f, 1.5f, 1.1f, .8f, 1), side = Mesh.Box(1.1f, 1.5f, 6f, .8f, 1),
                         gBody = Mesh.Box(5f, 1.6f, 4.2f, 2f, 2), gWaist = Mesh.Box(3.6f, 1.5f, 3.2f, 1.6f, 2),
                         gNeck = Mesh.Box(8f, .8f, 1f, .5f, 1);
    static readonly int[] GOLD = R(0x7a4d0c, 0xb67a18, 0xf0b72e, 0xffdc6b, 0xfff6c9),
                          NAVY = R(0x0d1638, 0x17245a, 0x263c8c, 0x4460c4, 0x8ea6f2),
                          DUCK = R(0xa06a08, 0xd99a14, 0xffcb2e, 0xffe36e, 0xfff8cf);
    static readonly Mesh brim = Mesh.Box(11f, 8f, 1.5f, 1.4f, 2), cone1 = Mesh.Box(8.4f, 6.4f, 2.8f, 2f, 2),
                         cone2 = Mesh.Box(6f, 4.8f, 2.6f, 1.8f, 2), cone3 = Mesh.Box(3.6f, 3.2f, 2.6f, 1.5f, 2),
                         board = Mesh.Box(9.5f, 9.5f, .7f, .3f, 1), capB = Mesh.Box(7.4f, 6f, 2f, 1f, 1),
                         thin = Mesh.Box(.6f, .6f, 3f, .4f, 1), spike = Mesh.Box(1.3f, 1f, 1.8f, .5f, 1),
                         wideB = Mesh.Dome(15.5f, 2.4f, 16), bean = Mesh.Dome(10.6f, 6.5f, 14),
                         wrap = Mesh.Box(8.2f, 6.2f, 1.7f, 1.6f, 2), wrapT = Mesh.Box(1.9f, .9f, 3.8f, .7f, 1),
                         tank = Mesh.Box(2.5f, 2.5f, 4.8f, 2f, 2), fire = Mesh.Box(1.7f, 1.7f, 2.8f, 1.5f, 2),
                         deck = Mesh.Box(3.6f, 11f, .8f, .8f, 2), wheel = Mesh.Box(1f, 1.2f, 1.2f, .9f, 1),
                         top = Mesh.Box(13f, 6f, .9f, .4f, 1), leg = Mesh.Box(.8f, .8f, 4.2f, .3f, 1),
                         sign = Mesh.Box(7f, .9f, 7f, 3.2f, 2), signB = Mesh.Box(4.8f, .4f, 1.3f, .2f, 1),
                         card = Mesh.Box(8f, .5f, 6f, .4f, 1), orb = Mesh.Box(3.6f, 3.6f, 3.6f, 3.5f, 3),
                         duckB = Mesh.Box(3.4f, 4.6f, 2.8f, 2.4f, 2), duckH = Mesh.Box(2.5f, 2.5f, 2.4f, 2.1f, 2),
                         beak = Mesh.Box(1.2f, 1.5f, .6f, .5f, 1), dotM = Mesh.Box(.55f, .55f, .7f, .3f, 1),
                         tube = Mesh.Box(.9f, .9f, 5.5f, .8f, 1);
    static bool Covers(string h) { return h == "santa" || h == "night" || h == "cap" || h == "cowboy" || h == "beanie"; }
    void Wear(Pose p, Look k, M neck, M body, M rh) {
        M h = neck * M.T(0, 0, 9.6f);
        float w = (float)Math.Sin(k.Anten) * .5f;
        switch (k.Hat) {
        case "santa":
        case "night": {
            int[] c = k.Hat == "santa" ? RED : NAVY;
            Add(brim, h * M.T(0, 0, .6f), WHITE);
            M m = h * M.T(0, 0, 3.2f);
            Add(cone1, m, c);
            m = m * M.T(.6f, 0, 2.6f) * M.Roll(.32f + w);
            Add(cone2, m * M.T(0, 0, 1.6f), c);
            m = m * M.T(.8f, 0, 3.4f) * M.Roll(.6f + w);
            Add(cone3, m * M.T(0, 0, 1.6f), c);
            Add(ball, m * M.T(.6f, 0, 5.4f) * M.S(1.25f, 1.25f, 1.25f), WHITE);
            break;
        }
        case "cap": {
            Add(capB, h * M.T(0, 0, 1f), DARK);
            M m = h * M.T(0, 0, 3.4f) * M.Yaw(.785f);
            Add(board, m, DARK);
            Add(ball, h * M.T(0, 0, 4.4f) * M.S(.5f, .5f, .4f), GOLD);
            Add(thin, h * M.T(11.6f, 2f, 1.2f) * M.Roll(w), GOLD);
            Add(ball, h * M.T(11.6f, 2f, -2.4f) * M.S(.7f, .7f, .7f), GOLD);
            break;
        }
        case "party": {
            M m = h * M.T(6.4f, 0, .8f) * M.Roll(.3f);
            Add(cone2, m, CYAN);
            Add(cone3, m * M.T(0, 0, 3.4f), CORAL);
            Add(cone3, m * M.T(0, 0, 6.4f) * M.S(.55f, .55f, .9f), GOLD);
            Add(ball, m * M.T(0, 0, 9.4f) * M.S(.8f, .8f, .8f), WHITE);
            break;
        }
        case "crown": {
            M m = h * M.T(0, 0, 1.2f);
            Add(capB, m * M.S(1.08f, 1.08f, .8f), GOLD);
            for (int i = 0; i < 8; i++) {
                double a = i * Math.PI / 4;
                Add(spike, m * M.T((float)Math.Cos(a) * 6.8f, (float)Math.Sin(a) * 5.4f, 2.6f), GOLD);
            }
            Add(ball, m * M.T(0, 6.4f, .3f) * M.S(.6f, .5f, .6f), RED);
            break;
        }
        case "cowboy":
            Add(wideB, h * M.T(0, 0, .2f), WOOD);
            Add(capB, h * M.T(0, 0, 3.2f) * M.S(1f, 1f, 1.7f), WOOD);
            Add(capB, h * M.T(0, 0, 1.8f) * M.S(1.06f, 1.06f, .5f), RED);
            break;
        case "beanie":
            Add(bean, h * M.T(0, 0, -.4f), CYAN);
            Add(brim, h * M.T(0, 0, .2f) * M.S(1.02f, 1.08f, .9f), WHITE);
            Add(ball, h * M.T(0, 0, 7.6f) * M.S(1.2f, 1.2f, 1.2f), WHITE);
            break;
        }
        if (k.Shades && !k.Glasses && !k.Snorkel) {
            M g = neck * M.T(0, 10.6f, 1.6f);
            Add(gFrame, g * M.S(1.02f, 1, .86f), WHITE);
            Add(gLens, g * M.T(-5.6f, .5f, -.2f), DARK);
            Add(gLens, g * M.T(5.6f, .5f, -.2f), DARK);
            Add(signB, g * M.T(-6.2f, 1.4f, 1.2f) * M.S(.3f, .5f, .45f), WHITE);
            Add(signB, g * M.T(5f, 1.4f, 1.2f) * M.S(.3f, .5f, .45f), WHITE);
            Add(gArm, neck * M.T(-13.9f, 6.2f, 2.6f), DARK);
            Add(gArm, neck * M.T(13.9f, 6.2f, 2.6f), DARK);
        }
        if (k.Snorkel) {
            M g = neck * M.T(0, 10.6f, 1.6f);
            Add(gFrame, g * M.S(1.05f, 1.3f, 1.2f), WHITE);
            Add(gLens, g * M.T(-5.6f, .9f, 0) * M.S(1, 1, 1.1f), CYAN);
            Add(gLens, g * M.T(5.6f, .9f, 0) * M.S(1, 1, 1.1f), CYAN);
            Add(gArm, neck * M.T(-13.9f, 6.2f, 2.6f), WHITE);
            Add(gArm, neck * M.T(13.9f, 6.2f, 2.6f), WHITE);
            Add(tube, neck * M.T(15.6f, 3f, 6f), CORAL);
            Add(tube, neck * M.T(15.6f, 3f, 11f) * M.S(1.1f, 1.1f, .3f), WHITE);
        }
        if (k.Scarf) {
            Add(wrap, body * M.T(0, 0, 5.4f), RED);
            Add(wrapT, body * M.T(4.4f, 5.8f, 1.6f) * M.Roll(-.12f + w * .6f), RED);
            Add(wrapT, body * M.T(4.4f, 6f, -1.4f) * M.Roll(-.12f + w * .6f) * M.S(1.02f, 1.02f, .28f), WHITE);
        }
        if (k.Jet)
            for (int s = -1; s <= 1; s += 2) {
                M m = body * M.T(s * 3f, -6.8f, .6f);
                Add(tank, m, GREY);
                Add(ball, m * M.T(0, 0, 4.8f) * M.S(.9f, .9f, .7f), RED);
                if (k.Flame > .05f) {
                    Add(fire, m * M.T(0, 0, -5.4f - k.Flame * 2) * M.S(1, 1, .5f + k.Flame), CORAL);
                    Add(fire, m * M.T(0, 0, -4.6f - k.Flame) * M.S(.6f, 1.1f, .4f + k.Flame * .6f), GOLD);
                }
            }
    }
    // Things that stand on the floor by themselves (tag 2).
    void Ground(Pose p, Look k) {
        if (k.Board) {
            M m = M.T(0, 0, 2.6f) * M.Yaw(p[Pose.Yaw]);
            Add(deck, m, CORAL, 2);
            Add(deck, m * M.T(0, 11.4f, .9f) * M.Pitch(.5f) * M.S(.9f, .22f, 1), CORAL, 2);
            Add(deck, m * M.T(0, -11.4f, .9f) * M.Pitch(-.5f) * M.S(.9f, .22f, 1), CORAL, 2);
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    Add(wheel, m * M.T(a * 2.8f, b * 7f, -1.4f), WHITE, 2);
        }
        if (k.Pet != "") {
            M m = M.T(k.PetX, 6f, 2.6f + k.PetHop) * M.Yaw(k.PetFace * 1.0f);
            Add(duckB, m * M.T(0, -.6f, .4f), DUCK, 2);
            M h = m * M.T(0, 2.6f, 4.8f);
            Add(duckH, h, DUCK, 2);
            Add(beak, h * M.T(0, 3f, -.5f), CORAL, 2);
            Add(dotM, h * M.T(-1.5f, 2.1f, .6f), DARK, 2);
            Add(dotM, h * M.T(1.5f, 2.1f, .6f), DARK, 2);
            Add(beak, m * M.T(0, -5f, 1.8f) * M.Pitch(.6f), DUCK, 2);
        }
    }
    static readonly Mesh head = Mesh.Box(13f, 9.3f, 9.6f, 4.2f, 3), screen = Mesh.Box(11.2f, 1f, 7.4f, .9f, 2),
                         torso = Mesh.Box(7f, 5f, 5.6f, 3f, 2), belly = Mesh.Box(3.4f, .7f, 2.4f, .6f, 1),
                         limb = Mesh.Box(1.9f, 1.9f, 3.9f, 1.8f, 2), shin = Mesh.Box(2f, 2f, 3.4f, 1.8f, 2),
                         hand = Mesh.Box(2.5f, 2.5f, 2.5f, 2.3f, 2), foot = Mesh.Box(2.9f, 4.1f, 1.7f, 1.3f, 2),
                         ball = Mesh.Box(2.3f, 2.3f, 2.3f, 2.3f, 2), stalk = Mesh.Box(.8f, .8f, 2.6f, .7f, 1),
                         ear = Mesh.Box(1.5f, 3.4f, 3.4f, 1.4f, 2), lapBase = Mesh.Box(8f, 5f, .7f, .4f, 1),
                         lapLid = Mesh.Box(8f, .6f, 5f, .4f, 1), mug = Mesh.Box(2.6f, 2.6f, 2.9f, .8f, 2),
                         dome = Mesh.Dome(19f, 9f, 16), pole = Mesh.Box(.7f, .7f, 10f, .6f, 1),
                         bar = Mesh.Box(9f, .8f, .8f, .7f, 1), plate = Mesh.Box(1.6f, 4.2f, 4.2f, 1.2f, 2),
                         lens = Mesh.Box(4f, .9f, 4f, .8f, 2), pillow = Mesh.Box(11f, 6f, 2.4f, 2.2f, 2),
                         mic = Mesh.Box(1.6f, 1.6f, 3.4f, 1.5f, 2), key = Mesh.Box(9f, 1.2f, 4.4f, .8f, 1);
    static readonly float[] BAY = Bay();
    static float[] Bay() {
        int[] b = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        float[] f = new float[16];
        for (int i = 0; i < 16; i++)
            f[i] = b[i] / 16f - .47f;
        return f;
    }
    public const int FW = 24, FH = 16;
    int[] face = new int[FW * FH];
    struct Part {
        public Mesh m;
        public M x;
        public int[] ramp;
        public int tag;
    }
    List<Part> parts = new List<Part>();
    float[] tv = new float[1200];
    public float HeadX, HeadY, HandX, HandY;

    void Add(Mesh m, M x, int[] ramp) { Add(m, x, ramp, 0); }
    void Add(Mesh m, M x, int[] ramp, int tag) {
        Part p;
        p.m = m;
        p.x = x;
        p.ramp = ramp;
        p.tag = tag;
        parts.Add(p);
    }

    public void Draw(Pose p, Look k, List<Bit> bits, bool planted) {
        parts.Clear();
        float sq = p[Pose.Squash], wide = 1 / (float)Math.Sqrt(Math.Max(.3f, sq));
        // hip is the root; legs hang below it, everything else sits on it
        M root = M.T(0, 0, p[Pose.Pivot]) * M.Yaw(p[Pose.Yaw]) * M.Roll(p[Pose.Roll]) * M.Pitch(p[Pose.Pitch]) *
                 M.T(0, 0, -p[Pose.Pivot]) * M.S(wide, wide, sq);
        M hip = root * M.T(0, 0, 11.2f), body = hip * M.Pitch(p[Pose.Bend]) * M.T(0, 0, 5f);
        Add(torso, body, GREEN);
        Add(belly, body * M.T(0, 4.9f, .4f), DARK);
        Add(belly, body * M.T(0, 5.3f, .4f) * M.S(.55f, 1, .3f), k.Glow ? LIT : GREEN);
        M neck = body * M.T(0, 0, 5.2f) * M.Yaw(p[Pose.HYaw]) * M.Roll(p[Pose.HRoll]) * M.Pitch(p[Pose.HPitch]) * M.T(0, 0, 9.6f);
        Add(head, neck, GREEN);
        Add(screen, neck * M.T(0, 8.9f, -.2f), DARK, 1);
        Add(ear, neck * M.T(-13.6f, 0, 0), PALE);
        Add(ear, neck * M.T(13.6f, 0, 0), PALE);
        if (!Covers(k.Hat)) {
            M an = neck * M.T(0, 0, 9.4f) * M.Roll(k.Anten) * M.Pitch(k.AntenY);
            Add(stalk, an * M.T(0, 0, 2.2f), GREY);
            an = an * M.T(0, 0, 4.2f) * M.Roll(k.Anten * .8f) * M.Pitch(k.AntenY * .8f);
            Add(stalk, an * M.T(0, 0, 1.6f), GREY);
            Add(ball, an * M.T(0, 0, 5.2f), k.Glow ? LIT : CORAL);
        }
        if (k.Glasses) {
            M g = neck * M.T(0, 10.6f, 1.6f);
            Add(gFrame, g, WHITE);
            Add(gLens, g * M.T(-5.6f, .7f, 0), RED);
            Add(gLens, g * M.T(5.6f, .7f, 0), CYAN);
            Add(gArm, neck * M.T(-13.9f, 6.2f, 2.6f), WHITE);
            Add(gArm, neck * M.T(13.9f, 6.2f, 2.6f), WHITE);
        }
        if (k.Phones) {
            for (int s = -1; s <= 1; s += 2) {
                Add(cup, neck * M.T(s * 15.4f, 0, -.5f), CORAL);
                Add(side, neck * M.T(s * 14.2f, 0, 6f) * M.Roll(-s * .22f), DARK);
                Add(band, neck * M.T(s * 6.6f, 0, 11.2f) * M.Roll(s * .16f), DARK);
            }
        }
        M rh = M.Id, lh = M.Id;
        for (int s = -1; s <= 1; s += 2) {
            int A = s < 0 ? Pose.ALs : Pose.ARs, L = s < 0 ? Pose.LLs : Pose.LRs, Lr = s < 0 ? Pose.LLr : Pose.LRr;
            M sh = body * M.T(s * 7.6f, 0, 3.2f) * M.Pitch(-p[A]) * M.Roll(-s * p[A + 1]), bare = sh;
            float top = Math.Max(Math.Abs(p[A] + p[A + 2] * .5f), p[A + 1]);
            sh = sh * M.S(1, 1, Math.Max(s > 0 ? p[Pose.Reach] : 1, 1 + .55f * Math.Max(0, Math.Min(1, (top - 1.6f) / 1.0f))));
            Add(limb, sh * M.T(0, 0, -3f), GREEN);
            M el = sh * M.T(0, 0, -6.2f) * M.Pitch(-p[A + 2]);
            Add(limb, el * M.T(0, 0, -2.4f), GREEN);
            M ha = el * M.T(0, 0, -6.6f), hb = bare * M.Pitch(-p[A + 2]);
            hb.x = ha.x;
            hb.y = ha.y;
            hb.z = ha.z;
            ha = hb;
            Add(hand, ha, PALE);
            if (s < 0)
                lh = ha;
            else
                rh = ha;
            M th = hip * M.T(s * 3.7f, 0, 0) * M.Pitch(-p[L]) * M.Roll(-s * p[Lr]);
            Add(shin, th * M.T(0, 0, -2.4f), GREEN);
            M kn = th * M.T(0, 0, -4.8f) * M.Pitch(p[L + 1]);
            Add(shin, kn * M.T(0, 0, -2f), GREEN);
            Add(foot, kn * M.T(0, 1.1f, -4.9f), PALE);
        }
        int real = parts.Count;
        Wear(p, k, neck, body, rh);
        Props(k, rh, lh, body, root);
        Ground(p, k);
        // find the lowest point, so his feet (or his face) always touch the floor
        float low = 1e9f;
        for (int q = 0; q < real; q++) {
            Part a = parts[q];
            float[] v = a.m.v;
            for (int i = 0; i < v.Length; i += 3) {
                float z = a.x.g * v[i] + a.x.h * v[i + 1] + a.x.i * v[i + 2] + a.x.z;
                if (z < low)
                    low = z;
            }
        }
        float up = planted ? -low + p[Pose.Lift] : p[Pose.Lift];
        if (k.Board && planted)
            up += 3.4f;
        Array.Clear(Px, 0, Px.Length);
        for (int i = 0; i < zb.Length; i++)
            zb[i] = -1e9f;
        Face(k);
        foreach (Part a in parts)
            Raster(a, a.tag == 2 ? 0 : up);
        HeadX = OX + neck.x;
        HeadY = OY - ((neck.z + up) * CP - neck.y * SP);
        HandX = OX + rh.x;
        HandY = OY - ((rh.z + up) * CP - rh.y * SP);
        Outline();
        if (bits != null)
            foreach (Bit b in bits)
                Glyph(b);
    }

    void Props(Look k, M rh, M lh, M body, M root) {
        switch (k.Prop) {
        case "laptop": {
            M m = body * M.T(0, 13f, -3f);
            Add(lapBase, m, GREY);
            Add(lapLid, m * M.T(0, 5.4f, 4.6f) * M.Pitch(.25f), GREY);
            break;
        }
        case "mug":
            Add(mug, rh * M.T(0, 2.6f, .6f), CORAL);
            break;
        case "umbrella": {
            M m = rh * M.Id;
            m.a = 1;
            m.b = 0;
            m.c = 0;
            m.d = 0;
            m.e = 1;
            m.f = 0;
            m.g = 0;
            m.h = 0;
            m.i = 1;
            m = m * M.Roll((float)Math.Sin(k.PropT * 3) * .12f);
            Add(pole, m * M.T(0, 0, 9f), WOOD);
            float o = Math.Min(1, k.PropT * 5);
            Add(dome, m * M.T(0, 0, 14f) * M.S(o, o, 2 - o), CORAL);
            break;
        }
        case "weights": {
            M m = rh;
            m.x = (rh.x + lh.x) / 2;
            m.y = (rh.y + lh.y) / 2;
            m.z = (rh.z + lh.z) / 2;
            M r = M.Id;
            r.x = m.x;
            r.y = m.y;
            r.z = m.z;
            r = r * M.Yaw((float)Math.Atan2(-(rh.y - lh.y), rh.x - lh.x));
            Add(bar, r, GREY);
            Add(plate, r * M.T(-10, 0, 0), DARK);
            Add(plate, r * M.T(10, 0, 0), DARK);
            break;
        }
        case "lens": {
            M m = rh * M.T(0, 0, -3f);
            Add(limb, m, WOOD);
            Add(lens, m * M.T(0, 0, -6f), GREY);
            Add(lens, m * M.T(0, .5f, -6f) * M.S(.72f, 1, .72f), LIT);
            break;
        }
        // a striped tub on the floor next to him, on the side you can see
        case "popcorn": {
            float sd = k.Side < 0 ? -1 : 1;
            M m = M.Yaw(sd * 2.62f) * M.T(sd * 17f, 2f, 5.2f);
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    Add(stripe, m * M.T(i * 2.8f, j * 2.8f, 0), (i + j & 1) == 0 ? RED : WHITE);
            for (int i = 0; i < 7; i++)
                Add(kern,
                    m * M.T((float)Math.Sin(i * 2.4) * (i == 6 ? 0 : 2.9f), (float)Math.Cos(i * 2.4) * (i == 6 ? 0 : 2.9f),
                            i == 6 ? 7.2f : 5.3f + (i & 1) * .7f),
                    CORN);
            if (k.Corn)
                Add(kern, (sd < 0 ? lh : rh) * M.T(0, 1.6f, -2.6f), CORN);
            break;
        }
        // your notes, one bite shorter each time
        case "meal": {
            M m = rh;
            m.x = (rh.x + lh.x) / 2;
            m.y = (rh.y + lh.y) / 2 + 2;
            m.z = (rh.z + lh.z) / 2;
            M r = M.Id;
            r.x = m.x;
            r.y = m.y;
            r.z = m.z;
            float left = 1 - .24f * Math.Min(3, (int)(k.PropT / .85f + .5f));
            Add(card, r * M.T(0, 0, 4f * left - 2) * M.S(1, 1, left), WHITE);
            for (int i = 0; i < 3; i++)
                if (i < 3 * left)
                    Add(signB, r * M.T(0, .7f, 4f * left - 4 + i * 2.6f * left) * M.S(1.1f, 1, .4f), i == 1 ? GREEN : GREY);
            break;
        }
        case "guitar": {
            M m = body * M.T(1.5f, 8f, -1.5f) * M.Roll(-.35f);
            Add(gBody, m * M.T(4.5f, 0, 0), CORAL);
            Add(gWaist, m * M.T(-1.5f, 0, 0), CORAL);
            Add(gLens, m * M.T(4f, 1.4f, 0) * M.S(.45f, 1, .6f), DARK);
            Add(gNeck, m * M.T(-11.5f, .4f, 0), WOOD);
            Add(gWaist, m * M.T(-20f, .4f, 0) * M.S(.5f, .6f, .6f), DARK);
            break;
        }
        case "desk": {
            M m = M.Yaw(.5f) * M.T(0, 17f, 0);
            Add(top, m * M.T(0, 0, 12.6f), WOOD, 2);
            for (int a = -1; a <= 1; a += 2) {
                Add(leg, m * M.T(a * 11.4f, 4f, 7.6f), WOOD, 2);
                Add(leg, m * M.T(a * 11.4f, 4f, 4.2f), WOOD, 2);
                Add(leg, m * M.T(a * 11.4f, -4f, 4.2f), WOOD, 2);
            }
            Add(lapBase, m * M.T(-1.5f, -.6f, 13.8f) * M.S(.85f, .8f, 1), GREY, 2);
            Add(lapLid, m * M.T(-1.5f, 3.4f, 17.6f) * M.Pitch(-.2f) * M.S(.85f, 1, .8f), GREY, 2);
            Add(mug, m * M.T(9.4f, 0, 15.6f) * M.S(.8f, .8f, .7f), CORAL, 2);
            break;
        }
        case "stop": {
            M m = rh * M.Id;
            m.a = 1;
            m.b = 0;
            m.c = 0;
            m.d = 0;
            m.e = 1;
            m.f = 0;
            m.g = 0;
            m.h = 0;
            m.i = 1;
            m = m * M.Roll((float)Math.Sin(k.PropT * 5) * .1f);
            Add(pole, m * M.T(0, 0, 4f), GREY);
            Add(sign, m * M.T(0, .6f, 17f) * M.S(1.14f, .8f, 1.14f), WHITE);
            Add(sign, m * M.T(0, 1.2f, 17f), RED);
            Add(signB, m * M.T(0, 2.2f, 17f), WHITE);
            break;
        }
        case "card": {
            M m = rh;
            m.x = (rh.x + lh.x) / 2;
            m.y = (rh.y + lh.y) / 2 + 2;
            m.z = (rh.z + lh.z) / 2;
            M r = M.Id;
            r.x = m.x;
            r.y = m.y;
            r.z = m.z;
            r = r * M.Yaw(k.Side);
            Add(card, r * M.T(0, 0, 1f), WHITE);
            for (int i = 0; i < 3; i++)
                Add(signB, r * M.T(i == 2 ? -1.6f : 0, .7f, 4f - i * 2.8f) * M.S(i == 2 ? .8f : 1.2f, 1, .45f),
                    i == 0 ? GREEN : GREY);
            break;
        }
        case "rain": {
            M m = M.Id;
            m.x = rh.x;
            m.y = rh.y;
            m.z = rh.z;
            m = m * M.Roll((float)Math.Sin(k.PropT * 2) * .05f);
            Add(pole, m * M.T(0, 0, 8f), WOOD);
            Add(pole, m * M.T(0, 0, 24f), WOOD);
            Add(dome, m * M.T(-3f, 0, 32f) * M.S(1.15f, 1, 1), CORAL);
            break;
        }
        case "ball":
            Add(orb, rh * M.T(0, 4.6f, -1f) * M.S(1.6f, 1.6f, 1.6f), CORAL);
            break;
        case "flakes":
            Add(mug, lh * M.T(0, 2.2f, .4f), CORAL);
            break;
        case "pillow":
            Add(pillow, root * M.T(0, -9, 30), PALE);
            break;
        case "mic":
            Add(mic, rh * M.T(0, 1.5f, 2.6f), DARK);
            Add(ball, rh * M.T(0, 1.5f, 6f), GREY);
            break;
        case "keys": {
            M m = body * M.T(0, 12, -1.5f) * M.Pitch(-1.1f);
            Add(key, m, DARK);
            Add(key, m * M.T(0, -.9f, -1.2f) * M.S(.9f, .8f, .55f), PALE);
            break;
        }
        }
    }

    void Raster(Part a, float up) {
        float[] v = a.m.v, n = a.m.n;
        int[] t = a.m.t;
        M x = a.x;
        int c = v.Length / 3;
        if (tv.Length < c * 4)
            tv = new float[c * 4];
        for (int i = 0; i < c; i++) {
            float vx = v[i * 3], vy = v[i * 3 + 1], vz = v[i * 3 + 2], X = x.a * vx + x.b * vy + x.c * vz + x.x,
                  Y = x.d * vx + x.e * vy + x.f * vz + x.y, Z = x.g * vx + x.h * vy + x.i * vz + x.z + up;
            float nx = n[i * 3], ny = n[i * 3 + 1], nz = n[i * 3 + 2], NX = x.a * nx + x.b * ny + x.c * nz,
                  NY = x.d * nx + x.e * ny + x.f * nz, NZ = x.g * nx + x.h * ny + x.i * nz,
                  l = (float)Math.Sqrt(NX * NX + NY * NY + NZ * NZ) + 1e-6f;
            tv[i * 4] = OX + X;
            tv[i * 4 + 1] = OY - (Z * CP - Y * SP);
            tv[i * 4 + 2] = Y * CP + Z * SP;
            tv[i * 4 + 3] = 1.75f + (-NX * .42f + NY * .50f + NZ * .76f) / l * 2.0f;
        }
        for (int q = 0; q < t.Length; q += 3) {
            int A = t[q] * 4, B = t[q + 1] * 4, C = t[q + 2] * 4;
            float ax = tv[A], ay = tv[A + 1], bx = tv[B], by = tv[B + 1], cx = tv[C], cy = tv[C + 1],
                  ar = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay);
            if (Math.Abs(ar) < 1e-5f)
                continue;
            int x0 = Math.Max(0, (int)Math.Ceiling(Math.Min(ax, Math.Min(bx, cx)))),
                x1 = Math.Min(W - 1, (int)Math.Floor(Math.Max(ax, Math.Max(bx, cx)))),
                y0 = Math.Max(0, (int)Math.Ceiling(Math.Min(ay, Math.Min(by, cy)))),
                y1 = Math.Min(H - 1, (int)Math.Floor(Math.Max(ay, Math.Max(by, cy))));
            for (int y = y0; y <= y1; y++)
                for (int X = x0; X <= x1; X++) {
                    float w1 = ((X - ax) * (cy - ay) - (cx - ax) * (y - ay)) / ar,
                          w2 = ((bx - ax) * (y - ay) - (X - ax) * (by - ay)) / ar, w0 = 1 - w1 - w2;
                    if (w0 < -1e-4f || w1 < -1e-4f || w2 < -1e-4f)
                        continue;
                    float z = w0 * tv[A + 2] + w1 * tv[B + 2] + w2 * tv[C + 2];
                    int i = y * W + X;
                    if (z <= zb[i])
                        continue;
                    zb[i] = z;
                    int col = -1;
                    if (a.tag == 1) {
                        int i0 = t[q] * 3, i1 = t[q + 1] * 3, i2 = t[q + 2] * 3;
                        float lx = w0 * v[i0] + w1 * v[i1] + w2 * v[i2], ly = w0 * v[i0 + 1] + w1 * v[i1 + 1] + w2 * v[i2 + 1],
                              lz = w0 * v[i0 + 2] + w1 * v[i1 + 2] + w2 * v[i2 + 2];
                        if (ly > .5f) {
                            int fx = (int)Math.Floor(FW / 2f + lx * 1.0f), fy = (int)Math.Floor(FH / 2f - lz * 1.0f);
                            if (fx >= 0 && fy >= 0 && fx < FW && fy < FH && face[fy * FW + fx] != 0)
                                col = face[fy * FW + fx];
                        }
                    }
                    if (col < 0) {
                        float s = w0 * tv[A + 3] + w1 * tv[B + 3] + w2 * tv[C + 3] + BAY[(y & 3) * 4 + (X & 3)] * .35f;
                        int r = (int)Math.Round(s);
                        col = a.ramp[r < 0 ? 0 : r > 4 ? 4 : r];
                    }
                    Px[i] = unchecked((int)0xff000000) | col;
                }
        }
    }
    void Outline() {
        const int O = unchecked((int)0xff03100a);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++) {
                int i = y * W + x;
                if (zb[i] > -1e8f)
                    continue;
                if ((x > 0 && zb[i - 1] > -1e8f) || (x < W - 1 && zb[i + 1] > -1e8f) || (y > 0 && zb[i - W] > -1e8f) ||
                    (y < H - 1 && zb[i + W] > -1e8f))
                    Px[i] = O;
            }
    }

    // ---------- his face ----------
    const int E1 = 0x7dffc0, E2 = 0xf0fff8;
    void F(int x, int y, int c) {
        if (x >= 1 && y >= 1 && x < FW - 1 && y < FH - 1)
            face[y * FW + x] = c;
    }
    void FR(int x, int y, int w, int h, int c) {
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
                F(x + i, y + j, c);
    }
    void Pic(int x, int y, string[] s, int c) {
        for (int j = 0; j < s.Length; j++)
            for (int i = 0; i < s[j].Length; i++)
                if (s[j][i] != ' ')
                    F(x + i, y + j, s[j][i] == '*' ? E2 : c);
    }
    void Face(Look k) {
        Array.Clear(face, 0, face.Length);
        int gx = (int)Math.Round(k.GazeX * 2.4f), gy = (int)Math.Round(k.GazeY * 1.6f), L = 5 + gx, Rr = 14 + gx, y = 4 + gy;
        string e = k.Eyes;
        if (k.Blink > .5f && (e == "open" || e == "wide" || e == "angry" || e == "sad" || e == "sleepy")) {
            FR(L, y + 3, 5, 1, E1);
            FR(Rr, y + 3, 5, 1, E1);
        } else
            for (int s = 0; s < 2; s++) {
                int x = s == 0 ? L : Rr;
                bool l = s == 0;
                switch (e) {
                case "happy":
                    Pic(x, y + 1, new string[] { " ### ", "## ##", "#   #" }, E1);
                    break;
                case "wink":
                    if (l)
                        Pic(x, y, new string[] { " ### ", "#**##", "#**##", "#####", "#####", " ### " }, E1);
                    else
                        Pic(x, y + 2, new string[] { "##   ", " ### ", "##   " }, E1);
                    break;
                case "wide":
                    Pic(x - 0, y - 1, new string[] { " ### ", "#**##", "#**##", "#####", "#####", "#####", "#####", " ### " },
                        E1);
                    break;
                case "angry":
                    Pic(x, y,
                        l ? new string[] { "#    ", "###  ", "#####", "#**##", "#####", " ### " }
                          : new string[] { "    #", "  ###", "#####", "#**##", "#####", " ### " },
                        E1);
                    break;
                case "sad":
                    Pic(x, y,
                        l ? new string[] { "    #", "  ###", " ####", "#**##", "#####", " ### " }
                          : new string[] { "#    ", "###  ", "#### ", "#**##", "#####", " ### " },
                        E1);
                    break;
                case "sleepy":
                    Pic(x, y + 2, new string[] { "#####", "#####", " ### " }, E1);
                    break;
                case "closed":
                    Pic(x, y + 3, new string[] { "#   #", " ### " }, E1);
                    break;
                case "x":
                    Pic(x, y, new string[] { "#   #", " # # ", "  #  ", " # # ", "#   #" }, 0xff9d7f);
                    break;
                case "dizzy": {
                    int q = (int)(k.PropT * 8) % 4;
                    string[][] sp = { new string[] { " ### ", "#   #", "# # #", "#  ##", " #   " },
                                      new string[] { " ##  ", "#   #", "# # #", "##  #", "  ## " },
                                      new string[] { "   # ", "##  #", "# # #", "#   #", " ### " },
                                      new string[] { " ##  ", "#  ##", "# # #", "#   #", "  ## " } };
                    Pic(x, y, sp[q], E1);
                    break;
                }
                case "heart":
                    Pic(x, y + 1, new string[] { "## ##", "#####", "#####", " ### ", "  #  " }, 0xff8fa8);
                    break;
                case "squint":
                    FR(x, y + 3, 5, 2, E1);
                    break;
                case "unamused":
                    Pic(x, y + 1, new string[] { "#####", "#**##", "#####" }, E1);
                    FR(x, y, 5, 1, 0x1fa467);
                    break;
                default:
                    Pic(x, y, new string[] { " ### ", "#**##", "#**##", "#####", "#####", " ### " }, E1);
                    break;
                }
            }
        int m = 9 + gx, my = 12 + Math.Min(gy, 0) + 0;
        string mo = k.Mouth;
        if (k.Talk > .12f)
            mo = k.Talk > .6f ? "big" : k.Talk > .3f ? "mid" : "flat";
        switch (mo) {
        case "smile":
            Pic(m, my, new string[] { "#    #", " #### " }, E1);
            break;
        case "flat":
            FR(m + 1, my + 1, 4, 1, E1);
            break;
        case "mid":
            FR(m + 1, my, 4, 2, E1);
            break;
        case "big":
            Pic(m, my - 1, new string[] { " #### ", "######", " #### " }, E1);
            break;
        case "o":
            Pic(m + 1, my - 1, new string[] { " ## ", "#  #", " ## " }, E1);
            break;
        case "frown":
            Pic(m, my, new string[] { " #### ", "#    #" }, E1);
            break;
        case "wavy":
            Pic(m, my, new string[] { " #  # ", "# ## #" }, E1);
            break;
        case "smirk":
            Pic(m + 1, my, new string[] { "    #", "#### " }, E1);
            break;
        case "grin":
            Pic(m - 1, my - 1, new string[] { "########", " #****# ", "  ####  " }, E1);
            break;
        }
    }

    // ---------- little symbols that float around him ----------
    static readonly Dictionary<string, string[]> G = new Dictionary<string, string[]> {
        { "z", new string[] { "####", "  # ", " #  ", "####" } },
        { "heart", new string[] { " # # ", "#####", "#####", " ### ", "  #  " } },
        { "star", new string[] { "  #  ", " ### ", "#####", " ### ", "  #  " } },
        { "note", new string[] { "  ## ", "  # #", "  #  ", "###  ", "###  " } },
        { "drop", new string[] { " # ", " # ", "###", "###", " # " } },
        { "bang", new string[] { "##", "##", "##", "  ", "##" } },
        { "what", new string[] { "### ", "  ##", " ## ", "    ", " ## " } },
        { "puff", new string[] { " ## ", "####", "####", " ## " } },
        { "rock", new string[] { "   ###   ", "  #####  ", " ####### ", "#########", "#########", " ####### " } },
        { "paper", new string[] { "####### ", "#     ##", "# ### ##", "#     ##", "# ### ##", "#     ##", "########" } },
        { "scissors", new string[] { "#     #", "##   ##", " ## ## ", "  ###  ", "   #   ", " ## ## ", "#  #  #", " ## ## " } },
        { "plus", new string[] { " # ", "###", " # " } },
        { "drip", new string[] { "#", "#" } },
        { "corn", new string[] { " ## ", "####", " ###" } },
        { "dot", new string[] { "##", "##" } },
        { "bulb", new string[] { " ### ", "#####", "#####", " ### ", " ### ", "  #  " } },
        { "line", new string[] { "#", "#", "#" } }
    };
    // One picture of any thing on its own, for the ball he fetches.
    public void Thing(string what) {
        parts.Clear();
        M big = M.T(0, 0, 40) * M.Roll(.4f) * M.S(1.7f, 1.7f, 1.7f);
        Add(orb, big, CORAL);
        Add(signB, big * M.S(.79f, 9.2f, .5f), WHITE);
        Array.Clear(Px, 0, Px.Length);
        for (int i = 0; i < zb.Length; i++)
            zb[i] = -1e9f;
        foreach (Part a in parts)
            Raster(a, 0);
        Outline();
    }
    void Glyph(Bit b) {
        string[] s;
        if (!G.TryGetValue(b.Kind, out s))
            return;
        float q = b.T / b.Life;
        if (q > .8f && ((int)(b.T * 24) & 1) == 0)
            return;
        int X = (int)Math.Round(b.X - s[0].Length / 2f), Y = (int)Math.Round(b.Y - s.Length / 2f);
        for (int pass = 0; pass < 2; pass++)
            for (int j = 0; j < s.Length; j++)
                for (int i = 0; i < s[j].Length; i++)
                    if (s[j][i] == '#') {
                        if (pass == 0) {
                            P(X + i - 1, Y + j, 0x03100a);
                            P(X + i + 1, Y + j, 0x03100a);
                            P(X + i, Y + j - 1, 0x03100a);
                            P(X + i, Y + j + 1, 0x03100a);
                        } else
                            P(X + i, Y + j, b.Col);
                    }
    }
    void P(int x, int y, int c) {
        if (x >= 0 && y >= 0 && x < W && y < H)
            Px[y * W + x] = unchecked((int)0xff000000) | c;
    }
}
}
