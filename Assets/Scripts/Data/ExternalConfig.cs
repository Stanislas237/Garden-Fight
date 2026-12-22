using System;
using System.Collections.Generic;
using System.Globalization;
using GardenFight.Core;

namespace GardenFight.Data
{
    /// <summary>
    /// Applique le fichier de configuration placé à côté du build (sections "settings" et "overrides") sur les données
    /// figées dans le build. Garde-fous : liste blanche issue des données du build (pas du fichier), champs
    /// structurels jamais modifiables, et revalidation complète par <see cref="DataValidator"/>.
    /// En cas d'erreur, renvoie null : l'appelant conserve ses valeurs précédentes.
    /// </summary>
    public static class ExternalConfig
    {
        public const string SourceName = "configuration.json (externe)";

        // TECH : ces paramètres ne peuvent jamais être surchargés, même s'ils figurent dans la liste blanche.
        private static readonly HashSet<string> NeverOverridable = new HashSet<string> { "fixed_step_seconds", "max_steps_per_frame", "telemetry_decimal_separator" };

        public static GameData Apply(GameData baked, string json, ValidationReport report)
        {
            Dictionary<string, object> root;
            try
            {
                root = MiniJson.Parse(json) as Dictionary<string, object>;
                if (root == null) { report.Error("EXT_JSON_ROOT", SourceName, 0, "Le fichier doit contenir un objet JSON { ... }."); return null; }
            }
            catch (JsonParseException e)
            {
                report.Error("EXT_JSON_INVALID", SourceName, e.Line, "JSON invalide : " + e.Message);
                return null;
            }

            int errorsBefore = report.ErrorCount;
            var data = baked.Clone();

            if (root.TryGetValue("settings", out var sObj) && sObj is Dictionary<string, object> settings)
                foreach (var kv in settings) ApplySetting(baked, data, kv.Key, kv.Value, report);

            if (root.TryGetValue("overrides", out var oObj) && oObj is Dictionary<string, object> overrides)
            {
                if (overrides.TryGetValue("enemies", out var eObj) && eObj is Dictionary<string, object> enemies)
                    foreach (var kv in enemies) ApplyEntity(baked, data.GetEnemy(kv.Key), kv.Key, kv.Value, baked.External.AllowedEnemyFields, EnemyField, "nuisible", report);
                if (overrides.TryGetValue("defenses", out var dObj) && dObj is Dictionary<string, object> defenses)
                    foreach (var kv in defenses) ApplyEntity(baked, data.GetDefense(kv.Key), kv.Key, kv.Value, baked.External.AllowedDefenseFields, DefenseField, "protection", report);
            }

            if (report.ErrorCount > errorsBefore) return null;
            int before = report.ErrorCount;
            DataValidator.Validate(data, report);
            if (report.ErrorCount > before)
            {
                report.Error("EXT_REVALIDATION", SourceName, 0, "Les valeurs externes rendent les données incohérentes : rechargement refusé.", "Corrigez les erreurs ci-dessus.");
                return null;
            }
            return data;
        }

        private static void ApplySetting(GameData baked, GameData target, string key, object value, ValidationReport r)
        {
            if (!SettingKeys.Contains(key)) { r.Error("EXT_UNKNOWN_KEY", SourceName, 0, "Paramètre inconnu : '" + key + "'."); return; }
            bool same = SettingEquals(baked.Settings, key, value);
            if (same) return;
            if (NeverOverridable.Contains(key) || !baked.External.AllowedSettings.Contains(key))
            {
                r.Error("EXT_FIELD_FORBIDDEN", SourceName, 0, "Le paramètre '" + key + "' n'est pas modifiable depuis le fichier externe.", "Les paramètres modifiables sont listés dans configuration.json > external > allowed_settings.");
                return;
            }
            if (!SetSetting(target.Settings, key, value)) r.Error("EXT_BAD_VALUE", SourceName, 0, "Valeur invalide pour '" + key + "'.", "Attendu : " + (IsBoolSetting(key) ? "true/false" : "un nombre") + ".");
        }

        private static readonly HashSet<string> SettingKeys = new HashSet<string>
        {
            "starting_seeds","starting_lives","max_lives","lives_regen_per_second","lives_on_wave_clear","auto_start_waves","spawn_jitter","fixed_step_seconds","max_game_speed","max_steps_per_frame",
            "max_enemies_per_wave","dominance_ratio_threshold","balance_test_budget","balance_test_max_seconds","telemetry_enabled","telemetry_decimal_separator"
        };

        private static bool IsBoolSetting(string k) => k == "auto_start_waves" || k == "telemetry_enabled";

        private static bool SettingEquals(GameSettings s, string key, object v)
        {
            if (key == "telemetry_decimal_separator") return v is string str && str == s.TelemetryDecimalSeparator;
            if (IsBoolSetting(key)) return v is bool b && b == (key == "auto_start_waves" ? s.AutoStartWaves : s.TelemetryEnabled);
            if (!(v is double d)) return false;
            return Math.Abs(GetNumber(s, key) - d) < 1e-6; // TECH
        }

        private static double GetNumber(GameSettings s, string key)
        {
            switch (key)
            {
                case "starting_seeds": return s.StartingSeeds;
                case "starting_lives": return s.StartingLives;
                case "max_lives": return s.MaxLives;
                case "lives_regen_per_second": return s.LivesRegenPerSecond;
                case "lives_on_wave_clear": return s.LivesOnWaveClear;
                case "spawn_jitter": return s.SpawnJitter;
                case "fixed_step_seconds": return s.FixedStepSeconds;
                case "max_game_speed": return s.MaxGameSpeed;
                case "max_steps_per_frame": return s.MaxStepsPerFrame;
                case "max_enemies_per_wave": return s.MaxEnemiesPerWave;
                case "dominance_ratio_threshold": return s.DominanceRatioThreshold;
                case "balance_test_budget": return s.BalanceTestBudget;
                case "balance_test_max_seconds": return s.BalanceTestMaxSeconds;
                default: return double.NaN;
            }
        }

        private static bool SetSetting(GameSettings s, string key, object v)
        {
            if (IsBoolSetting(key))
            {
                if (!(v is bool b)) return false;
                if (key == "auto_start_waves") s.AutoStartWaves = b; else s.TelemetryEnabled = b;
                return true;
            }
            if (!(v is double d) || double.IsNaN(d) || double.IsInfinity(d)) return false;
            switch (key)
            {
                case "starting_seeds": s.StartingSeeds = (int)d; return true;
                case "starting_lives": s.StartingLives = (int)d; return true;
                case "max_lives": s.MaxLives = (int)d; return true;
                case "lives_regen_per_second": s.LivesRegenPerSecond = (float)d; return true;
                case "lives_on_wave_clear": s.LivesOnWaveClear = (int)d; return true;
                case "spawn_jitter": s.SpawnJitter = (float)d; return true;
                case "max_game_speed": s.MaxGameSpeed = (float)d; return true;
                case "max_enemies_per_wave": s.MaxEnemiesPerWave = (int)d; return true;
                case "dominance_ratio_threshold": s.DominanceRatioThreshold = (float)d; return true;
                case "balance_test_budget": s.BalanceTestBudget = (int)d; return true;
                case "balance_test_max_seconds": s.BalanceTestMaxSeconds = (float)d; return true;
                default: return false;
            }
        }

        private delegate bool FieldSetter<T>(T target, string field, double value, out bool known);

        private static void ApplyEntity<T>(GameData baked, T target, string id, object fields, List<string> allowed, FieldSetter<T> setter, string kind, ValidationReport r) where T : class
        {
            if (target == null) { r.Error("EXT_UNKNOWN_ID", SourceName, 0, "Le " + kind + " '" + id + "' n'existe pas : impossible d'en modifier les valeurs."); return; }
            var dict = fields as Dictionary<string, object>;
            if (dict == null) { r.Error("EXT_BAD_VALUE", SourceName, 0, "Les valeurs de '" + id + "' doivent former un objet { ... }."); return; }
            foreach (var kv in dict)
            {
                if (!allowed.Contains(kv.Key)) { r.Error("EXT_FIELD_FORBIDDEN", SourceName, 0, "Le champ '" + kv.Key + "' de '" + id + "' n'est pas modifiable depuis le fichier externe.", "Voir configuration.json > external."); continue; }
                if (!(kv.Value is double d) || double.IsNaN(d) || double.IsInfinity(d)) { r.Error("EXT_BAD_VALUE", SourceName, 0, "'" + id + "." + kv.Key + "' doit être un nombre."); continue; }
                if (!setter(target, kv.Key, d, out bool known)) r.Error(known ? "EXT_BAD_VALUE" : "EXT_UNKNOWN_KEY", SourceName, 0, "Champ '" + kv.Key + "' inconnu pour '" + id + "'.");
            }
        }

        private static bool EnemyField(EnemyDefinition e, string f, double v, out bool known)
        {
            known = true;
            switch (f)
            {
                case "max_hp": e.MaxHp = (float)v; return true;
                case "speed": e.Speed = (float)v; return true;
                case "reward_seeds": e.RewardSeeds = (int)v; return true;
                case "damage_to_goal": e.DamageToGoal = (int)v; return true;
                case "armor": e.Armor = (float)v; return true;
                case "slow_resistance": e.SlowResistance = (float)v; return true;
                case "regen_per_second": e.RegenPerSecond = (float)v; return true;
                case "size": e.Size = (float)v; return true;
                default: known = false; return false;
            }
        }

        private static bool DefenseField(DefenseDefinition p, string f, double v, out bool known)
        {
            known = true;
            switch (f)
            {
                case "cost": p.Cost = (int)v; return true;
                case "damage": p.Damage = (float)v; return true;
                case "range": p.Range = (float)v; return true;
                case "fire_rate": p.FireRate = (float)v; return true;
                case "splash_radius": p.SplashRadius = (float)v; return true;
                case "max_targets": p.MaxTargets = (int)v; return true;
                case "slow_factor": p.SlowFactor = (float)v; return true;
                case "slow_duration": p.SlowDuration = (float)v; return true;
                case "armor_pierce": p.ArmorPierce = (float)v; return true;
                case "projectile_speed": p.ProjectileSpeed = (float)v; return true;
                default: known = false; return false;
            }
        }
    }
}
