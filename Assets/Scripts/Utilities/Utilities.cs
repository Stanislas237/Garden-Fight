using System.IO;
using UnityEngine;

namespace GardenFight.Utilities
{
    /// <summary>Sprites provisoires générés par code (carrés, disques, anneaux) : le jeu reste jouable sans aucun asset final.</summary>
    public static class SpriteFactory
    {
        private static Sprite _square, _circle, _ring;

        public static Sprite Square => _square != null ? _square : (_square = Make(4, (x, y, n) => true, 4));
        public static Sprite Circle => _circle != null ? _circle : (_circle = Make(64, (x, y, n) => Dist(x, y, n) <= 1f, 64));
        public static Sprite Ring => _ring != null ? _ring : (_ring = Make(128, (x, y, n) => { float d = Dist(x, y, n); return d <= 1f && d >= 0.94f; }, 128));

        private static float Dist(int x, int y, int n) { float c = (n - 1) * 0.5f; float dx = (x - c) / c, dy = (y - c) / c; return Mathf.Sqrt(dx * dx + dy * dy); }

        private static Sprite Make(int n, System.Func<int, int, int, bool> inside, float ppu)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = n <= 4 ? FilterMode.Point : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = inside(x, y, n) ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), ppu);
        }

        /// <summary>Sprite final s'il existe dans Resources/Sprites/{category}/{id}, sinon null (le provisoire sera utilisé).</summary>
        public static Sprite Final(string category, string id) => Resources.Load<Sprite>("Sprites/" + category + "/" + id);

        private const int MaxFrames = 16; // TECH: garde-fou de lecture
        private static readonly System.Collections.Generic.Dictionary<string, Sprite[]> FrameCache = new System.Collections.Generic.Dictionary<string, Sprite[]>();

        /// <summary>Cadres d'une animation : Resources/Sprites/Anim/{category}/{clip}_0, _1, _2… (tableau vide si absents). Casse des dossiers = casse du dépôt (Android est sensible à la casse).</summary>
        public static Sprite[] Frames(string category, string clip)
        {
            string key = category + "/" + clip;
            if (FrameCache.TryGetValue(key, out var cached)) return cached;
            var list = new System.Collections.Generic.List<Sprite>();
            for (int i = 0; i < MaxFrames; i++)
            {
                var s = Resources.Load<Sprite>("Sprites/Anim/" + category + "/" + clip + "_" + i);
                if (s == null) break;
                list.Add(s);
            }
            var arr = list.ToArray();
            FrameCache[key] = arr;
            return arr;
        }
    }

    public static class ColorUtil
    {
        public static Color Parse(string hex, Color fallback) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
    }

    public static class ExternalPaths
    {
        /// <summary>Dossier "à côté de l'exécutable" (build) ou racine du projet (éditeur).</summary>
        public static string BaseDir => Directory.GetParent(Application.dataPath).FullName;
        public static string ExternalConfig => Application.isEditor ? Path.Combine(BaseDir, "configuration_externe.json") : Path.Combine(BaseDir, "configuration.json");
        public static string TelemetryDir => Path.Combine(BaseDir, "telemetrie");
    }
}
