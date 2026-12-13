using System.Collections.Generic;
using UnityEngine;

// HollowHollow - every sprite of the game is painted here by code (pixel art),
// so the project needs no imported image.
public static class HHArt
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Color32 C(int r, int g, int b, int a = 255)
    {
        return new Color32((byte)r, (byte)g, (byte)b, (byte)a);
    }

    // Palette
    static readonly Color32 OUT = C(14, 16, 24);
    static readonly Color32 CLOAK = C(46, 56, 82);
    static readonly Color32 CLOAK2 = C(32, 38, 58);
    static readonly Color32 MASK = C(236, 236, 242);
    static readonly Color32 MASK2 = C(190, 192, 206);
    static readonly Color32 EYE = C(10, 10, 16);
    static readonly Color32 SCARF = C(176, 50, 64);
    static readonly Color32 LEG = C(26, 28, 40);
    static readonly Color32 BLADE = C(214, 218, 232);

    public class Pix
    {
        public int w, h;
        public Color32[] p;

        public Pix(int w, int h)
        {
            this.w = w; this.h = h;
            p = new Color32[w * h];
        }

        public void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int i = y * w + x;
            if (c.a >= 255) { p[i] = c; return; }
            float a = c.a / 255f;
            Color32 d = p[i];
            float da = d.a / 255f;
            float oa = a + da * (1f - a);
            if (oa <= 0.001f) return;
            p[i] = new Color32(
                (byte)((c.r * a + d.r * da * (1f - a)) / oa),
                (byte)((c.g * a + d.g * da * (1f - a)) / oa),
                (byte)((c.b * a + d.b * da * (1f - a)) / oa),
                (byte)(oa * 255f));
        }

        public Color32 Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return new Color32(0, 0, 0, 0);
            return p[y * w + x];
        }

        public void Fill(Color32 c)
        {
            for (int i = 0; i < p.Length; i++) p[i] = c;
        }

        public void Rect(int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    Set(x, y, c);
        }

        public void RoundRect(int x0, int y0, int x1, int y1, Color32 c)
        {
            Rect(x0 + 1, y0, x1 - 1, y1, c);
            Rect(x0, y0 + 1, x0, y1 - 1, c);
            Rect(x1, y0 + 1, x1, y1 - 1, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            int x0 = Mathf.FloorToInt(cx - rx - 1), x1 = Mathf.CeilToInt(cx + rx + 1);
            int y0 = Mathf.FloorToInt(cy - ry - 1), y1 = Mathf.CeilToInt(cy + ry + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
        }

        public void Disc(float cx, float cy, float r, Color32 c)
        {
            Ellipse(cx, cy, r, r, c);
        }

        public void Line(float x0, float y0, float x1, float y1, float thick, Color32 c)
        {
            float len = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            int steps = Mathf.Max(1, Mathf.CeilToInt(len * 2f));
            float r = Mathf.Max(0.5f, thick * 0.5f);
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                float px = Mathf.Lerp(x0, x1, t), py = Mathf.Lerp(y0, y1, t);
                int ix0 = Mathf.FloorToInt(px - r), ix1 = Mathf.CeilToInt(px + r);
                int iy0 = Mathf.FloorToInt(py - r), iy1 = Mathf.CeilToInt(py + r);
                for (int y = iy0; y <= iy1; y++)
                    for (int x = ix0; x <= ix1; x++)
                    {
                        float dx = x + 0.5f - px, dy = y + 0.5f - py;
                        if (dx * dx + dy * dy <= r * r)
                        {
                            int i = y * w + x;
                            if (x >= 0 && y >= 0 && x < w && y < h && !(p[i].r == c.r && p[i].g == c.g && p[i].b == c.b && c.a == 255))
                                Set(x, y, c);
                        }
                    }
            }
        }

        public void Outline(Color32 c)
        {
            Color32[] copy = (Color32[])p.Clone();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (copy[y * w + x].a != 0) continue;
                    bool n = false;
                    if (x > 0 && copy[y * w + x - 1].a > 100) n = true;
                    else if (x < w - 1 && copy[y * w + x + 1].a > 100) n = true;
                    else if (y > 0 && copy[(y - 1) * w + x].a > 100) n = true;
                    else if (y < h - 1 && copy[(y + 1) * w + x].a > 100) n = true;
                    if (n) p[y * w + x] = c;
                }
        }
    }

    static Sprite Make(string key, Pix px, Vector2 pivot, float ppu, bool smooth = false, Vector4 border = default(Vector4))
    {
        if (exportMode)
            exported.Add(new Entry { key = key, pix = px, pivot = pivot, ppu = ppu, smooth = smooth, border = border });
        var t = new Texture2D(px.w, px.h, TextureFormat.RGBA32, false);
        t.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        t.SetPixels32(px.p);
        t.Apply(false, !exportMode);
        t.name = key;
        var s = Sprite.Create(t, new Rect(0, 0, px.w, px.h), pivot, ppu, 0, SpriteMeshType.FullRect, border);
        s.name = key;
        cache[key] = s;
        return s;
    }

    // ---- Real asset files -------------------------------------------------
    // Every sprite is first looked up in Assets/HollowHollow/Resources/Art/<key>.png
    // (exported by the menu "HollowHollow > Export Art PNGs"). Redraw those PNGs in
    // any paint program and the game uses your version. The code below is only the
    // fallback used when a PNG is missing.
    public static bool exportMode;
    public class Entry { public string key; public Pix pix; public Vector2 pivot; public float ppu; public bool smooth; public Vector4 border; }
    public static readonly List<Entry> exported = new List<Entry>();

    static bool Cached(string key, out Sprite s)
    {
        if (exportMode) { s = null; return false; }
        if (cache.TryGetValue(key, out s) && s != null) return true;
        s = Resources.Load<Sprite>("Art/" + key);
        if (s != null) { cache[key] = s; return true; }
        return false;
    }

    // Draws every sprite once (used by the PNG exporter).
    public static void GenerateAll()
    {
        exported.Clear();
        foreach (var pose in new[] { "idle", "run", "jump", "fall", "attack" })
        {
            int n = pose == "idle" ? 2 : pose == "run" ? 4 : 1;
            for (int i = 0; i < n; i++) Hero(pose, i);
        }
        Crawler(0); Crawler(1); Fly(0); Fly(1);
        for (int v = 0; v < 4; v++) { Tile(true, v); Tile(false, v); }
        Spikes(); Orb(); MaskIcon(true); MaskIcon(false); Gate(); Lantern(); Slash();
        Circle(); Round(); Background(0); Background(1);
    }

    // Unity may keep static fields between Play sessions in the editor: start clean.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache()
    {
        cache.Clear();
    }

    // ---------------------------------------------------------------- HERO
    // poses: idle(0-1) run(0-3) jump fall attack
    public static Sprite Hero(string pose, int frame)
    {
        string key = "hero_" + pose + frame;
        Sprite cached;
        if (Cached(key, out cached)) return cached;

        int bob = 0, legL = 0, legR = 0, flutter = 1;
        bool tuck = false, blade = false, spread = false;
        switch (pose)
        {
            case "idle":
                bob = frame == 1 ? -1 : 0;
                break;
            case "run":
                int[] lx = { 2, 0, -2, 0 };
                legL = lx[frame % 4];
                legR = -lx[frame % 4];
                bob = (frame % 2 == 1) ? 1 : 0;
                flutter = 2 + frame % 2;
                break;
            case "jump":
                tuck = true; flutter = 1;
                break;
            case "fall":
                spread = true; flutter = 3;
                break;
            case "attack":
                blade = true; flutter = 2;
                break;
        }

        var p = new Pix(32, 32);
        // legs
        if (tuck)
        {
            p.Rect(12, 2, 14, 5, LEG);
            p.Rect(17, 3, 19, 5, LEG);
        }
        else if (spread)
        {
            p.Rect(11, 0, 13, 4, LEG);
            p.Rect(18, 1, 20, 4, LEG);
        }
        else
        {
            p.Rect(12 + legL, 0, 14 + legL, 4, LEG);
            p.Rect(17 + legR, 0, 19 + legR, 4, LEG);
        }
        // cloak
        for (int y = 3; y <= 15; y++)
        {
            float hw = 4.5f + (15 - y) * 0.33f;
            int xl = Mathf.RoundToInt(16 - hw) - (y <= 7 ? flutter : 0);
            int xr = Mathf.RoundToInt(16 + hw);
            p.Rect(xl, y + bob, xr - 1, y + bob, CLOAK);
        }
        for (int x = 8; x < 24; x += 3) p.Set(x - flutter, 3 + bob, CLOAK2);
        p.Rect(15, 5 + bob, 15, 12 + bob, CLOAK2);
        p.Rect(19, 6 + bob, 19, 11 + bob, CLOAK2);
        // scarf
        p.Rect(11, 14 + bob, 20, 15 + bob, SCARF);
        p.Rect(9 - flutter, 13 + bob, 11, 14 + bob, SCARF);
        p.Set(8 - flutter, 12 + bob, SCARF);
        // head / mask
        float hy = 21 + bob;
        p.Ellipse(16, hy, 7.2f, 6.6f, MASK);
        p.Rect(10, (int)hy - 5, 22, (int)hy - 5, MASK2);
        p.Ellipse(14.2f, hy - 0.5f, 1.7f, 2.6f, EYE);
        p.Ellipse(19.6f, hy - 0.5f, 1.7f, 2.6f, EYE);
        // one curved horn
        int hyi = (int)hy;
        p.Rect(15, hyi + 6, 17, hyi + 7, MASK);
        p.Rect(16, hyi + 8, 18, hyi + 9, MASK);
        p.Rect(18, hyi + 10, 19, hyi + 10, MASK);
        // crack
        p.Set(11, hyi + 3, MASK2); p.Set(12, hyi + 2, MASK2); p.Set(11, hyi + 1, MASK2);
        // weapon
        if (blade)
        {
            p.Rect(21, 9 + bob, 23, 11 + bob, CLOAK);
            p.Line(23, 10.5f + bob, 31, 11.5f + bob, 1.4f, BLADE);
        }
        else
        {
            p.Line(10, 9 + bob, 6, 4 + bob, 1.2f, BLADE);
        }
        p.Outline(OUT);
        return Make(key, p, new Vector2(0.5f, 0f), 26f);
    }

    // ---------------------------------------------------------------- ENEMIES
    public static Sprite Crawler(int frame)
    {
        string key = "crawler" + frame;
        Sprite cached;
        if (Cached(key, out cached)) return cached;
        var SHELL = C(54, 60, 88); var SHELL2 = C(36, 40, 62); var HI = C(88, 96, 130);
        var p = new Pix(36, 24);
        p.Ellipse(15, 5, 12.5f, 10, SHELL);
        for (int x = 9; x <= 21; x += 6)
            for (int y = 3; y < 15; y++)
                if (p.Get(x, y).a > 0) p.Set(x, y, SHELL2);
        p.Ellipse(13, 11, 6, 2, HI);
        for (int i = 0; i < 4; i++)
        {
            int off = frame == 1 ? (i % 2 == 0 ? 1 : -1) : 0;
            int x = 6 + i * 6 + off;
            p.Rect(x, 0, x + 1, 2, LEG);
        }
        p.Ellipse(28, 6, 5.5f, 5, MASK);
        p.Ellipse(29.5f, 6.5f, 1.3f, 2f, EYE);
        p.Line(26, 10, 24, 15, 1.4f, MASK);
        p.Line(30, 10, 33, 15, 1.4f, MASK);
        p.Outline(OUT);
        return Make(key, p, new Vector2(0.5f, 0f), 26f);
    }

    public static Sprite Fly(int frame)
    {
        string key = "fly" + frame;
        Sprite cached;
        if (Cached(key, out cached)) return cached;
        var B = C(188, 214, 170); var B2 = C(146, 174, 132); var WING = C(220, 236, 255, 150); var GLOW = C(255, 238, 150);
        var p = new Pix(28, 28);
        if (frame == 0)
        {
            p.Ellipse(8, 19, 6, 3.5f, WING);
            p.Ellipse(20, 19, 6, 3.5f, WING);
        }
        else
        {
            p.Ellipse(7, 14, 6, 2.5f, WING);
            p.Ellipse(21, 14, 6, 2.5f, WING);
        }
        p.Ellipse(14, 11, 7, 6.5f, B);
        for (int x = 7; x < 22; x++)
        {
            if (p.Get(x, 7).a > 200) p.Set(x, 7, B2);
            if (p.Get(x, 5).a > 200) p.Set(x, 5, B2);
        }
        p.Ellipse(11.5f, 12, 1.5f, 2.2f, EYE);
        p.Ellipse(16.5f, 12, 1.5f, 2.2f, EYE);
        p.Line(12, 17, 10, 23, 1f, LEG);
        p.Line(16, 17, 18, 23, 1f, LEG);
        p.Disc(10, 24, 1.6f, GLOW);
        p.Disc(18, 24, 1.6f, GLOW);
        p.Outline(OUT);
        return Make(key, p, new Vector2(0.5f, 0.5f), 26f);
    }

    // ---------------------------------------------------------------- WORLD
    public static Sprite Tile(bool top, int variant)
    {
        string key = "tile" + (top ? "T" : "F") + variant;
        Sprite cached;
        if (Cached(key, out cached)) return cached;
        var rng = new System.Random(variant * 977 + (top ? 13 : 0));
        var p = new Pix(32, 32);
        p.Fill(C(28, 30, 42));
        for (int r = 0; r < 4; r++)
        {
            int y0 = r * 8;
            for (int c = -1; c < 3; c++)
            {
                int x0 = c * 16 + (r % 2 == 1 ? 8 : 0);
                int v = rng.Next(-6, 7);
                var stone = C(48 + v, 52 + v, 70 + v);
                p.RoundRect(x0 + 1, y0 + 1, x0 + 14, y0 + 6, stone);
                p.Rect(x0 + 2, y0 + 6, x0 + 13, y0 + 6, C(62 + v, 67 + v, 88 + v));
                if (rng.Next(0, 3) == 0) p.Set(x0 + rng.Next(3, 12), y0 + rng.Next(2, 5), C(34, 36, 50));
            }
        }
        if (top)
        {
            var MOSS = C(58, 96, 66); var MOSS2 = C(94, 142, 86);
            p.Rect(0, 26, 31, 31, MOSS);
            for (int x = 0; x < 32; x += 2)
            {
                int d = rng.Next(0, 5);
                p.Rect(x, 26 - d, x + 1, 26, MOSS);
                int g = rng.Next(1, 4);
                p.Rect(x, 32 - g, x, 31, MOSS2);
            }
        }
        return Make(key, p, new Vector2(0.5f, 0.5f), 32f);
    }

    public static Sprite Spikes()
    {
        Sprite cached;
        if (Cached("spikes", out cached)) return cached;
        var p = new Pix(32, 32);
        var S = C(196, 200, 214); var S2 = C(138, 142, 160);
        p.Rect(0, 0, 31, 3, C(40, 44, 58));
        for (int i = 0; i < 3; i++)
        {
            float cx = 5.5f + i * 10.5f;
            for (int y = 3; y <= 20; y++)
            {
                float hw = 4.5f * (1f - (y - 3) / 18f);
                p.Rect(Mathf.RoundToInt(cx - hw), y, Mathf.RoundToInt(cx), y, S);
                p.Rect(Mathf.RoundToInt(cx) + 1, y, Mathf.RoundToInt(cx + hw), y, S2);
            }
        }
        p.Outline(OUT);
        return Make("spikes", p, new Vector2(0.5f, 0f), 32f);
    }

    public static Sprite Orb()
    {
        Sprite cached;
        if (Cached("orb", out cached)) return cached;
        var p = new Pix(16, 16);
        p.Disc(8, 8, 7.5f, C(120, 170, 255, 70));
        p.Disc(8, 8, 5, C(206, 228, 255));
        p.Disc(6.5f, 9.5f, 1.8f, C(255, 255, 255));
        return Make("orb", p, new Vector2(0.5f, 0.5f), 32f);
    }

    public static Sprite MaskIcon(bool full)
    {
        string key = "mask" + full;
        Sprite cached;
        if (Cached(key, out cached)) return cached;
        var p = new Pix(24, 30);
        var M = full ? MASK : C(58, 62, 80);
        var E = full ? EYE : C(30, 32, 44);
        p.Ellipse(12, 12, 9, 10, M);
        p.Ellipse(8.5f, 12, 2f, 3.2f, E);
        p.Ellipse(15.5f, 12, 2f, 3.2f, E);
        p.Rect(11, 21, 13, 23, M);
        p.Rect(12, 24, 14, 26, M);
        p.Rect(14, 27, 15, 27, M);
        p.Outline(OUT);
        return Make(key, p, new Vector2(0.5f, 0.5f), 36f);
    }

    public static Sprite Gate()
    {
        Sprite cached;
        if (Cached("gate", out cached)) return cached;
        var p = new Pix(64, 96);
        var ST = C(76, 82, 104); var ST2 = C(54, 58, 76);
        p.Ellipse(32, 44, 19, 38, C(140, 186, 255, 90));
        p.Ellipse(32, 40, 12, 30, C(196, 224, 255, 140));
        p.Ellipse(32, 36, 6, 18, C(240, 248, 255, 170));
        p.Rect(4, 0, 13, 66, ST);
        p.Rect(50, 0, 59, 66, ST);
        p.Rect(4, 0, 5, 66, ST2);
        p.Rect(50, 0, 51, 66, ST2);
        for (int y = 60; y < 96; y++)
            for (int x = 0; x < 64; x++)
            {
                float dx = x + 0.5f - 32, dy = y + 0.5f - 62;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= 19 && d <= 28 && dy >= -2) p.Set(x, y, ST);
            }
        p.Disc(32, 86, 3.5f, C(140, 226, 255));
        p.Rect(0, 0, 63, 5, ST2);
        p.Outline(OUT);
        return Make("gate", p, new Vector2(0.5f, 0f), 32f);
    }

    public static Sprite Lantern()
    {
        Sprite cached;
        if (Cached("lantern", out cached)) return cached;
        var p = new Pix(14, 42);
        p.Rect(6, 0, 7, 32, C(40, 42, 54));
        p.Rect(3, 0, 10, 2, C(40, 42, 54));
        p.Rect(3, 31, 10, 39, C(56, 58, 70));
        p.Rect(4, 32, 9, 38, C(255, 222, 140));
        p.Rect(6, 40, 7, 41, C(56, 58, 70));
        p.Outline(OUT);
        return Make("lantern", p, new Vector2(0.5f, 0f), 32f);
    }

    public static Sprite Slash()
    {
        Sprite cached;
        if (Cached("slash", out cached)) return cached;
        var p = new Pix(48, 40);
        for (int y = 0; y < 40; y++)
            for (int x = 0; x < 48; x++)
            {
                float dx1 = x + 0.5f - 14, dy1 = y + 0.5f - 20;
                float dx2 = x + 0.5f - 6, dy2 = y + 0.5f - 20;
                bool inA = dx1 * dx1 + dy1 * dy1 <= 19 * 19;
                bool inB = dx2 * dx2 + dy2 * dy2 <= 17 * 17;
                if (inA && !inB && x > 12)
                {
                    float fade = 1f - Mathf.Abs(dy1) / 19f;
                    p.Set(x, y, C(255, 255, 255, (int)(60 + 180 * fade)));
                }
            }
        return Make("slash", p, new Vector2(0.3f, 0.5f), 32f);
    }

    // ---------------------------------------------------------------- UI / BG
    public static Sprite Circle()
    {
        Sprite cached;
        if (Cached("circle", out cached)) return cached;
        var p = new Pix(128, 128);
        p.Disc(64, 64, 63, C(255, 255, 255, 255));
        return Make("circle", p, new Vector2(0.5f, 0.5f), 100f, true);
    }

    public static Sprite Round()
    {
        Sprite cached;
        if (Cached("round", out cached)) return cached;
        var p = new Pix(48, 48);
        float r = 14;
        for (int y = 0; y < 48; y++)
            for (int x = 0; x < 48; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, 48 - r), cy = Mathf.Clamp(y + 0.5f, r, 48 - r);
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r * r) p.Set(x, y, C(255, 255, 255));
            }
        return Make("round", p, new Vector2(0.5f, 0.5f), 100f, true, new Vector4(16, 16, 16, 16));
    }

    public static Sprite Background(int layer)
    {
        string key = "bg" + layer;
        Sprite cached;
        if (Cached(key, out cached)) return cached;
        const int W = 256, H = 128;
        var p = new Pix(W, H);
        var col = layer == 0 ? C(30, 34, 56) : C(20, 22, 38);
        float tau = Mathf.PI * 2f / W;
        for (int x = 0; x < W; x++)
        {
            float floor, ceil;
            if (layer == 0)
            {
                floor = 34 + 14 * Mathf.Sin(x * tau * 2) + 6 * Mathf.Sin(x * tau * 7 + 1);
                ceil = H - (18 + 10 * Mathf.Sin(x * tau * 3 + 2) + 9 * Mathf.Abs(Mathf.Sin(x * tau * 11)));
            }
            else
            {
                floor = 20 + 10 * Mathf.Sin(x * tau * 3 + 0.5f) + 5 * Mathf.Sin(x * tau * 9);
                ceil = H - (10 + 14 * Mathf.Abs(Mathf.Sin(x * tau * 5 + 1)) + 4 * Mathf.Sin(x * tau * 13));
            }
            for (int y = 0; y < H; y++)
                if (y < floor || y > ceil) p.Set(x, y, col);
        }
        if (layer == 1)
        {
            // ruined pillars
            int[] px = { 40, 150, 215 };
            foreach (int cx in px)
            {
                p.Rect(cx - 5, 0, cx + 5, 90, col);
                p.Rect(cx - 8, 86, cx + 8, 92, col);
            }
        }
        return Make(key, p, new Vector2(0f, 0f), 10f);
    }
}
