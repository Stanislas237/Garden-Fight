using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using GardenFight.Core;

namespace GardenFight.Data
{
    /// <summary>Source de fichiers de données (dossier disque ou mémoire pour les tests).</summary>
    public interface IDataSource
    {
        bool Exists(string fileName);
        string ReadAllText(string fileName);
    }

    public sealed class DirectoryDataSource : IDataSource
    {
        private readonly string _dir;
        public DirectoryDataSource(string directory) { _dir = directory; }
        public bool Exists(string fileName) => File.Exists(Path.Combine(_dir, fileName));
        public string ReadAllText(string fileName) => File.ReadAllText(Path.Combine(_dir, fileName), Encoding.UTF8);
    }

    public sealed class InMemoryDataSource : IDataSource
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
        public bool Exists(string fileName) => Files.ContainsKey(fileName);
        public string ReadAllText(string fileName) => Files[fileName];
    }

    public sealed class LoadResult
    {
        public GameData Data;
        public ValidationReport Report;
        public string ContentHash;
        public bool Success => !Report.HasErrors;
    }

    /// <summary>Pipeline unique CSV/JSON → GameData validé. Utilisé par l'importateur Unity, le build, les tests et la simulation.</summary>
    public static class DesignerDataLoader
    {
        public const string EnemiesFile = "nuisibles.csv";
        public const string DefensesFile = "protections.csv";
        public const string WaveGroupsFile = "vagues.csv";
        public const string WaveMetaFile = "vagues.json";
        public const string DifficultyFile = "difficulte.json";
        public const string ConfigFile = "configuration.json";

        public static readonly string[] AllFiles = { EnemiesFile, DefensesFile, WaveGroupsFile, WaveMetaFile, DifficultyFile, ConfigFile };

        private static readonly string[] EnemyRequired = { "id", "name", "movement", "max_hp", "speed", "reward_seeds", "damage_to_goal", "armor", "slow_resistance", "regen_per_second", "size", "color_hex" };
        private static readonly string[] EnemyOptional = { "description", "spawn_on_death_id", "spawn_on_death_count", "sprite_orient", "sprite_facing_deg" };
        private static readonly string[] DefenseRequired = { "id", "name", "attack_type", "target_priority", "cost", "damage", "range", "fire_rate", "splash_radius", "max_targets", "slow_factor", "slow_duration", "armor_pierce", "hits_ground", "hits_air", "size", "color_hex" };
        private static readonly string[] DefenseOptional = { "description", "sprite_orient", "sprite_facing_deg", "projectile_sprite", "projectile_speed" };
        private static readonly string[] WaveRequired = { "wave_id", "enemy_id", "count", "spawn_interval", "start_delay" };

        public static LoadResult Load(IDataSource source)
        {
            var report = new ValidationReport();
            var data = new GameData();
            var texts = new Dictionary<string, string>();
            foreach (var f in AllFiles)
            {
                if (!source.Exists(f))
                {
                    report.Error("FILE_MISSING", f, 0, "Le fichier '" + f + "' est introuvable.", "Placez-le dans le dossier donnees/ (voir docs/GUIDE_IMPORT.md).");
                    continue;
                }
                texts[f] = source.ReadAllText(f);
            }

            if (texts.TryGetValue(EnemiesFile, out var enemiesText)) ParseEnemies(enemiesText, data, report);
            if (texts.TryGetValue(DefensesFile, out var defensesText)) ParseDefenses(defensesText, data, report);
            if (texts.TryGetValue(WaveMetaFile, out var waveMeta)) ParseWaveMeta(waveMeta, data, report);
            if (texts.TryGetValue(WaveGroupsFile, out var waveGroups)) ParseWaveGroups(waveGroups, data, report);
            if (texts.TryGetValue(DifficultyFile, out var diff)) ParseDifficulty(diff, data, report);
            if (texts.TryGetValue(ConfigFile, out var cfg)) ParseConfiguration(cfg, data, report);

            data.BuildIndex();
            string hash = ComputeHash(texts);
            data.ContentHash = hash;
            DataValidator.Validate(data, report);
            return new LoadResult { Data = data, Report = report, ContentHash = hash };
        }

        public static string ComputeHash(Dictionary<string, string> texts)
        {
            using (var sha = SHA256.Create())
            {
                var sb = new StringBuilder();
                foreach (var f in AllFiles)
                {
                    sb.Append(f).Append('\n');
                    if (texts.TryGetValue(f, out var t)) sb.Append(t.Replace("\r\n", "\n").TrimStart('\uFEFF'));
                    sb.Append('\n');
                }
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                var hex = new StringBuilder();
                foreach (var b in bytes) hex.Append(b.ToString("x2"));
                return hex.ToString();
            }
        }

        // ---------- CSV ----------

        private static void ParseEnemies(string text, GameData data, ValidationReport report)
        {
            var table = CsvParser.Parse(text, EnemiesFile, report);
            var r = new TableReader(table, report, EnemyRequired, EnemyOptional);
            if (!r.HeadersOk) return;
            foreach (var row in table.Rows)
            {
                data.Enemies.Add(new EnemyDefinition
                {
                    SourceLine = row.Line,
                    Id = r.Str(row, "id"),
                    Name = r.Str(row, "name"),
                    Description = r.Str(row, "description", false),
                    Movement = r.Enum(row, "movement", Movement.Ground),
                    MaxHp = r.Float(row, "max_hp"),
                    Speed = r.Float(row, "speed"),
                    RewardSeeds = r.Int(row, "reward_seeds"),
                    DamageToGoal = r.Int(row, "damage_to_goal"),
                    Armor = r.Float(row, "armor"),
                    SlowResistance = r.Float(row, "slow_resistance"),
                    RegenPerSecond = r.Float(row, "regen_per_second"),
                    SpawnOnDeathId = r.Str(row, "spawn_on_death_id", false),
                    SpawnOnDeathCount = r.Int(row, "spawn_on_death_count", false),
                    Size = r.Float(row, "size"),
                    ColorHex = r.Str(row, "color_hex"),
                    SpriteOrient = r.EnumOptional(row, "sprite_orient", SpriteOrient.Rotate),
                    SpriteFacingDeg = r.Float(row, "sprite_facing_deg", false, 0f),
                });
            }
        }

        private static void ParseDefenses(string text, GameData data, ValidationReport report)
        {
            var table = CsvParser.Parse(text, DefensesFile, report);
            var r = new TableReader(table, report, DefenseRequired, DefenseOptional);
            if (!r.HeadersOk) return;
            foreach (var row in table.Rows)
            {
                data.Defenses.Add(new DefenseDefinition
                {
                    SourceLine = row.Line,
                    Id = r.Str(row, "id"),
                    Name = r.Str(row, "name"),
                    Description = r.Str(row, "description", false),
                    AttackType = r.Enum(row, "attack_type", AttackType.SingleTarget),
                    TargetPriority = r.Enum(row, "target_priority", TargetPriority.First),
                    Cost = r.Int(row, "cost"),
                    Damage = r.Float(row, "damage"),
                    Range = r.Float(row, "range"),
                    FireRate = r.Float(row, "fire_rate"),
                    SplashRadius = r.Float(row, "splash_radius"),
                    MaxTargets = r.Int(row, "max_targets"),
                    SlowFactor = r.Float(row, "slow_factor"),
                    SlowDuration = r.Float(row, "slow_duration"),
                    ArmorPierce = r.Float(row, "armor_pierce"),
                    HitsGround = r.Bool(row, "hits_ground"),
                    HitsAir = r.Bool(row, "hits_air"),
                    Size = r.Float(row, "size"),
                    ColorHex = r.Str(row, "color_hex"),
                    SpriteOrient = r.EnumOptional(row, "sprite_orient", SpriteOrient.Flip),
                    SpriteFacingDeg = r.Float(row, "sprite_facing_deg", false, 0f),
                    ProjectileSprite = r.Str(row, "projectile_sprite", false),
                    ProjectileSpeed = r.Float(row, "projectile_speed", false, 0f),
                });
            }
        }

        private static void ParseWaveGroups(string text, GameData data, ValidationReport report)
        {
            var table = CsvParser.Parse(text, WaveGroupsFile, report);
            var r = new TableReader(table, report, WaveRequired, new string[0]);
            if (!r.HeadersOk) return;
            foreach (var row in table.Rows)
            {
                string waveId = r.Str(row, "wave_id");
                var group = new WaveGroup
                {
                    SourceLine = row.Line,
                    EnemyId = r.Str(row, "enemy_id"),
                    Count = r.Int(row, "count"),
                    SpawnInterval = r.Float(row, "spawn_interval"),
                    StartDelay = r.Float(row, "start_delay"),
                };
                var wave = data.Waves.Find(w => w.Id == waveId);
                if (wave == null)
                {
                    report.Error("WAVE_META_MISSING", WaveGroupsFile, row.Line, "La vague '" + waveId + "' n'est pas déclarée dans vagues.json.", "Ajoutez { \"id\": \"" + waveId + "\", ... } dans vagues.json.");
                    continue;
                }
                wave.Groups.Add(group);
            }
        }

        // ---------- JSON ----------

        private static Dictionary<string, object> ParseRoot(string text, string file, ValidationReport report)
        {
            try
            {
                if (MiniJson.Parse(text) is Dictionary<string, object> d) return d;
                report.Error("JSON_ROOT", file, 0, "Le fichier doit contenir un objet JSON { ... } à la racine.");
            }
            catch (JsonParseException e)
            {
                report.Error("JSON_SYNTAX", file, e.Line, "JSON invalide : " + e.Message, "Vérifiez les virgules, guillemets et accolades près de cette ligne.");
            }
            return null;
        }

        private static void ParseWaveMeta(string text, GameData data, ValidationReport report)
        {
            var root = ParseRoot(text, WaveMetaFile, report);
            if (root == null) return;
            var arr = JsonRead.Array(root, "waves", WaveMetaFile, report, true);
            if (arr == null) return;
            foreach (var item in arr)
            {
                var o = item as Dictionary<string, object>;
                if (o == null) { report.Error("JSON_TYPE", WaveMetaFile, 0, "Chaque vague doit être un objet { ... }."); continue; }
                data.Waves.Add(new WaveDefinition
                {
                    Id = JsonRead.Str(o, "id", WaveMetaFile, report, true),
                    Label = JsonRead.Str(o, "label", WaveMetaFile, report, false),
                    PrepTime = (float)JsonRead.Num(o, "prep_time", WaveMetaFile, report, true),
                    ClearBonus = (int)JsonRead.Num(o, "clear_bonus", WaveMetaFile, report, true),
                });
            }
        }

        private static void ParseDifficulty(string text, GameData data, ValidationReport report)
        {
            var root = ParseRoot(text, DifficultyFile, report);
            if (root == null) return;
            var w = JsonRead.Obj(root, "weights", DifficultyFile, report, true);
            if (w != null)
            {
                data.Curve.Weights.Hp = (float)JsonRead.Num(w, "hp", DifficultyFile, report, true);
                data.Curve.Weights.Speed = (float)JsonRead.Num(w, "speed", DifficultyFile, report, true);
                data.Curve.Weights.Count = (float)JsonRead.Num(w, "count", DifficultyFile, report, true);
                data.Curve.Weights.Reward = (float)JsonRead.Num(w, "reward", DifficultyFile, report, true);
            }
            var keys = JsonRead.Array(root, "curve", DifficultyFile, report, true);
            if (keys == null) return;
            foreach (var item in keys)
            {
                var o = item as Dictionary<string, object>;
                if (o == null) { report.Error("JSON_TYPE", DifficultyFile, 0, "Chaque clé de la courbe doit être un objet { ... }."); continue; }
                data.Curve.Keys.Add(new CurveKey(
                    (float)JsonRead.Num(o, "time", DifficultyFile, report, true), (float)JsonRead.Num(o, "value", DifficultyFile, report, true),
                    (float)JsonRead.Num(o, "in", DifficultyFile, report, true), (float)JsonRead.Num(o, "out", DifficultyFile, report, true)));
            }
        }

        private static void ParseConfiguration(string text, GameData data, ValidationReport report)
        {
            var root = ParseRoot(text, ConfigFile, report);
            if (root == null) return;
            const string f = ConfigFile;

            var s = JsonRead.Obj(root, "settings", f, report, true);
            if (s != null)
            {
                var g = data.Settings;
                g.StartingSeeds = (int)JsonRead.Num(s, "starting_seeds", f, report, true);
                g.StartingLives = (int)JsonRead.Num(s, "starting_lives", f, report, true);
                g.MaxLives = (int)JsonRead.Num(s, "max_lives", f, report, true);
                g.LivesRegenPerSecond = (float)JsonRead.Num(s, "lives_regen_per_second", f, report, true);
                g.LivesOnWaveClear = (int)JsonRead.Num(s, "lives_on_wave_clear", f, report, true);
                g.AutoStartWaves = JsonRead.Bool(s, "auto_start_waves", f, report, true);
                g.SpawnJitter = (float)JsonRead.Num(s, "spawn_jitter", f, report, true);
                g.FixedStepSeconds = (float)JsonRead.Num(s, "fixed_step_seconds", f, report, true);
                g.MaxGameSpeed = (float)JsonRead.Num(s, "max_game_speed", f, report, true);
                g.MaxStepsPerFrame = (int)JsonRead.Num(s, "max_steps_per_frame", f, report, true);
                g.MaxEnemiesPerWave = (int)JsonRead.Num(s, "max_enemies_per_wave", f, report, true);
                g.DominanceRatioThreshold = (float)JsonRead.Num(s, "dominance_ratio_threshold", f, report, true);
                g.BalanceTestBudget = (int)JsonRead.Num(s, "balance_test_budget", f, report, true);
                g.BalanceTestMaxSeconds = (float)JsonRead.Num(s, "balance_test_max_seconds", f, report, true);
                g.TelemetryEnabled = JsonRead.Bool(s, "telemetry_enabled", f, report, true);
                g.TelemetryDecimalSeparator = JsonRead.Str(s, "telemetry_decimal_separator", f, report, true);
            }

            var t = JsonRead.Obj(root, "terrain", f, report, true);
            if (t != null)
            {
                var terr = data.Terrain;
                terr.Id = JsonRead.Str(t, "id", f, report, true);
                terr.Name = JsonRead.Str(t, "name", f, report, false);
                terr.Width = (int)JsonRead.Num(t, "width", f, report, true);
                terr.Height = (int)JsonRead.Num(t, "height", f, report, true);
                ReadCells(JsonRead.Array(t, "path", f, report, true), terr.Path, "path", report);
                ReadCells(JsonRead.Array(t, "blocked_cells", f, report, false), terr.BlockedCells, "blocked_cells", report);
            }

            var sc = JsonRead.Array(root, "scenarios", f, report, false);
            if (sc != null)
                foreach (var item in sc)
                {
                    var o = item as Dictionary<string, object>;
                    if (o == null) { report.Error("JSON_TYPE", f, 0, "Chaque scénario doit être un objet { ... }."); continue; }
                    data.Scenarios.Add(new ScenarioDefinition
                    {
                        Id = JsonRead.Str(o, "id", f, report, true),
                        Name = JsonRead.Str(o, "name", f, report, false),
                        FirstWave = (int)JsonRead.Num(o, "first_wave", f, report, true),
                        LastWave = (int)JsonRead.Num(o, "last_wave", f, report, true),
                        Seed = (int)JsonRead.Num(o, "seed", f, report, true),
                        Budget = (int)JsonRead.Num(o, "budget", f, report, false),
                    });
                }

            var ext = JsonRead.Obj(root, "external", f, report, true);
            if (ext != null)
            {
                data.External.AllowedSettings = JsonRead.StringList(ext, "allowed_settings", f, report);
                data.External.AllowedEnemyFields = JsonRead.StringList(ext, "allowed_enemy_fields", f, report);
                data.External.AllowedDefenseFields = JsonRead.StringList(ext, "allowed_defense_fields", f, report);
            }
        }

        private static void ReadCells(List<object> arr, List<Cell> into, string name, ValidationReport report)
        {
            if (arr == null) return;
            foreach (var item in arr)
            {
                var pair = item as List<object>;
                if (pair == null || pair.Count != 2 || !(pair[0] is double) || !(pair[1] is double))
                {
                    report.Error("CFG_CELL_FORMAT", ConfigFile, 0, "'" + name + "' : chaque case doit s'écrire [x, y] avec deux nombres.");
                    continue;
                }
                into.Add(new Cell((int)(double)pair[0], (int)(double)pair[1]));
            }
        }
    }

    /// <summary>Accès typés aux objets JSON avec erreurs lisibles.</summary>
    public static class JsonRead
    {
        public static double Num(Dictionary<string, object> o, string key, string file, ValidationReport r, bool required)
        {
            if (!o.TryGetValue(key, out var v) || v == null)
            {
                if (required) r.Error("CFG_MISSING_KEY", file, 0, "Le paramètre obligatoire '" + key + "' est absent.", "Ajoutez \"" + key + "\" dans " + file + ".");
                return 0;
            }
            if (v is double d) return d;
            r.Error("JSON_TYPE", file, 0, "Le paramètre '" + key + "' doit être un nombre.");
            return 0;
        }

        public static string Str(Dictionary<string, object> o, string key, string file, ValidationReport r, bool required)
        {
            if (!o.TryGetValue(key, out var v) || v == null)
            {
                if (required) r.Error("CFG_MISSING_KEY", file, 0, "Le paramètre obligatoire '" + key + "' est absent.", "Ajoutez \"" + key + "\" dans " + file + ".");
                return "";
            }
            if (v is string s) return s;
            r.Error("JSON_TYPE", file, 0, "Le paramètre '" + key + "' doit être un texte entre guillemets.");
            return "";
        }

        public static bool Bool(Dictionary<string, object> o, string key, string file, ValidationReport r, bool required)
        {
            if (!o.TryGetValue(key, out var v) || v == null)
            {
                if (required) r.Error("CFG_MISSING_KEY", file, 0, "Le paramètre obligatoire '" + key + "' est absent.", "Ajoutez \"" + key + "\" dans " + file + ".");
                return false;
            }
            if (v is bool b) return b;
            r.Error("JSON_TYPE", file, 0, "Le paramètre '" + key + "' doit être true ou false.");
            return false;
        }

        public static Dictionary<string, object> Obj(Dictionary<string, object> o, string key, string file, ValidationReport r, bool required)
        {
            if (!o.TryGetValue(key, out var v) || v == null)
            {
                if (required) r.Error("CFG_MISSING_KEY", file, 0, "La section obligatoire '" + key + "' est absente.", "Ajoutez la section \"" + key + "\" dans " + file + ".");
                return null;
            }
            if (v is Dictionary<string, object> d) return d;
            r.Error("JSON_TYPE", file, 0, "'" + key + "' doit être un objet { ... }.");
            return null;
        }

        public static List<object> Array(Dictionary<string, object> o, string key, string file, ValidationReport r, bool required)
        {
            if (!o.TryGetValue(key, out var v) || v == null)
            {
                if (required) r.Error("CFG_MISSING_KEY", file, 0, "La liste obligatoire '" + key + "' est absente.", "Ajoutez la liste \"" + key + "\" dans " + file + ".");
                return null;
            }
            if (v is List<object> l) return l;
            r.Error("JSON_TYPE", file, 0, "'" + key + "' doit être une liste [ ... ].");
            return null;
        }

        public static List<string> StringList(Dictionary<string, object> o, string key, string file, ValidationReport r)
        {
            var result = new List<string>();
            var arr = Array(o, key, file, r, false);
            if (arr == null) return result;
            foreach (var item in arr)
            {
                if (item is string s) result.Add(s);
                else r.Error("JSON_TYPE", file, 0, "'" + key + "' ne doit contenir que des textes.");
            }
            return result;
        }
    }
}
