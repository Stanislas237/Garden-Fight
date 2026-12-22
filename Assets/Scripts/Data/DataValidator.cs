using System;
using System.Collections.Generic;
using GardenFight.Core;

namespace GardenFight.Data
{
    /// <summary>
    /// Validateur central. Toutes les règles de cohérence des données sont ici : importateur, build, jeu (rechargement),
    /// simulation et tests passent par cette même classe. Les codes d'erreur sont stables (testés).
    /// </summary>
    public static class DataValidator
    {
        // Bornes de cohérence (garde-fous de validation, pas des réglages de gameplay).
        private const float MaxArmorValue = 0.9f;        // TECH: une armure >= 1 rendrait un nuisible invulnérable
        private const float MaxSlowFactorValue = 0.95f;  // TECH: un ralentissement de 100 % bloquerait la partie
        private const float MinStep = 0.005f;            // TECH
        private const float MaxStep = 0.1f;              // TECH
        private const float MaxJitter = 0.5f;            // TECH
        private const float MaxSpeedCap = 16f;           // TECH
        private const int MaxTargetsCap = 32;            // TECH
        private const int MinTerrainSide = 3;            // TECH

        public static void Validate(GameData d, ValidationReport r)
        {
            ValidateEnemies(d, r);
            ValidateDefenses(d, r);
            ValidateTerrain(d, r);
            ValidateSettings(d, r);
            ValidateWaves(d, r);
            ValidateCurve(d, r);
            ValidateScenarios(d, r);
            ValidateCrossRules(d, r);
        }

        public static ValidationReport Validate(GameData d)
        {
            var r = new ValidationReport();
            Validate(d, r);
            return r;
        }

        private static void ValidateEnemies(GameData d, ValidationReport r)
        {
            const string f = DesignerDataLoader.EnemiesFile;
            if (d.Enemies.Count == 0) r.Error("ENEMY_NONE", f, 0, "Aucun nuisible n'est défini.", "Ajoutez au moins une ligne dans nuisibles.csv.");
            var seen = new HashSet<string>();
            foreach (var e in d.Enemies)
            {
                string who = "Nuisible '" + (string.IsNullOrEmpty(e.Id) ? "?" : e.Id) + "'";
                if (string.IsNullOrWhiteSpace(e.Id)) r.Error("ENEMY_ID_MISSING", f, e.SourceLine, "Un nuisible n'a pas d'identifiant.", "Renseignez la colonne 'id' (ex. aphid).");
                else if (!seen.Add(e.Id)) r.Error("ENEMY_ID_DUP", f, e.SourceLine, who + " : identifiant déjà utilisé par une autre ligne.", "Chaque 'id' doit être unique.");
                if (!(e.MaxHp > 0f)) r.Error("ENEMY_HP_INVALID", f, e.SourceLine, who + " : points de vie invalides (" + e.MaxHp + ").", "'max_hp' doit être strictement positif.");
                if (!(e.Speed > 0f)) r.Error("ENEMY_SPEED_INVALID", f, e.SourceLine, who + " : vitesse invalide (" + e.Speed + ").", "'speed' doit être strictement positive.");
                if (e.RewardSeeds < 0) r.Error("ENEMY_REWARD_NEGATIVE", f, e.SourceLine, who + " : récompense négative.", "'reward_seeds' doit être >= 0.");
                if (e.DamageToGoal < 1) r.Error("ENEMY_GOAL_DAMAGE_INVALID", f, e.SourceLine, who + " : 'damage_to_goal' doit être >= 1.");
                if (e.Armor < 0f || e.Armor > MaxArmorValue) r.Error("ENEMY_ARMOR_RANGE", f, e.SourceLine, who + " : armure " + e.Armor + " hors de [0 ; " + MaxArmorValue + "].");
                if (e.SlowResistance < 0f || e.SlowResistance > 1f) r.Error("ENEMY_SLOWRES_RANGE", f, e.SourceLine, who + " : 'slow_resistance' doit être entre 0 et 1.");
                if (e.RegenPerSecond < 0f) r.Error("ENEMY_REGEN_NEGATIVE", f, e.SourceLine, who + " : régénération négative.");
                if (!(e.Size > 0f)) r.Error("ENEMY_SIZE_INVALID", f, e.SourceLine, who + " : taille d'affichage invalide.");
                if (!IsColor(e.ColorHex)) r.Error("ENEMY_COLOR_INVALID", f, e.SourceLine, who + " : couleur '" + e.ColorHex + "' invalide.", "Format attendu : #RRGGBB.");
                if (!string.IsNullOrEmpty(e.SpawnOnDeathId))
                {
                    if (d.GetEnemy(e.SpawnOnDeathId) == null) r.Error("ENEMY_SPAWN_REF", f, e.SourceLine, who + " : 'spawn_on_death_id' = '" + e.SpawnOnDeathId + "' n'existe pas.", "Utilisez l'id d'un nuisible défini dans nuisibles.csv.");
                    if (e.SpawnOnDeathCount < 1) r.Error("ENEMY_SPAWN_COUNT", f, e.SourceLine, who + " : 'spawn_on_death_count' doit être >= 1 quand un nuisible apparaît à sa mort.");
                }
                else if (e.SpawnOnDeathCount != 0) r.Warning("ENEMY_SPAWN_COUNT_IGNORED", f, e.SourceLine, who + " : 'spawn_on_death_count' est ignoré sans 'spawn_on_death_id'.");
            }
            foreach (var e in d.Enemies) if (SpawnCycle(d, e)) r.Error("ENEMY_SPAWN_CYCLE", f, e.SourceLine, "Nuisible '" + e.Id + "' : la chaîne d'apparitions à la mort boucle à l'infini.", "Un nuisible ne peut pas (directement ou non) réapparaître lui-même.");
        }

        private static bool SpawnCycle(GameData d, EnemyDefinition start)
        {
            var cur = start;
            for (int i = 0; i <= d.Enemies.Count && cur != null; i++)
            {
                if (string.IsNullOrEmpty(cur.SpawnOnDeathId)) return false;
                cur = d.GetEnemy(cur.SpawnOnDeathId);
                if (cur == start) return true;
            }
            return cur != null;
        }

        private static void ValidateDefenses(GameData d, ValidationReport r)
        {
            const string f = DesignerDataLoader.DefensesFile;
            if (d.Defenses.Count == 0) r.Error("DEF_NONE", f, 0, "Aucune protection n'est définie.", "Ajoutez au moins une ligne dans protections.csv.");
            var seen = new HashSet<string>();
            float maxRange = Math.Max(d.Terrain.Width, d.Terrain.Height);
            foreach (var p in d.Defenses)
            {
                string who = "Protection '" + (string.IsNullOrEmpty(p.Id) ? "?" : p.Id) + "'";
                if (string.IsNullOrWhiteSpace(p.Id)) r.Error("DEF_ID_MISSING", f, p.SourceLine, "Une protection n'a pas d'identifiant.", "Renseignez la colonne 'id'.");
                else if (!seen.Add(p.Id)) r.Error("DEF_ID_DUP", f, p.SourceLine, who + " : identifiant déjà utilisé par une autre ligne.", "Chaque 'id' doit être unique.");
                if (p.Cost <= 0) r.Error("DEF_COST_INVALID", f, p.SourceLine, who + " : coût invalide (" + p.Cost + ").", "'cost' doit être un entier strictement positif.");
                if (p.Damage < 0f) r.Error("DEF_DAMAGE_NEGATIVE", f, p.SourceLine, who + " : dégâts négatifs.");
                if (!(p.Range > 0f) || (maxRange > 0 && p.Range > maxRange)) r.Error("DEF_RANGE_INVALID", f, p.SourceLine, who + " : portée incohérente (" + p.Range + ").", "'range' doit être > 0 et ne pas dépasser la plus grande dimension du terrain (" + maxRange + " cases).");
                if (!(p.FireRate > 0f)) r.Error("DEF_RATE_INVALID", f, p.SourceLine, who + " : cadence invalide (" + p.FireRate + ").", "'fire_rate' (tirs par seconde) doit être > 0.");
                if (p.MaxTargets < 1 || p.MaxTargets > MaxTargetsCap) r.Error("DEF_MAXTARGETS_INVALID", f, p.SourceLine, who + " : 'max_targets' doit être entre 1 et " + MaxTargetsCap + ".");
                if (p.ProjectileSpeed < 0f) r.Error("DEF_PROJECTILE_SPEED", f, p.SourceLine, who + " : 'projectile_speed' négatif.", "0 = effet instantané ; sinon des cases par seconde.");
                if (p.AttackType == AttackType.Splash && !(p.SplashRadius > 0f)) r.Error("DEF_SPLASH_RADIUS", f, p.SourceLine, who + " : une attaque Splash exige 'splash_radius' > 0.");
                if (p.SplashRadius < 0f) r.Error("DEF_SPLASH_RADIUS", f, p.SourceLine, who + " : 'splash_radius' négatif.");
                if (p.SlowFactor < 0f || p.SlowFactor > MaxSlowFactorValue) r.Error("DEF_SLOW_RANGE", f, p.SourceLine, who + " : 'slow_factor' doit être entre 0 et " + MaxSlowFactorValue + ".");
                if (p.SlowFactor > 0f && !(p.SlowDuration > 0f)) r.Error("DEF_SLOW_DURATION", f, p.SourceLine, who + " : un ralentissement exige 'slow_duration' > 0.");
                if (p.AttackType == AttackType.Slow && !(p.SlowFactor > 0f)) r.Error("DEF_SLOW_MISSING", f, p.SourceLine, who + " : le type Slow exige 'slow_factor' > 0.");
                if (p.ArmorPierce < 0f || p.ArmorPierce > 1f) r.Error("DEF_PIERCE_RANGE", f, p.SourceLine, who + " : 'armor_pierce' doit être entre 0 et 1.");
                if (!p.HitsGround && !p.HitsAir) r.Error("DEF_NO_TARGET_LAYER", f, p.SourceLine, who + " : ne peut toucher ni le sol ni l'air.", "Mettez 'hits_ground' ou 'hits_air' à true.");
                if (!(p.Size > 0f)) r.Error("DEF_SIZE_INVALID", f, p.SourceLine, who + " : taille d'affichage invalide.");
                if (!IsColor(p.ColorHex)) r.Error("DEF_COLOR_INVALID", f, p.SourceLine, who + " : couleur '" + p.ColorHex + "' invalide.", "Format attendu : #RRGGBB.");
            }
        }

        private static void ValidateTerrain(GameData d, ValidationReport r)
        {
            const string f = DesignerDataLoader.ConfigFile;
            var t = d.Terrain;
            if (string.IsNullOrWhiteSpace(t.Id)) r.Error("TERRAIN_ID_MISSING", f, 0, "Le terrain n'a pas d'identifiant.");
            if (t.Width < MinTerrainSide || t.Height < MinTerrainSide) { r.Error("TERRAIN_SIZE", f, 0, "Terrain trop petit (" + t.Width + "x" + t.Height + ").", "Largeur et hauteur doivent être >= " + MinTerrainSide + "."); return; }
            if (t.Path.Count < 2) { r.Error("TERRAIN_PATH_SHORT", f, 0, "Le chemin doit contenir au moins 2 points.", "Listez les virages du chemin dans terrain.path."); return; }
            var pathCells = new HashSet<Cell>();
            for (int i = 0; i < t.Path.Count; i++)
            {
                var c = t.Path[i];
                if (c.X < 0 || c.Y < 0 || c.X >= t.Width || c.Y >= t.Height) { r.Error("TERRAIN_PATH_BOUNDS", f, 0, "Le point de chemin " + c + " est hors du terrain."); continue; }
                if (i == 0) { pathCells.Add(c); continue; }
                var p = t.Path[i - 1];
                if (p.X != c.X && p.Y != c.Y) { r.Error("TERRAIN_PATH_DIAGONAL", f, 0, "Le segment " + p + " → " + c + " n'est pas horizontal ou vertical.", "Les segments du chemin doivent être alignés sur la grille."); continue; }
                if (p.X == c.X && p.Y == c.Y) { r.Error("TERRAIN_PATH_ZERO", f, 0, "Deux points consécutifs identiques : " + c + "."); continue; }
                int dx = Math.Sign(c.X - p.X), dy = Math.Sign(c.Y - p.Y);
                for (int x = p.X, y = p.Y; ; x += dx, y += dy)
                {
                    if (x >= 0 && y >= 0 && x < t.Width && y < t.Height) pathCells.Add(new Cell(x, y));
                    if (x == c.X && y == c.Y) break;
                }
            }
            foreach (var b in t.BlockedCells)
            {
                if (b.X < 0 || b.Y < 0 || b.X >= t.Width || b.Y >= t.Height) r.Error("TERRAIN_BLOCKED_BOUNDS", f, 0, "La case bloquée " + b + " est hors du terrain.");
                else if (pathCells.Contains(b)) r.Error("TERRAIN_BLOCKED_ON_PATH", f, 0, "La case bloquée " + b + " est sur le chemin.");
            }
            int free = t.Width * t.Height - pathCells.Count - t.BlockedCells.Count;
            if (free < 1) r.Error("TERRAIN_NO_BUILDABLE", f, 0, "Aucune case constructible.");
        }

        private static void ValidateSettings(GameData d, ValidationReport r)
        {
            const string f = DesignerDataLoader.ConfigFile;
            var s = d.Settings;
            if (s.StartingSeeds < 0) r.Error("CFG_SEEDS_NEGATIVE", f, 0, "'starting_seeds' ne peut pas être négatif.");
            if (s.StartingLives < 1) r.Error("CFG_LIVES_INVALID", f, 0, "'starting_lives' doit être >= 1.");
            if (s.MaxLives < s.StartingLives) r.Error("CFG_MAXLIVES_INVALID", f, 0, "'max_lives' (" + s.MaxLives + ") doit être >= 'starting_lives' (" + s.StartingLives + ").");
            if (s.LivesRegenPerSecond < 0f) r.Error("CFG_REGEN_INVALID", f, 0, "'lives_regen_per_second' ne peut pas être négatif.");
            if (s.LivesOnWaveClear < 0) r.Error("CFG_HEAL_INVALID", f, 0, "'lives_on_wave_clear' ne peut pas être négatif.");
            if (s.SpawnJitter < 0f || s.SpawnJitter > MaxJitter) r.Error("CFG_JITTER_RANGE", f, 0, "'spawn_jitter' doit être entre 0 et " + MaxJitter + ".");
            if (s.FixedStepSeconds < MinStep || s.FixedStepSeconds > MaxStep) r.Error("CFG_STEP_RANGE", f, 0, "'fixed_step_seconds' doit être entre " + MinStep + " et " + MaxStep + ".");
            if (s.MaxGameSpeed < 1f || s.MaxGameSpeed > MaxSpeedCap) r.Error("CFG_SPEED_RANGE", f, 0, "'max_game_speed' doit être entre 1 et " + MaxSpeedCap + ".");
            if (s.MaxStepsPerFrame < 1) r.Error("CFG_MAXSTEPS_INVALID", f, 0, "'max_steps_per_frame' doit être >= 1.");
            if (s.MaxEnemiesPerWave < 1) r.Error("CFG_MAXENEMIES_INVALID", f, 0, "'max_enemies_per_wave' doit être >= 1.");
            if (!(s.DominanceRatioThreshold > 1f)) r.Error("CFG_DOMINANCE_INVALID", f, 0, "'dominance_ratio_threshold' doit être > 1.");
            if (s.BalanceTestBudget < 1) r.Error("CFG_BUDGET_INVALID", f, 0, "'balance_test_budget' doit être >= 1.");
            if (!(s.BalanceTestMaxSeconds > 0f)) r.Error("CFG_BALANCE_TIME_INVALID", f, 0, "'balance_test_max_seconds' doit être > 0.");
            if (s.TelemetryDecimalSeparator != "," && s.TelemetryDecimalSeparator != ".") r.Error("CFG_DECIMAL_SEPARATOR", f, 0, "'telemetry_decimal_separator' doit valoir \",\" ou \".\".");
        }

        private static void ValidateWaves(GameData d, ValidationReport r)
        {
            const string f = DesignerDataLoader.WaveGroupsFile;
            if (d.Waves.Count == 0) r.Error("WAVE_NONE", DesignerDataLoader.WaveMetaFile, 0, "Aucune vague n'est définie.", "Ajoutez des vagues dans vagues.json et leurs groupes dans vagues.csv.");
            var seen = new HashSet<string>();
            int waveNumber = 0;
            foreach (var w in d.Waves)
            {
                waveNumber++;
                float maxCount = Math.Max(1f, d.Curve.Evaluate(waveNumber).Count);   // effectif de cette vague d'après la courbe
                if (string.IsNullOrWhiteSpace(w.Id)) { r.Error("WAVE_ID_MISSING", DesignerDataLoader.WaveMetaFile, 0, "Une vague n'a pas d'identifiant."); continue; }
                if (!seen.Add(w.Id)) r.Error("WAVE_ID_DUP", DesignerDataLoader.WaveMetaFile, 0, "Vague '" + w.Id + "' déclarée plusieurs fois.", "Chaque vague doit avoir un 'id' unique.");
                if (w.PrepTime < 0f) r.Error("WAVE_PREP_NEGATIVE", DesignerDataLoader.WaveMetaFile, 0, "Vague '" + w.Id + "' : 'prep_time' négatif.");
                if (w.ClearBonus < 0) r.Error("WAVE_BONUS_NEGATIVE", DesignerDataLoader.WaveMetaFile, 0, "Vague '" + w.Id + "' : 'clear_bonus' négatif.");
                if (w.Groups.Count == 0) { r.Error("WAVE_EMPTY", f, 0, "La vague '" + w.Id + "' ne contient aucun groupe de nuisibles.", "Ajoutez des lignes avec wave_id = " + w.Id + " dans vagues.csv."); continue; }
                float total = 0f;
                foreach (var g in w.Groups)
                {
                    if (d.GetEnemy(g.EnemyId) == null) r.Error("WAVE_ENEMY_REF", f, g.SourceLine, "Vague '" + w.Id + "' : le nuisible '" + g.EnemyId + "' n'existe pas.", "Utilisez un 'id' défini dans nuisibles.csv.");
                    if (g.Count < 1) r.Error("WAVE_COUNT_INVALID", f, g.SourceLine, "Vague '" + w.Id + "' : 'count' doit être >= 1.");
                    if (g.SpawnInterval < 0f) r.Error("WAVE_INTERVAL_NEGATIVE", f, g.SourceLine, "Vague '" + w.Id + "' : 'spawn_interval' négatif.");
                    if (g.StartDelay < 0f) r.Error("WAVE_DELAY_NEGATIVE", f, g.SourceLine, "Vague '" + w.Id + "' : 'start_delay' négatif.");
                    if (g.Count > 1 && g.SpawnInterval == 0f) r.Warning("WAVE_SIMULTANEOUS", f, g.SourceLine, "Vague '" + w.Id + "' : " + g.Count + " nuisibles apparaissent exactement au même instant.", "Mettez un 'spawn_interval' > 0 pour les étaler.");
                    total += g.Count;
                }
                if (d.Settings.MaxEnemiesPerWave > 0 && total * maxCount > d.Settings.MaxEnemiesPerWave)
                    r.Error("WAVE_TOO_LARGE", f, 0, "La vague '" + w.Id + "' compte jusqu'à " + (int)Math.Ceiling(total * maxCount) + " nuisibles (difficulté de cette vague incluse), au-delà de la limite " + d.Settings.MaxEnemiesPerWave + ".", "Réduisez les effectifs ou augmentez 'max_enemies_per_wave'.");
            }
        }

        private static void ValidateCurve(GameData d, ValidationReport r)
        {
            const string f = DesignerDataLoader.DifficultyFile;
            var keys = d.Curve.Keys;
            if (keys.Count < 2) { r.Error("DIFF_EMPTY", f, 0, "La courbe de difficulté doit avoir au moins 2 points (" + keys.Count + " trouvé(s)).", "Dans Unity : Assets/Data/GameDataSet > Difficulty Curve ; lancez Tools > Potager Defense > Import Designer Data pour initialiser la courbe depuis difficulte.json."); return; }
            for (int i = 0; i < keys.Count; i++)
            {
                var k = keys[i];
                if (float.IsNaN(k.Time) || float.IsNaN(k.Value) || float.IsNaN(k.InTangent) || float.IsNaN(k.OutTangent)) r.Error("DIFF_MULTIPLIER_INVALID", f, 0, "Point " + (i + 1) + " : valeur non numérique.");
                if (k.Time < 1f) r.Error("DIFF_WAVE_INVALID", f, 0, "Point " + (i + 1) + " : le numéro de vague (axe X) doit être >= 1.");
                if (i > 0 && k.Time <= keys[i - 1].Time) r.Error("DIFF_ORDER", f, 0, "Point " + (i + 1) + " : les numéros de vague (axe X) doivent être strictement croissants.");
            }
            var wt = d.Curve.Weights;
            if (wt.Hp < 0f || wt.Speed < 0f || wt.Count < 0f || wt.Reward < 0f) r.Error("DIFF_WEIGHT_INVALID", f, 0, "Les poids hp/speed/count/reward doivent être >= 0.");
            if (r.HasCode("DIFF_ORDER") || r.HasCode("DIFF_MULTIPLIER_INVALID")) return;
            for (int n = 1; n <= Math.Max(1, d.Waves.Count); n++)
            {
                var m = d.Curve.Evaluate(n);
                if (!(m.Hp > 0f) || !(m.Speed > 0f) || !(m.Count > 0f) || !(m.Reward >= 0f))
                {
                    r.Error("DIFF_MULTIPLIER_INVALID", f, 0, "Vague " + n + " : la courbe donne un niveau " + d.Curve.Level(n).ToString("0.##") + " qui rend un multiplicateur nul ou négatif.", "Relevez la courbe ou baissez les poids dans difficulte.json.");
                    break;
                }
            }
            if (d.Waves.Count > 0 && keys[keys.Count - 1].Time < d.Waves.Count)
                r.Warning("DIFF_SHORT", f, 0, "La courbe s'arrête à la vague " + keys[keys.Count - 1].Time + " alors que le jeu compte " + d.Waves.Count + " vagues : la dernière valeur est maintenue.");
        }

        private static void ValidateScenarios(GameData d, ValidationReport r)
        {
            const string f = DesignerDataLoader.ConfigFile;
            var seen = new HashSet<string>();
            foreach (var s in d.Scenarios)
            {
                if (string.IsNullOrWhiteSpace(s.Id)) r.Error("SCEN_ID_MISSING", f, 0, "Un scénario n'a pas d'identifiant.");
                else if (!seen.Add(s.Id)) r.Error("SCEN_ID_DUP", f, 0, "Scénario '" + s.Id + "' en double.");
                if (s.FirstWave < 1 || s.LastWave < s.FirstWave || s.LastWave > d.Waves.Count)
                    r.Error("SCEN_WAVE_RANGE", f, 0, "Scénario '" + s.Id + "' : vagues " + s.FirstWave + "→" + s.LastWave + " hors de 1→" + d.Waves.Count + ".");
                if (s.Budget < 0) r.Error("SCEN_BUDGET", f, 0, "Scénario '" + s.Id + "' : budget négatif.");
            }
        }

        private static void ValidateCrossRules(GameData d, ValidationReport r)
        {
            if (d.Defenses.Count == 0 || d.Waves.Count == 0) return;
            bool anyAir = false, anyGround = false;
            foreach (var w in d.Waves)
                foreach (var g in w.Groups)
                {
                    var e = d.GetEnemy(g.EnemyId);
                    if (e == null) continue;
                    if (e.Movement == Movement.Air) anyAir = true; else anyGround = true;
                }
            bool canAir = false, canGround = false;
            int cheapest = int.MaxValue;
            foreach (var p in d.Defenses)
            {
                if (p.HitsAir && p.Damage > 0f) canAir = true;
                if (p.HitsGround && p.Damage > 0f) canGround = true;
                if (p.Cost > 0 && p.Cost < cheapest) cheapest = p.Cost;
            }
            if (anyAir && !canAir) r.Error("COMP_AIR_UNBEATABLE", DesignerDataLoader.WaveGroupsFile, 0, "Des vagues contiennent des nuisibles volants mais aucune protection ne peut les toucher.", "Ajoutez une protection avec hits_air = true et des dégâts > 0.");
            if (anyGround && !canGround) r.Error("COMP_GROUND_UNBEATABLE", DesignerDataLoader.WaveGroupsFile, 0, "Des vagues contiennent des nuisibles terrestres mais aucune protection ne peut les toucher.", "Ajoutez une protection avec hits_ground = true et des dégâts > 0.");
            if (cheapest != int.MaxValue && d.Settings.StartingSeeds < cheapest) r.Error("COMP_UNPLAYABLE", DesignerDataLoader.ConfigFile, 0, "Avec " + d.Settings.StartingSeeds + " graines de départ, aucune protection n'est achetable (la moins chère coûte " + cheapest + ").", "Augmentez 'starting_seeds' ou baissez un coût.");
        }

        private static bool IsColor(string hex)
        {
            if (string.IsNullOrEmpty(hex) || hex.Length != 7 || hex[0] != '#') return false;
            for (int i = 1; i < 7; i++) if (!Uri.IsHexDigit(hex[i])) return false;
            return true;
        }
    }
}
