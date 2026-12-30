using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Gameplay;
using GardenFight.Gameplay.Defenses;
using GardenFight.Gameplay.Pathfinding;

namespace GardenFight.Simulation
{
    /// <summary>
    /// Joueur automatique SIMPLE et déterministe : dès qu'il a assez de graines, il achète les protections à tour de rôle (dans l'ordre donné)
    /// et pose chacune sur la case qui couvre le plus de chemin PAS ENCORE couvert (il répartit ses protections au lieu de les empiler).
    /// Il joue avec les règles du vrai jeu (même BattleWorld). Ce n'est pas un bon joueur : il sert de mesure repère pour comparer deux configurations.
    /// </summary>
    public sealed class BotPlayer
    {
        private const int MaxBuysPerCall = 64;       // TECH: garde-fou
        private const float SampleSpacing = 0.25f;   // TECH: pas d'échantillonnage du chemin
        private readonly GameData _data;
        private readonly List<int> _order = new List<int>();                       // protections achetées, dans cet ordre de rotation
        private readonly int[] _cover;                                             // combien de protections couvrent chaque point du chemin
        private readonly List<List<KeyValuePair<Cell, int[]>>> _candidates = new List<List<KeyValuePair<Cell, int[]>>>();
        private readonly HashSet<Cell> _used = new HashSet<Cell>();
        private int _next;

        public BotPlayer(GameData data) : this(data, null) { }

        /// <summary>order = indices dans data.Defenses (null : toutes, dans l'ordre du tableau).</summary>
        public BotPlayer(GameData data, IList<int> order)
        {
            _data = data;
            var path = new PathTrack(data.Terrain); var grid = new PlacementGrid(data.Terrain, path);
            var samples = new List<Vec2>();
            for (float d = 0; d <= path.Length; d += SampleSpacing) samples.Add(path.PositionAt(d));
            _cover = new int[samples.Count];
            foreach (var def in data.Defenses)
            {
                var list = new List<KeyValuePair<Cell, int[]>>(); float r2 = def.Range * def.Range;
                for (int y = 0; y < data.Terrain.Height; y++)
                    for (int x = 0; x < data.Terrain.Width; x++)
                    {
                        var c = new Cell(x, y); if (!grid.IsBuildable(c)) continue;
                        var center = PathTrack.Center(c); var idx = new List<int>();
                        for (int j = 0; j < samples.Count; j++) if (Vec2.SqrDistance(center, samples[j]) <= r2) idx.Add(j);
                        if (idx.Count > 0) list.Add(new KeyValuePair<Cell, int[]>(c, idx.ToArray()));
                    }
                _candidates.Add(list);
            }
            if (order == null) for (int i = 0; i < data.Defenses.Count; i++) _order.Add(i); else _order.AddRange(order);
        }

        public void Attach(BattleWorld w)
        {
            w.Events.Subscribe<WaveStarted>(e => Spend(w));
            w.Events.Subscribe<WaveCleared>(e => Spend(w));
            Spend(w);
        }

        public void Spend(BattleWorld w)
        {
            for (int guard = 0; guard < MaxBuysPerCall; guard++)
            {
                bool bought = false;
                for (int tried = 0; tried < _order.Count && !bought; tried++)
                {
                    int i = _order[_next % _order.Count]; _next++;
                    var def = _data.Defenses[i];
                    if (!w.Wallet.CanAfford(def.Cost)) continue;
                    int[] best = null; Cell bestCell = default; float bestScore = -1f;
                    foreach (var cand in _candidates[i])
                    {
                        if (_used.Contains(cand.Key)) continue;
                        float score = 0f; foreach (int j in cand.Value) score += 1f / (1f + _cover[j]);
                        if (score > bestScore) { bestScore = score; best = cand.Value; bestCell = cand.Key; }
                    }
                    if (best == null) continue;
                    if (w.TryPlaceDefense(def.Id, bestCell) != PlacementResult.Ok) continue;
                    _used.Add(bestCell); foreach (int j in best) _cover[j]++;
                    bought = true;
                }
                if (!bought) return;
            }
        }
    }

    public sealed class PlaytestGame { public int Seed; public GameResult Result; public int Lives, WavesCleared, Killed, Leaked, DefensesBuilt; public double Seconds; public ulong Hash; }

    public sealed class PlaytestSummary
    {
        public string Label = "", Stamp = "", DataHash = "";
        public int Games, Victories; public float AvgLives, AvgSeconds, AvgWavesCleared, AvgDefenses; public double WallMs;
        public string ToJson() => MiniJson.Serialize(new Dictionary<string, object> { { "label", Label }, { "stamp", Stamp }, { "hash", DataHash }, { "games", Games }, { "victories", Victories }, { "lives", AvgLives }, { "seconds", AvgSeconds }, { "waves", AvgWavesCleared }, { "defenses", AvgDefenses }, { "wall_ms", WallMs } });
        public static PlaytestSummary FromJson(string j)
        {
            var d = (Dictionary<string, object>)MiniJson.Parse(j);
            return new PlaytestSummary { Label = (string)d["label"], Stamp = (string)d["stamp"], DataHash = (string)d["hash"], Games = (int)(double)d["games"], Victories = (int)(double)d["victories"], AvgLives = (float)(double)d["lives"], AvgSeconds = (float)(double)d["seconds"], AvgWavesCleared = (float)(double)d["waves"], AvgDefenses = (float)(double)d["defenses"], WallMs = (double)d["wall_ms"] };
        }
    }

    public sealed class AccelerationRow { public string Label; public double FrameDelta; public long Steps; public GameResult Result; public ulong Hash; public double WallMs; public bool SameAsReference; }

    public static class Playtest
    {
        private const int HashShown = 12;               // TECH: longueur de l'empreinte affichée
        private const double MaxGameSeconds = 3600.0;   // TECH: une partie ne dure jamais plus d'une heure de jeu simulée

        public static PlaytestGame RunOne(GameData d, int seed, double frameDelta = 0)
        {
            var r = BattleSimulator.Run(d, new SimulationRequest { Seed = seed, MaxSeconds = MaxGameSeconds, FrameDelta = frameDelta, UseBot = true });
            return new PlaytestGame { Seed = seed, Result = r.Result, Lives = r.Lives, WavesCleared = r.WavesCleared, Killed = r.Killed, Leaked = r.Leaked, DefensesBuilt = r.DefensesBuilt, Seconds = r.SimulatedSeconds, Hash = r.StateHash };
        }

        public static PlaytestSummary RunBatch(GameData d, int games, int firstSeed, string label, string stamp, Action<int, int> progress = null)
        {
            var sw = Stopwatch.StartNew();
            var s = new PlaytestSummary { Label = label, Stamp = stamp, DataHash = d.ContentHash ?? "", Games = games };
            double lives = 0, secs = 0, waves = 0, defs = 0;
            for (int i = 0; i < games; i++)
            {
                var g = RunOne(d, firstSeed + i);
                if (g.Result == GameResult.Victory) s.Victories++;
                lives += g.Lives; secs += g.Seconds; waves += g.WavesCleared; defs += g.DefensesBuilt;
                progress?.Invoke(i + 1, games);
            }
            s.AvgLives = (float)(lives / games); s.AvgSeconds = (float)(secs / games); s.AvgWavesCleared = (float)(waves / games); s.AvgDefenses = (float)(defs / games);
            s.WallMs = sw.Elapsed.TotalMilliseconds;
            return s;
        }

        /// <summary>Même partie, même graine, mais le temps est découpé autrement : un pas par image, 8 pas par image, etc. Le résultat doit être identique.</summary>
        public static List<AccelerationRow> CheckAcceleration(GameData d, int seed)
        {
            float step = d.Settings.FixedStepSeconds;
            var plan = new[] { Tuple.Create("1 pas par image (vitesse normale)", 0.0), Tuple.Create("8 pas par image (accélérée ×8)", 8.0 * step), Tuple.Create("découpage arbitraire (0,05 s)", 0.05), Tuple.Create("très accélérée (30 pas par image)", 30.0 * step) };   // TECH: découpages du temps utilisés pour le contrôle
            var rows = new List<AccelerationRow>();
            foreach (var p in plan)
            {
                var sw = Stopwatch.StartNew();
                var r = BattleSimulator.Run(d, new SimulationRequest { Seed = seed, MaxSeconds = MaxGameSeconds, FrameDelta = p.Item2, UseBot = true });
                rows.Add(new AccelerationRow { Label = p.Item1, FrameDelta = p.Item2, Steps = r.Steps, Result = r.Result, Hash = r.StateHash, WallMs = sw.Elapsed.TotalMilliseconds });
            }
            foreach (var r in rows) r.SameAsReference = r.Hash == rows[0].Hash && r.Steps == rows[0].Steps;
            return rows;
        }

        private static string P(float v) => v.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');
        private static string Pct(PlaytestSummary s) => s.Victories + " / " + s.Games + " (" + (100 * s.Victories / Math.Max(1, s.Games)) + " %)";   // TECH: pourcentage affiché

        public static string ToMarkdown(PlaytestSummary now, PlaytestSummary previous, List<AccelerationRow> accel)
        {
            var sb = new StringBuilder();
            sb.AppendLine("## Observation — simulation complète — " + now.Stamp);
            sb.AppendLine();
            sb.AppendLine("- **Mesure faite le** : " + now.Stamp + " (heure de l'ordinateur). **Données** : empreinte `" + (now.DataHash.Length >= HashShown ? now.DataHash.Substring(0, HashShown) : now.DataHash) + "`.");
            sb.AppendLine("- **Méthode** : " + now.Games + " parties complètes (toutes les vagues), sans joueur, avec le vrai moteur du jeu. Un joueur automatique simple achète les protections à tour de rôle dès qu'il a les graines. Graines aléatoires 1 à " + now.Games + ".");
            sb.AppendLine();
            sb.AppendLine("### Résultat" + (previous != null ? " (comparé à la mesure du " + previous.Stamp + ")" : ""));
            sb.AppendLine();
            sb.AppendLine(previous != null ? "| Mesure | Maintenant | Précédente |" : "| Mesure | Valeur |");
            sb.AppendLine(previous != null ? "|---|---|---|" : "|---|---|");
            void Row(string n, string a, string b) => sb.AppendLine("| " + n + " | " + a + (previous != null ? " | " + b : "") + " |");
            Row("Victoires", Pct(now), previous == null ? "" : Pct(previous));
            Row("Vies restantes (moyenne)", P(now.AvgLives), previous == null ? "" : P(previous.AvgLives));
            Row("Vagues vaincues (moyenne)", P(now.AvgWavesCleared), previous == null ? "" : P(previous.AvgWavesCleared));
            Row("Protections posées (moyenne)", P(now.AvgDefenses), previous == null ? "" : P(previous.AvgDefenses));
            Row("Durée de jeu simulée (moyenne, s)", P(now.AvgSeconds), previous == null ? "" : P(previous.AvgSeconds));
            Row("Temps de calcul total (ms)", P((float)now.WallMs), previous == null ? "" : P((float)previous.WallMs));
            sb.AppendLine();
            sb.AppendLine("### Accélération : le résultat change-t-il ? (graine 1, même partie découpée différemment)");
            sb.AppendLine();
            sb.AppendLine("| Découpage du temps | Pas exécutés | Issue | Empreinte de l'état final | Identique à la référence | Calcul (ms) |");
            sb.AppendLine("|---|---|---|---|---|---|");
            bool all = true;
            foreach (var r in accel) { all &= r.SameAsReference; sb.AppendLine("| " + r.Label + " | " + r.Steps + " | " + (r.Result == GameResult.Victory ? "Victoire" : "Défaite") + " | `" + r.Hash.ToString("x16") + "` | " + (r.SameAsReference ? "oui" : "**NON**") + " | " + P((float)r.WallMs) + " |"); }
            sb.AppendLine();
            sb.AppendLine("### Lecture");
            sb.AppendLine();
            sb.AppendLine("- Accélérer le temps " + (all ? "ne change ni l'issue ni l'état final (empreintes identiques)." : "**a changé le résultat : anomalie à analyser.**"));
            sb.AppendLine("- Limites : le joueur automatique n'est pas un humain ; les nombres décimaux (`float`) peuvent différer d'une plateforme à l'autre (voir `docs/ARCHITECTURE.md`).");
            return sb.ToString();
        }
    }
}
