// Finds things on the screen that he can hold on to: lines of text, headings, pictures.
// It only looks for edges. It can't read, and the picture never leaves this function.
using System;
using System.Collections.Generic;

namespace Curry {
static class Eyes {
    // lum: brightness of each pixel, w x h, whose top left corner is at (ox, oy) on the screen.
    public static List<Surf> Find(byte[] lum, int w, int h, int ox, int oy, float u, ref long id) {
        const int CW = 12, CH = 3;
        int cols = w / CW, rows = h / CH;
        bool[] busy = new bool[cols * rows];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++) {
                int n = 0;
                for (int y = 0; y < CH; y++) {
                    int p = (r * CH + y) * w + c * CW;
                    for (int x = 0; x < CW - 1; x++) {
                        int a = lum[p + x] - lum[p + x + 1];
                        if (a > 36 || a < -36)
                            n++;
                    }
                }
                busy[r * cols + c] = n >= 3;
            }
        List<Surf> found = new List<Surf>();
        int min = (int)Math.Ceiling(64 * u / CW);
        for (int r = 2; r < rows - 3; r++) {
            int c = 0;
            while (c < cols) {
                if (!busy[r * cols + c] && !(r + 1 < rows && busy[(r + 1) * cols + c])) {
                    c++;
                    continue;
                }
                int start = c, gap = 0, end = c;
                while (c < cols && gap <= 2) {
                    if (busy[r * cols + c] || busy[(r + 1) * cols + c]) {
                        end = c;
                        gap = 0;
                    } else
                        gap++;
                    c++;
                }
                int len = end - start + 1;
                if (len < min)
                    continue;
                int above = 0, below = 0;
                for (int q = start; q <= end; q++) {
                    if (busy[(r - 1) * cols + q])
                        above++;
                    if (busy[(r + 1) * cols + q] || busy[(r + 2) * cols + q])
                        below++;
                }
                if (above * 6 > len || below * 2 < len)
                    continue;
                float x0 = ox + start * CW, x1 = ox + (end + 1) * CW, Y = oy + r * CH;
                bool dup = false;
                foreach (Surf s in found)
                    if (Math.Abs(s.Y - Y) < 9 && s.X0 < x1 && s.X1 > x0) {
                        dup = true;
                        break;
                    }
                if (dup)
                    continue;
                found.Add(new Surf { X0 = x0, X1 = x1, Y = Y, Left = x0, Id = id-- });
            }
        }
        return found;
    }
    // A rough fingerprint of a line, used to notice when you scroll it away.
    public static int[] Print(byte[] lum, int w, int h) {
        const int B = 24;
        int[] f = new int[B];
        for (int b = 0; b < B; b++) {
            int a = b * w / B, z = Math.Max(a + 1, (b + 1) * w / B), n = 0, t = 0;
            for (int y = 0; y < h; y++)
                for (int x = a; x < z && x < w; x++) {
                    t += lum[y * w + x];
                    n++;
                }
            f[b] = n == 0 ? 0 : t / n;
        }
        return f;
    }
    public static bool Same(int[] a, int[] b, float hideFrom, float hideTo) {
        int n = 0, bad = 0;
        for (int i = 0; i < a.Length; i++) {
            float q = (i + .5f) / a.Length;
            if (q > hideFrom && q < hideTo)
                continue;
            n++;
            if (Math.Abs(a[i] - b[i]) > 14)
                bad++;
        }
        return n < 4 || bad * 3 < n;
    }
}
}
