using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GardenFight.UI
{
    /// <summary>Palette exacte de la maquette (CSS → Unity).</summary>
    public static class Pal
    {
        public static readonly Color Brown = Hex("#4a3b2a"), Shadow = Hex("#2a1f14"), Cream = Hex("#f5ebcc"), Seed = Hex("#f2cc40"), Sage = Hex("#9db78f"),
            Deep = Hex("#2a4d38"), Terra = Hex("#c2735a"), TextSoft = Hex("#6b5a44"), TextBody = Hex("#5a4a36"), Danger = Hex("#c2573a"), Pale = Hex("#cfe3b8"), Forest = Hex("#17301f");

        /// <summary>Couleur CSS : #rgb, #rgba, #rrggbb, #rrggbbaa.</summary>
        public static Color Hex(string h)
        {
            h = h.TrimStart('#');
            if (h.Length == 3 || h.Length == 4) { var d = ""; foreach (char c in h) d += "" + c + c; h = d; }
            float F(int i) => Convert.ToInt32(h.Substring(i, 2), 16) / 255f;
            return new Color(F(0), F(2), F(4), h.Length >= 8 ? F(6) : 1f);
        }
    }

    public sealed class Stop { public float T; public Color C; public Stop(float t, Color c) { T = t; C = c; } }
    /// <summary>box-shadow extérieur CSS : décalage, flou, étalement.</summary>
    public sealed class Drop { public float Dx, Dy, Blur, Spread; public Color C; public Drop(float dx, float dy, float blur, float spread, Color c) { Dx = dx; Dy = dy; Blur = blur; Spread = spread; C = c; } }
    /// <summary>inset 0 dy 0 couleur (reflet haut) ou anneau intérieur (dy = 0, ring &gt; 0).</summary>
    public sealed class Inset { public float Dy, Ring; public Color C; public Inset(float dy, float ring, Color c) { Dy = dy; Ring = ring; C = c; } }

    /// <summary>Description d'une boîte arrondie CSS : rayon, bordure, dégradé vertical, ombres, reflets.</summary>
    public sealed class BoxLook
    {
        public string Id; public float Radius, Border; public Color BorderColor = Color.clear;
        public Stop[] Fill; public Drop[] Drops = new Drop[0]; public Inset[] Insets = new Inset[0];
        public bool Flat => Fill == null || Fill.Length < 2 || Fill[0].C == Fill[Fill.Length - 1].C && Fill.Length == 2;
    }

    /// <summary>Rendu procédural (pixel par pixel) des boîtes CSS de la maquette. Aucune image n'est nécessaire.</summary>
    public static class UiStyle
    {
        private const int K = 2;            // TECH: pixels de texture par pixel logique (netteté sur écrans denses)
        private const float UiLogicalPpu = 100f;   // TECH: reference pixels per unit du Canvas : 1 pixel logique = 1 unité de Canvas

        public struct BoxSprite { public Sprite Sprite; public float Pad; public bool Sliced; }
        private static readonly Dictionary<string, BoxSprite> Cache = new Dictionary<string, BoxSprite>();

        private static Stop[] G(params Stop[] s) => s;
        private static Stop[] Flat(string c) => G(new Stop(0, Pal.Hex(c)), new Stop(1, Pal.Hex(c)));
        private static Stop[] Grad(string a, string b) => G(new Stop(0, Pal.Hex(a)), new Stop(1, Pal.Hex(b)));
        private static Drop Hard(float dy, string c) => new Drop(0, dy, 0, 0, Pal.Hex(c));

        // --- Styles de la maquette ---
        public static readonly BoxLook Pill = new BoxLook { Id = "pill", Radius = 27, Border = 3, BorderColor = Pal.Brown, Fill = Grad("#fdf6df", "#ecdeb0"), Drops = new[] { Hard(4, "#2a1f14") }, Insets = new[] { new Inset(2, 0, Pal.Hex("#fff9")) } };
        public static readonly BoxLook Round = new BoxLook { Id = "round", Radius = 30, Border = 3, BorderColor = Pal.Brown, Fill = Grad("#fdf6df", "#ecdeb0"), Drops = new[] { Hard(4, "#2a1f14") }, Insets = new[] { new Inset(2, 0, Pal.Hex("#fff9")) } };
        public static readonly BoxLook Panel = new BoxLook { Id = "panel", Radius = 24, Border = 4, BorderColor = Pal.Brown, Fill = Grad("#fbf3da", "#efe2b8"), Drops = new[] { Hard(6, "#2a1f14"), new Drop(0, 16, 28, 0, Pal.Hex("#0007")) }, Insets = new[] { new Inset(0, 3, Pal.Hex("#fffa")) } };
        public static readonly BoxLook Card = new BoxLook { Id = "card", Radius = 18, Border = 4, BorderColor = Pal.Brown, Fill = Grad("#fbf3da", "#e9d9a8"), Drops = new[] { Hard(5, "#2a1f14") }, Insets = new[] { new Inset(0, 2, Pal.Hex("#fff9")) } };
        public static readonly BoxLook CardSel = new BoxLook { Id = "cardsel", Radius = 18, Border = 4, BorderColor = Pal.Seed, Fill = Grad("#fff4bf", "#f7dc78"), Drops = new[] { new Drop(0, 0, 0, 4, Pal.Brown), new Drop(0, 0, 26, 0, Pal.Seed), Hard(5, "#2a1f14") } };
        public static readonly BoxLook Go = new BoxLook { Id = "go", Radius = 26, Border = 4, BorderColor = Pal.Brown, Fill = G(new Stop(0, Pal.Hex("#ffe27a")), new Stop(0.55f, Pal.Hex("#f2cc40")), new Stop(1, Pal.Hex("#dba91d"))), Drops = new[] { Hard(7, "#2a1f14"), new Drop(0, 0, 28, 0, Pal.Hex("#f2cc4066")) }, Insets = new[] { new Inset(3, 0, Pal.Hex("#fff9")) } };
        public static readonly BoxLook GoOff = new BoxLook { Id = "gooff", Radius = 26, Border = 4, BorderColor = Pal.Brown, Fill = Grad("#d8cfae", "#b9ae86"), Drops = new[] { Hard(4, "#2a1f14") }, Insets = new[] { new Inset(3, 0, Pal.Hex("#fff6")) } };
        public static readonly BoxLook Chip = new BoxLook { Id = "chip", Radius = 13, Border = 2, BorderColor = Pal.Brown, Fill = Flat("#9db78f") };
        public static readonly BoxLook ChipGold = new BoxLook { Id = "chipg", Radius = 13, Border = 2, BorderColor = Pal.Brown, Fill = Flat("#f2cc40") };
        public static readonly BoxLook BarTrack = new BoxLook { Id = "bart", Radius = 7, Border = 2, BorderColor = Pal.Brown, Fill = Flat("#d6c58c") };
        public static readonly BoxLook BarFill = new BoxLook { Id = "barf", Radius = 5, Border = 0, Fill = Grad("#c6e37c", "#6fa83c") };
        public static readonly BoxLook Pip = new BoxLook { Id = "pip", Radius = 8, Border = 2, BorderColor = Pal.Brown, Fill = Flat("#17301f") };
        public static readonly BoxLook PipOn = new BoxLook { Id = "pipon", Radius = 8, Border = 2, BorderColor = Pal.Brown, Fill = Grad("#ffe88a", "#f2cc40") };
        public static readonly BoxLook Cost = new BoxLook { Id = "cost", Radius = 17, Border = 3, BorderColor = Pal.Brown, Fill = Flat("#2a4d38") };
        public static readonly BoxLook CostOff = new BoxLook { Id = "costoff", Radius = 17, Border = 3, BorderColor = Pal.Brown, Fill = Flat("#7a4a3e") };
        public static readonly BoxLook Row = new BoxLook { Id = "row", Radius = 14, Border = 0, Fill = Flat("#f5ebcc99") };
        public static readonly BoxLook Hint = new BoxLook { Id = "hint", Radius = 14, Border = 2, BorderColor = Pal.Hex("#4a3b2a66"), Fill = Flat("#2a4d3822") };
        public static readonly BoxLook Medal = new BoxLook { Id = "medal", Radius = 48, Border = 4, BorderColor = Pal.Brown, Fill = Grad("#fff4bf", "#f2cc40"), Insets = new[] { new Inset(-6, 0, Pal.Hex("#0002")) } };
        public static readonly BoxLook Tag = new BoxLook { Id = "tag", Radius = 13, Border = 2, BorderColor = Pal.Brown, Fill = Flat("#2c6b3a") };
        public static readonly BoxLook CellOk = new BoxLook { Id = "cellok", Radius = 10, Border = 3, BorderColor = Pal.Hex("#8de06b"), Fill = Flat("#8de06b44"), Drops = new[] { new Drop(0, 0, 18, 0, Pal.Hex("#8de06b")) } };
        public static readonly BoxLook CellBad = new BoxLook { Id = "cellbad", Radius = 10, Border = 3, BorderColor = Pal.Hex("#ff7a6b"), Fill = Flat("#ff7a6b44"), Drops = new[] { new Drop(0, 0, 18, 0, Pal.Hex("#ff7a6b")) } };
        public static readonly BoxLook BoardFrame = new BoxLook { Id = "frame", Radius = 18, Border = 5, BorderColor = Pal.Brown, Fill = null, Drops = new[] { Hard(8, "#2a1f14"), new Drop(0, 22, 40, 0, Pal.Hex("#000a")) } };

        /// <summary>Sprite d'une boîte : <paramref name="boxW"/> x <paramref name="boxH"/> pixels logiques (boxW <= 0 : largeur extensible).</summary>
        public static BoxSprite Get(BoxLook look, float boxW, float boxH, float logicalPpu = UiLogicalPpu)
        {
            bool flat = look.Fill == null || look.Flat;
            float minW = 2f * look.Radius + 4f;
            bool stretchW = boxW <= 0f || boxW > minW;
            float w = stretchW ? minW : boxW;
            float h = boxH;
            if (flat) { h = Mathf.Min(boxH <= 0f ? minW : boxH, minW); stretchW = true; w = minW; }
            string key = look.Id + "|" + Mathf.RoundToInt(w) + "x" + Mathf.RoundToInt(h) + "|" + flat + "|" + logicalPpu;
            if (Cache.TryGetValue(key, out var cached)) return cached;
            float pad = 0f;
            foreach (var d in look.Drops) pad = Mathf.Max(pad, Mathf.Max(Mathf.Abs(d.Dx), Mathf.Abs(d.Dy)) + d.Blur + d.Spread);
            pad = Mathf.Ceil(pad) + 2f;
            int tw = Mathf.CeilToInt((w + 2f * pad) * K), th = Mathf.CeilToInt((h + 2f * pad) * K);
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(Render(look, tw, th, pad, w, h));
            tex.Apply();
            float sl = (pad + look.Radius) * K;
            var border = new Vector4(stretchW ? sl : 0f, flat ? sl : 0f, stretchW ? sl : 0f, flat ? sl : 0f);
            var sp = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), logicalPpu * K, 0, SpriteMeshType.FullRect, border);
            var res = new BoxSprite { Sprite = sp, Pad = pad, Sliced = border != Vector4.zero };
            Cache[key] = res;
            return res;
        }

        // ---------- Rendu ----------
        private static float Cov(float d) => Mathf.Clamp01(0.5f - d * K);

        private static float Sd(float px, float py, float x0, float y0, float x1, float y1, float r)
        {
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, hx = (x1 - x0) * 0.5f, hy = (y1 - y0) * 0.5f;
            r = Mathf.Clamp(r, 0f, Mathf.Min(hx, hy));
            float qx = Mathf.Abs(px - cx) - hx + r, qy = Mathf.Abs(py - cy) - hy + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static Color32[] Render(BoxLook s, int tw, int th, float pad, float bw, float bh)
        {
            var px = new Color32[tw * th];
            float x0 = pad, y0 = pad, x1 = pad + bw, y1 = pad + bh;
            for (int ty = 0; ty < th; ty++)
                for (int tx = 0; tx < tw; tx++)
                {
                    float X = (tx + 0.5f) / K, Y = (ty + 0.5f) / K;   // y vers le bas
                    float r = 0, g = 0, b = 0, a = 0;                  // alpha pré-multiplié
                    void Over(Color c, float cov) { float sa = c.a * cov; if (sa <= 0f) return; r = c.r * sa + r * (1 - sa); g = c.g * sa + g * (1 - sa); b = c.b * sa + b * (1 - sa); a = sa + a * (1 - sa); }
                    float dBox = Sd(X, Y, x0, y0, x1, y1, s.Radius);
                    float outside = 1f - Cov(dBox);
                    for (int i = s.Drops.Length - 1; i >= 0; i--)
                    {
                        var d = s.Drops[i];
                        float ds = Sd(X - d.Dx, Y - d.Dy, x0 - d.Spread, y0 - d.Spread, x1 + d.Spread, y1 + d.Spread, s.Radius + d.Spread);
                        float cov = d.Blur <= 0f ? Cov(ds) : 1f / (1f + Mathf.Exp(1.702f * ds / (d.Blur * 0.5f)));
                        Over(d.C, cov * outside);
                    }
                    float inner = Sd(X, Y, x0 + s.Border, y0 + s.Border, x1 - s.Border, y1 - s.Border, s.Radius - s.Border);
                    if (s.Fill != null)
                    {
                        float t = Mathf.Clamp01((Y - y0) / Mathf.Max(bh, 1f));
                        Over(Lerp(s.Fill, t), Cov(dBox));
                    }
                    if (s.Border > 0f) Over(s.BorderColor, Cov(dBox) * (1f - Cov(inner)));
                    foreach (var ins in s.Insets)
                    {
                        float c;
                        if (ins.Ring > 0f) c = Cov(inner) * (1f - Cov(inner + ins.Ring));
                        else c = Cov(inner) * (1f - Cov(Sd(X, Y - ins.Dy, x0 + s.Border, y0 + s.Border, x1 - s.Border, y1 - s.Border, s.Radius - s.Border)));
                        Over(ins.C, c);
                    }
                    int idx = (th - 1 - ty) * tw + tx;                 // texture : y vers le haut
                    if (a <= 0f) px[idx] = new Color32(0, 0, 0, 0);
                    else px[idx] = new Color32((byte)Mathf.Clamp(r / a * 255f, 0, 255), (byte)Mathf.Clamp(g / a * 255f, 0, 255), (byte)Mathf.Clamp(b / a * 255f, 0, 255), (byte)Mathf.Clamp(a * 255f, 0, 255));
                }
            return px;
        }

        private static Color Lerp(Stop[] stops, float t)
        {
            if (t <= stops[0].T) return stops[0].C;
            for (int i = 1; i < stops.Length; i++)
                if (t <= stops[i].T) return Color.Lerp(stops[i - 1].C, stops[i].C, (t - stops[i - 1].T) / Mathf.Max(stops[i].T - stops[i - 1].T, 1e-4f));
            return stops[stops.Length - 1].C;
        }

        // ---------- Textures utilitaires ----------
        /// <summary>Dégradé radial plein écran (fond de la maquette) : centre (50 %, 40 %).</summary>
        public static Sprite Backdrop()
        {
            const int W = 256, H = 144; // TECH: résolution du fond (lissé par le filtrage)
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var stops = new[] { new Stop(0f, Pal.Hex("#3b6a4b")), new Stop(0.55f, Pal.Hex("#244a35")), new Stop(1f, Pal.Hex("#14291e")) };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x / (float)(W - 1) - 0.5f) / 0.7071f, dy = ((y / (float)(H - 1)) - 0.6f) / 0.7071f;  // y de la texture vers le haut : centre à 40 % depuis le haut
                    px[y * W + x] = Lerp(stops, Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) * 1.2f));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 1f);
        }

        /// <summary>Anneau pointillé + disque translucide (zone de portée). Teinter via SpriteRenderer.color.</summary>
        public static Sprite RangeRing()
        {
            const int N = 512, Dashes = 36; // TECH
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            float R = N * 0.5f - 2f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - N * 0.5f, dy = y + 0.5f - N * 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float fill = d < R ? Mathf.Lerp(0.2f, 0.07f, Mathf.Clamp01(d / R / 0.7f)) * (d / R > 0.7f ? 1f - (d / R - 0.7f) / 0.3f : 1f) : 0f;
                    float ang = Mathf.Atan2(dy, dx) / (2f * Mathf.PI) * Dashes;
                    bool dash = (ang - Mathf.Floor(ang)) < 0.6f;
                    float ring = dash ? Mathf.Clamp01(1.5f - Mathf.Abs(d - (R - 3f)) / 3f) * 0.9f : 0f;
                    float a = Mathf.Clamp01(ring + fill * (1f - ring));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        }

        public static Sprite VerticalGradient(string top, string bottom)
        {
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++) tex.SetPixel(0, y, Color.Lerp(Pal.Hex(bottom), Pal.Hex(top), y / 63f));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite Tracer()
        {
            var tex = new Texture2D(64, 8, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < 64; x++) for (int y = 0; y < 8; y++)
                {
                    float v = 1f - Mathf.Abs((y + 0.5f) / 8f - 0.5f) * 2f;
                    tex.SetPixel(x, y, Color.Lerp(Pal.Hex("#fff6b0"), Pal.Seed, x / 63f) * new Color(1, 1, 1, Mathf.Clamp01(v * 1.4f)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 64, 8), new Vector2(0f, 0.5f), 64f);
        }
    }

    /// <summary>Police Fredoka (OFL) : polices statiques générées depuis la version variable, converties en assets TextMeshPro dynamiques.</summary>
    public static class UiFont
    {
        private static readonly Dictionary<int, TMP_FontAsset> Cache = new Dictionary<int, TMP_FontAsset>();

        /// <summary>Graisse CSS : 400, 500, 600, 700.</summary>
        public static TMP_FontAsset Get(int weight)
        {
            string name = weight >= 700 ? "Bold" : weight >= 600 ? "SemiBold" : weight >= 500 ? "Medium" : "Regular";
            int key = name.GetHashCode();
            if (Cache.TryGetValue(key, out var f)) return f;
            var font = Resources.Load<Font>("Fonts/Fredoka-" + name);
            f = font != null ? TMP_FontAsset.CreateFontAsset(font) : null;
            Cache[key] = f;
            return f;
        }
    }
}
