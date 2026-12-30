using System;
using System.Collections.Generic;
using System.Globalization;
using GardenFight.Core;

namespace GardenFight.Data
{
    public enum ConfigStatus { BakedOnly, ExternalApplied, ExternalRejected }

    public sealed class ConfigLoadOutcome
    {
        public GameData Data;                                   // données à utiliser (toujours valides)
        public ConfigStatus Status;
        public ValidationReport Report = new();
        public List<string> Changes = new();       // différences réellement appliquées par le fichier externe
        public string Message = "";
    }

    /// <summary>
    /// Applique (ou refuse) le fichier de configuration placé à côté du build sur les données figées dans le build.
    /// Règle : un fichier externe absent, illisible, interdit ou incohérent n'empêche jamais de jouer ; on garde les données d'origine
    /// (au démarrage) ou les valeurs précédentes (au rechargement), et on le dit.
    /// </summary>
    public static class ConfigLoader
    {
        public static ConfigLoadOutcome Load(GameData baked, string externalJson)
        {
            var o = new ConfigLoadOutcome { Data = baked, Status = ConfigStatus.BakedOnly, Message = "Aucun fichier de configuration externe : valeurs du build." };
            if (externalJson == null) return o;
            var merged = ExternalConfig.Apply(baked, externalJson, o.Report);
            if (merged == null)
            {
                o.Status = ConfigStatus.ExternalRejected;
                o.Message = "Fichier de configuration externe REFUSÉ : " + FirstError(o.Report);
                return o;
            }
            o.Data = merged; o.Status = ConfigStatus.ExternalApplied;
            o.Changes = GameDataDiff.Diff(baked, merged);
            o.Message = o.Changes.Count == 0 ? "Fichier de configuration externe lu : aucune valeur ne diffère du build." : "Fichier de configuration externe appliqué : " + o.Changes.Count + " changement(s).";
            return o;
        }

        public static string FirstError(ValidationReport r)
        {
            foreach (var i in r.Issues) if (i.Severity == Severity.Error) return i.ToString();
            return "erreur inconnue";
        }
    }

    /// <summary>Liste lisible des valeurs d'équilibrage qui diffèrent entre deux jeux de données (preuve de ce qu'un rechargement a changé).</summary>
    public static class GameDataDiff
    {
        private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        private const float Eps = 1e-5f; // TECH
        private static void Cmp(List<string> o, string path, float a, float b) { if (Math.Abs(a - b) > Eps) o.Add(path + " : " + F(a) + " → " + F(b)); }
        private static void Cmp(List<string> o, string path, bool a, bool b) { if (a != b) o.Add(path + " : " + (a ? "true" : "false") + " → " + (b ? "true" : "false")); }

        public static List<string> Diff(GameData a, GameData b)
        {
            var o = new List<string>();
            var s = a.Settings; var t = b.Settings;
            Cmp(o, "settings.starting_seeds", s.StartingSeeds, t.StartingSeeds); Cmp(o, "settings.starting_lives", s.StartingLives, t.StartingLives);
            Cmp(o, "settings.max_lives", s.MaxLives, t.MaxLives); Cmp(o, "settings.lives_regen_per_second", s.LivesRegenPerSecond, t.LivesRegenPerSecond);
            Cmp(o, "settings.lives_on_wave_clear", s.LivesOnWaveClear, t.LivesOnWaveClear); Cmp(o, "settings.auto_start_waves", s.AutoStartWaves, t.AutoStartWaves);
            Cmp(o, "settings.spawn_jitter", s.SpawnJitter, t.SpawnJitter); Cmp(o, "settings.max_game_speed", s.MaxGameSpeed, t.MaxGameSpeed);
            Cmp(o, "settings.max_enemies_per_wave", s.MaxEnemiesPerWave, t.MaxEnemiesPerWave); Cmp(o, "settings.dominance_ratio_threshold", s.DominanceRatioThreshold, t.DominanceRatioThreshold);
            Cmp(o, "settings.balance_test_budget", s.BalanceTestBudget, t.BalanceTestBudget); Cmp(o, "settings.telemetry_enabled", s.TelemetryEnabled, t.TelemetryEnabled);
            foreach (var e in a.Enemies)
            {
                var n = b.GetEnemy(e.Id); if (n == null) continue; string p = "enemies." + e.Id + ".";
                Cmp(o, p + "max_hp", e.MaxHp, n.MaxHp); Cmp(o, p + "speed", e.Speed, n.Speed); Cmp(o, p + "reward_seeds", e.RewardSeeds, n.RewardSeeds); Cmp(o, p + "damage_to_goal", e.DamageToGoal, n.DamageToGoal);
                Cmp(o, p + "armor", e.Armor, n.Armor); Cmp(o, p + "slow_resistance", e.SlowResistance, n.SlowResistance); Cmp(o, p + "regen_per_second", e.RegenPerSecond, n.RegenPerSecond); Cmp(o, p + "size", e.Size, n.Size);
            }
            foreach (var d in a.Defenses)
            {
                var n = b.GetDefense(d.Id); if (n == null) continue; string p = "defenses." + d.Id + ".";
                Cmp(o, p + "cost", d.Cost, n.Cost); Cmp(o, p + "damage", d.Damage, n.Damage); Cmp(o, p + "range", d.Range, n.Range); Cmp(o, p + "fire_rate", d.FireRate, n.FireRate);
                Cmp(o, p + "splash_radius", d.SplashRadius, n.SplashRadius); Cmp(o, p + "max_targets", d.MaxTargets, n.MaxTargets); Cmp(o, p + "slow_factor", d.SlowFactor, n.SlowFactor);
                Cmp(o, p + "slow_duration", d.SlowDuration, n.SlowDuration); Cmp(o, p + "armor_pierce", d.ArmorPierce, n.ArmorPierce); Cmp(o, p + "projectile_speed", d.ProjectileSpeed, n.ProjectileSpeed);
            }
            var w = a.Curve.Weights; var v = b.Curve.Weights;
            Cmp(o, "difficulty.weights.hp", w.Hp, v.Hp); Cmp(o, "difficulty.weights.speed", w.Speed, v.Speed); Cmp(o, "difficulty.weights.count", w.Count, v.Count); Cmp(o, "difficulty.weights.reward", w.Reward, v.Reward);
            for (int n = 1; n <= Math.Min(a.Waves.Count, b.Waves.Count); n++) Cmp(o, "difficulty.level.wave" + n, a.Curve.Level(n), b.Curve.Level(n));
            return o;
        }
    }
}
