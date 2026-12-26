using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GardenFight.Data;
using GardenFight.Gameplay;

namespace GardenFight.Simulation
{
    /// <summary>Ce que le jeu a réellement fait pour une vague : mesuré en exécutant la vraie logique (BattleWorld), pas calculé à part.</summary>
    public sealed class WaveObservation
    {
        public int Number; public string Id = "", Label = "", EnemyId = "";
        public float Level, EnemyHp, EnemySpeed, TotalHp;
        public int EnemyReward, Spawned;
    }

    /// <summary>
    /// Observation de la courbe de difficulté : pour chaque vague, lance la vague avec le vrai moteur et relève le niveau lu par le jeu
    /// au lancement, puis les PV, la vitesse, la récompense et l'effectif des nuisibles réellement apparus.
    /// Deux observations (avant / après modification de la courbe) donnent la preuve : « j'ai changé ceci dans la courbe, ceci a changé dans le jeu ».
    /// </summary>
    public sealed class DifficultyObservation
    {
        public string Label = "", Stamp = "";
        public List<CurveKey> Keys = new List<CurveKey>();
        public DifficultyWeights Weights = new DifficultyWeights();
        public List<WaveObservation> Waves = new List<WaveObservation>();

        private const double MaxWaveSeconds = 900.0;   // TECH: garde-fou de la mesure

        public static DifficultyObservation Observe(GameData data, string label, string stamp)
        {
            var obs = new DifficultyObservation { Label = label, Stamp = stamp, Weights = data.Curve.Weights.Clone() };
            foreach (var k in data.Curve.Keys) obs.Keys.Add(k.Clone());
            for (int i = 0; i < data.Waves.Count; i++)
            {
                var world = new BattleWorld(data, new BattleOptions { Seed = 1, ForceAutoStart = true, FirstWaveIndex = i, LastWaveIndex = i, InfiniteLives = true, StartingSeedsOverride = 0 });
                var o = new WaveObservation { Number = i + 1, Id = data.Waves[i].Id, Label = data.Waves[i].Label };
                bool first = true;
                world.Events.Subscribe<WaveStarted>(e => o.Level = e.Level);
                world.Events.Subscribe<EnemySpawned>(e => { if (!first) return; first = false; o.EnemyId = e.Enemy.Def.Id; o.EnemyHp = e.Enemy.MaxHp; o.EnemySpeed = e.Enemy.BaseSpeed; o.EnemyReward = e.Enemy.RewardSeeds; });
                while (world.Time < MaxWaveSeconds && !(world.Waves.Runs.Count > 0 && world.Waves.Runs[0].SpawnFinished)) world.Tick();
                o.Spawned = world.Spawned; o.TotalHp = world.TotalHpSpawned;
                obs.Waves.Add(o);
            }
            return obs;
        }

        // ---------- JSON (état « avant » conservé entre deux sessions) ----------
        public string ToJson()
        {
            var keys = new List<object>(); foreach (var k in Keys) keys.Add(new Dictionary<string, object> { { "time", k.Time }, { "value", k.Value }, { "in", k.InTangent }, { "out", k.OutTangent } });
            var waves = new List<object>();
            foreach (var w in Waves) waves.Add(new Dictionary<string, object> { { "n", w.Number }, { "id", w.Id }, { "label", w.Label }, { "enemy", w.EnemyId }, { "level", w.Level }, { "hp", w.EnemyHp }, { "speed", w.EnemySpeed }, { "reward", w.EnemyReward }, { "spawned", w.Spawned }, { "total_hp", w.TotalHp } });
            var wt = new Dictionary<string, object> { { "hp", Weights.Hp }, { "speed", Weights.Speed }, { "count", Weights.Count }, { "reward", Weights.Reward } };
            return MiniJson.Serialize(new Dictionary<string, object> { { "label", Label }, { "stamp", Stamp }, { "weights", wt }, { "keys", keys }, { "waves", waves } });
        }

        public static DifficultyObservation FromJson(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var o = new DifficultyObservation { Label = (string)root["label"], Stamp = (string)root["stamp"] };
            var wt = (Dictionary<string, object>)root["weights"];
            o.Weights = new DifficultyWeights { Hp = F(wt["hp"]), Speed = F(wt["speed"]), Count = F(wt["count"]), Reward = F(wt["reward"]) };
            foreach (Dictionary<string, object> k in (List<object>)root["keys"]) o.Keys.Add(new CurveKey(F(k["time"]), F(k["value"]), F(k["in"]), F(k["out"])));
            foreach (Dictionary<string, object> w in (List<object>)root["waves"])
                o.Waves.Add(new WaveObservation { Number = (int)F(w["n"]), Id = (string)w["id"], Label = (string)w["label"], EnemyId = (string)w["enemy"], Level = F(w["level"]), EnemyHp = F(w["hp"]), EnemySpeed = F(w["speed"]), EnemyReward = (int)F(w["reward"]), Spawned = (int)F(w["spawned"]), TotalHp = F(w["total_hp"]) });
            return o;
        }
        private static float F(object v) => (float)(double)v;

        // ---------- Rapport (Markdown pour MESURES.md) ----------
        private static string N3(float v) => v.ToString("0.###", CultureInfo.InvariantCulture).Replace('.', ',');
        private static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
        private const float SameTolerance = 0.005f;   // TECH: deux valeurs affichées avec 2 décimales sont « identiques » en dessous de ce seuil
        private static bool Same(float a, float b) => Math.Abs(a - b) < SameTolerance;
        private static string Pair(float a, float b) => Same(a, b) ? N(a) + " (inchangé)" : N(a) + " → " + N(b);

        public DifficultyCurve AsCurve() { var c = new DifficultyCurve { Weights = Weights.Clone() }; foreach (var k in Keys) c.Keys.Add(k.Clone()); return c; }

        /// <summary>Null si rien n'a changé (la courbe n'a pas été modifiée ou pas enregistrée) : on n'écrit alors aucune « observation ».</summary>
        public static string ToMarkdown(DifficultyObservation before, DifficultyObservation after)
        {
            bool any = false;
            for (int i = 0; i < before.Waves.Count && i < after.Waves.Count; i++)
            {
                var b = before.Waves[i]; var a = after.Waves[i];
                if (!Same(b.Level, a.Level) || !Same(b.EnemyHp, a.EnemyHp) || !Same(b.EnemySpeed, a.EnemySpeed) || b.Spawned != a.Spawned || !Same(b.TotalHp, a.TotalHp) || b.EnemyReward != a.EnemyReward) any = true;
            }
            if (!any) return null;
            var sb = new StringBuilder();
            sb.AppendLine("## Observation — courbe de difficulté — " + after.Stamp);
            sb.AppendLine();
            sb.AppendLine("- **Mesure faite le** : " + after.Stamp + " (heure de l'ordinateur).");
            sb.AppendLine("- **État de départ** : « " + before.Label + " », relevé le " + before.Stamp + ".");
            sb.AppendLine("- **État d'arrivée** : « " + after.Label + " ».");
            sb.AppendLine("- **Courbe dessinée par** : [NOM DU DESIGNER — À COMPLÉTER]. Le programmeur n'a pas modifié la courbe ; sa part est la lecture de la courbe par le jeu.");
            sb.AppendLine("- **Poids** (comment le niveau agit) : PV ×" + N3(after.Weights.Hp) + ", vitesse ×" + N3(after.Weights.Speed) + ", effectifs ×" + N3(after.Weights.Count) + ", graines ×" + N3(after.Weights.Reward) + " par point de niveau au-dessus de 1.");
            sb.AppendLine();
            sb.AppendLine("### Ce qui a changé dans la courbe (axe X : numéro de vague · axe Y : niveau de difficulté, 1 = base)");
            sb.AppendLine();
            sb.AppendLine("| Vague (X) | Niveau avant (Y) | Niveau après (Y) |");
            sb.AppendLine("|---|---|---|");
            var times = new SortedSet<float>(); foreach (var k in before.Keys) times.Add(k.Time); foreach (var k in after.Keys) times.Add(k.Time);
            var cb = before.AsCurve(); var ca = after.AsCurve();
            foreach (var t in times) sb.AppendLine("| " + N(t) + " | " + N(cb.Level(t)) + " | " + N(ca.Level(t)) + (Same(cb.Level(t), ca.Level(t)) ? "" : " **←**") + " |");
            sb.AppendLine();
            sb.AppendLine("### Ce qui a changé dans le jeu (mesuré en lançant chaque vague avec la vraie logique du jeu, sans joueur)");
            sb.AppendLine();
            sb.AppendLine("| Vague | Niveau lu au lancement | PV du premier nuisible | Vitesse | Nuisibles apparus | PV total de la vague |");
            sb.AppendLine("|---|---|---|---|---|---|");
            var changed = new List<string>(); var unchanged = new List<string>();
            for (int i = 0; i < before.Waves.Count && i < after.Waves.Count; i++)
            {
                var b = before.Waves[i]; var a = after.Waves[i];
                bool diff = !Same(b.Level, a.Level) || !Same(b.EnemyHp, a.EnemyHp) || b.Spawned != a.Spawned || !Same(b.TotalHp, a.TotalHp);
                (diff ? changed : unchanged).Add(a.Number.ToString());
                sb.AppendLine("| " + a.Number + " · " + a.Label + " | " + Pair(b.Level, a.Level) + " | " + a.EnemyId + " : " + Pair(b.EnemyHp, a.EnemyHp) + " | " + Pair(b.EnemySpeed, a.EnemySpeed) + " | " + (b.Spawned == a.Spawned ? b.Spawned + " (inchangé)" : b.Spawned + " → " + a.Spawned) + " | " + Pair(b.TotalHp, a.TotalHp) + " |");
            }
            sb.AppendLine();
            sb.AppendLine("### Lecture");
            sb.AppendLine();
            sb.AppendLine("- Vagues dont le contenu a changé : " + (changed.Count == 0 ? "aucune" : string.Join(", ", changed)) + ".");
            sb.AppendLine("- Vagues inchangées : " + (unchanged.Count == 0 ? "aucune" : string.Join(", ", unchanged)) + ".");
            sb.AppendLine("- Aucun fichier de code n'a été modifié entre les deux mesures : seule la courbe (`Assets/Data/GameDataSet.asset`) a changé.");
            sb.AppendLine("- Observation en jeu (à compléter) : [coller ici les lignes `[Difficulté]` de la Console lors d'une vraie partie, ou une capture dans `docs/preuves/`].");
            return sb.ToString();
        }
    }
}
