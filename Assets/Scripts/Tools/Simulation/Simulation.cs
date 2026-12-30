using System;
using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Gameplay;
using GardenFight.Gameplay.Defenses;
using GardenFight.Gameplay.Pathfinding;
using GardenFight.Telemetry;

namespace GardenFight.Simulation
{
    public sealed class PlannedPlacement { public string DefenseId; public Cell Cell; }

    public sealed class SimulationRequest
    {
        public int Seed;
        public int FirstWaveNumber = 1;        // 1-based
        public int LastWaveNumber = -1;        // -1 = dernière
        public int Budget = -1;                // graines de départ (-1 = réglage du jeu)
        public double MaxSeconds;
        public double FrameDelta;              // 0 = un pas par "image" ; >pas = simulation accélérée
        public bool InfiniteLives;
        public bool UseBot;                    // joueur automatique : achète au fil des vagues avec les mêmes règles qu'un joueur
        public List<PlannedPlacement> Placements = new List<PlannedPlacement>();
    }

    public sealed class DefenseTypeStats
    {
        public string DefenseId; public int Copies, SeedsSpent, Hits, Kills, Shots; public float Damage, SlowSeconds;
    }

    public sealed class SimulationResult
    {
        public GameResult Result; public double SimulatedSeconds; public long Steps; public ulong StateHash;
        public int Spawned, Killed, Leaked, Lives; public float TotalHpSpawned;
        public int SeedsEarned, SeedsSpent, WavesCleared, DefensesBuilt;
        public List<DefenseTypeStats> PerDefense = new List<DefenseTypeStats>();
        public List<TelemetryRow> Telemetry = new List<TelemetryRow>();
    }

    /// <summary>Exécute une partie sans joueur avec le MÊME BattleWorld que le jeu réel (aucun moteur parallèle).</summary>
    public static class BattleSimulator
    {
        public static SimulationResult Run(GameData data, SimulationRequest req)
        {
            var opt = new BattleOptions
            {
                Seed = req.Seed, ForceAutoStart = true, FirstWaveIndex = req.FirstWaveNumber - 1,
                LastWaveIndex = req.LastWaveNumber < 0 ? -1 : req.LastWaveNumber - 1,
                StartingSeedsOverride = req.Budget, InfiniteLives = req.InfiniteLives,
            };
            var world = new BattleWorld(data, opt);
            var rec = new TelemetryRecorder(world, "sim");
            foreach (var p in req.Placements) world.TryPlaceDefense(p.DefenseId, p.Cell);
            if (req.UseBot) new BotPlayer(data).Attach(world);
            var session = new GameSession(world);
            double delta = req.FrameDelta > 0 ? req.FrameDelta : world.Step;
            var clock = new SimulationClock(world.Step, data.Settings.MaxStepsPerFrame);
            while (world.Result == GameResult.InProgress && world.Time < req.MaxSeconds)
            {
                int steps = clock.Advance(delta);
                for (int i = 0; i < steps && world.Result == GameResult.InProgress && world.Time < req.MaxSeconds; i++) world.Tick();
            }
            var res = new SimulationResult
            {
                Result = world.Result, SimulatedSeconds = world.Time, Steps = world.StepCount, StateHash = world.StateHash(),
                Spawned = world.Spawned, Killed = world.Killed, Leaked = world.Leaked, Lives = world.Lives, TotalHpSpawned = world.TotalHpSpawned,
                SeedsEarned = world.Wallet.TotalEarned, SeedsSpent = world.Wallet.TotalSpent, Telemetry = rec.Rows, WavesCleared = world.Waves.ClearedCount, DefensesBuilt = world.Defenses.Count,
            };
            var byId = new Dictionary<string, DefenseTypeStats>();
            foreach (var d in world.Defenses)
            {
                if (!byId.TryGetValue(d.Def.Id, out var s)) { s = new DefenseTypeStats { DefenseId = d.Def.Id }; byId[d.Def.Id] = s; res.PerDefense.Add(s); }
                s.Copies++; s.SeedsSpent += d.Def.Cost; s.Hits += d.Stats.Hits; s.Kills += d.Stats.Kills; s.Shots += d.Stats.Shots; s.Damage += d.Stats.Damage; s.SlowSeconds += d.Stats.SlowSeconds;
            }
            return res;
        }
    }

    /// <summary>Choisit les cases qui couvrent le plus de chemin pour une protection donnée (déterministe).</summary>
    public static class PlacementPlanner
    {
        private const float SampleSpacing = 0.25f; // TECH: pas d'échantillonnage du chemin

        /// <summary>Cases constructibles classées de la plus utile (couvre le plus de chemin) à la moins utile ; égalité : ordre de lecture.</summary>
        public static List<Cell> RankCells(GameData data, DefenseDefinition def)
        {
            var path = new PathTrack(data.Terrain);
            var grid = new PlacementGrid(data.Terrain, path);
            var samples = new List<Vec2>();
            for (float d = 0; d <= path.Length; d += SampleSpacing) samples.Add(path.PositionAt(d));
            var scored = new List<KeyValuePair<Cell, int>>();
            float r2 = def.Range * def.Range;
            for (int y = 0; y < data.Terrain.Height; y++)
                for (int x = 0; x < data.Terrain.Width; x++)
                {
                    var c = new Cell(x, y);
                    if (!grid.IsBuildable(c)) continue;
                    var center = PathTrack.Center(c);
                    int cover = 0;
                    foreach (var s in samples) if (Vec2.SqrDistance(center, s) <= r2) cover++;
                    scored.Add(new KeyValuePair<Cell, int>(c, cover));
                }
            scored.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : (a.Key.Y != b.Key.Y ? a.Key.Y.CompareTo(b.Key.Y) : a.Key.X.CompareTo(b.Key.X)));
            var cells = new List<Cell>();
            foreach (var kv in scored) cells.Add(kv.Key);
            return cells;
        }

        public static List<PlannedPlacement> PlanSingleType(GameData data, DefenseDefinition def, int budget)
        {
            var cells = RankCells(data, def);
            var plan = new List<PlannedPlacement>();
            int copies = budget / def.Cost;
            for (int i = 0; i < copies && i < cells.Count; i++) plan.Add(new PlannedPlacement { DefenseId = def.Id, Cell = cells[i] });
            return plan;
        }
    }

    public enum BalanceFlag { Balanced, Dominant, Weak, Control, NoData }

    public sealed class BalanceRow
    {
        public string DefenseId, Name;
        public int Rank, Copies, SeedsSpent, Hits, Kills;
        public float Damage, DamagePerSeed, SlowSecondsPerSeed, PercentOfHpPool, DominanceRatio;
        public bool IsControl;
        public BalanceFlag Flag;
    }

    public sealed class BalanceReport
    {
        public string ScenarioId, DataHash, Label = "";
        public float MedianDamagePerSeed;
        public List<BalanceRow> Rows = new List<BalanceRow>();

        public string ToJson()
        {
            var rows = new List<object>();
            foreach (var r in Rows)
                rows.Add(new Dictionary<string, object> { { "id", r.DefenseId }, { "name", r.Name }, { "rank", r.Rank }, { "copies", r.Copies }, { "seeds", r.SeedsSpent }, { "hits", r.Hits }, { "kills", r.Kills }, { "damage", r.Damage }, { "dps_seed", r.DamagePerSeed }, { "slow_per_seed", r.SlowSecondsPerSeed }, { "hp_pool_pct", r.PercentOfHpPool }, { "ratio", r.DominanceRatio }, { "control", r.IsControl }, { "flag", r.Flag.ToString() } });
            return MiniJson.Serialize(new Dictionary<string, object> { { "scenario", ScenarioId }, { "data_hash", DataHash }, { "label", Label }, { "median", MedianDamagePerSeed }, { "rows", rows } });
        }

        public static BalanceReport FromJson(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var rep = new BalanceReport { ScenarioId = (string)root["scenario"], DataHash = (string)root["data_hash"], Label = (string)root["label"], MedianDamagePerSeed = (float)(double)root["median"] };
            foreach (Dictionary<string, object> o in (List<object>)root["rows"])
                rep.Rows.Add(new BalanceRow
                {
                    DefenseId = (string)o["id"], Name = (string)o["name"], Rank = (int)(double)o["rank"], Copies = (int)(double)o["copies"], SeedsSpent = (int)(double)o["seeds"],
                    Hits = (int)(double)o["hits"], Kills = (int)(double)o["kills"], Damage = (float)(double)o["damage"], DamagePerSeed = (float)(double)o["dps_seed"],
                    SlowSecondsPerSeed = (float)(double)o["slow_per_seed"], PercentOfHpPool = (float)(double)o["hp_pool_pct"], DominanceRatio = (float)(double)o["ratio"],
                    IsControl = (bool)o["control"], Flag = (BalanceFlag)Enum.Parse(typeof(BalanceFlag), (string)o["flag"]),
                });
            return rep;
        }
    }

    /// <summary>
    /// Répond à : « quelle protection inflige le plus de dégâts par graine, et laquelle domine ? ».
    /// Chaque protection est testée seule, avec le même budget, sur les mêmes vagues et la même graine aléatoire.
    /// </summary>
    public static class BalanceAnalyzer
    {
        private const float PercentFactor = 100f; // TECH: conversion en pourcentage

        public static BalanceReport Analyze(GameData data, ScenarioDefinition sc)
        {
            int budget = sc.Budget > 0 ? sc.Budget : data.Settings.BalanceTestBudget;
            var report = new BalanceReport { ScenarioId = sc.Id, DataHash = data.ContentHash };
            foreach (var def in data.Defenses)
            {
                var req = new SimulationRequest { Seed = sc.Seed, FirstWaveNumber = sc.FirstWave, LastWaveNumber = sc.LastWave, Budget = budget, MaxSeconds = data.Settings.BalanceTestMaxSeconds, InfiniteLives = true };
                req.Placements = PlacementPlanner.PlanSingleType(data, def, budget);
                var sim = BattleSimulator.Run(data, req);
                var st = sim.PerDefense.Count > 0 ? sim.PerDefense[0] : new DefenseTypeStats { DefenseId = def.Id };
                var row = new BalanceRow { DefenseId = def.Id, Name = def.Name, Copies = st.Copies, SeedsSpent = st.SeedsSpent, Hits = st.Hits, Kills = st.Kills, Damage = st.Damage, IsControl = def.AttackType == AttackType.Slow };
                if (st.SeedsSpent > 0)
                {
                    row.DamagePerSeed = st.Damage / st.SeedsSpent;
                    row.SlowSecondsPerSeed = st.SlowSeconds / st.SeedsSpent;
                    row.PercentOfHpPool = sim.TotalHpSpawned > 0 ? PercentFactor * st.Damage / sim.TotalHpSpawned : 0f;
                }
                else row.Flag = BalanceFlag.NoData;
                report.Rows.Add(row);
            }
            var comparable = new List<float>();
            foreach (var r in report.Rows) if (!r.IsControl && r.SeedsSpent > 0) comparable.Add(r.DamagePerSeed);
            comparable.Sort();
            report.MedianDamagePerSeed = comparable.Count == 0 ? 0f : (comparable.Count % 2 == 1 ? comparable[comparable.Count / 2] : (comparable[comparable.Count / 2 - 1] + comparable[comparable.Count / 2]) / 2f);
            float thr = data.Settings.DominanceRatioThreshold;
            foreach (var r in report.Rows)
            {
                if (r.Flag == BalanceFlag.NoData) continue;
                r.DominanceRatio = report.MedianDamagePerSeed > 0 ? r.DamagePerSeed / report.MedianDamagePerSeed : 0f;
                r.Flag = r.IsControl ? BalanceFlag.Control : r.DominanceRatio >= thr ? BalanceFlag.Dominant : r.DominanceRatio <= 1f / thr ? BalanceFlag.Weak : BalanceFlag.Balanced;
            }
            report.Rows.Sort((a, b) => b.DamagePerSeed.CompareTo(a.DamagePerSeed));
            for (int i = 0; i < report.Rows.Count; i++) report.Rows[i].Rank = i + 1;
            return report;
        }
    }

    public sealed class BalanceDelta { public string DefenseId; public float DamagePerSeedA, DamagePerSeedB, Delta; public int RankA, RankB; public BalanceFlag FlagA, FlagB; }

    public static class BalanceComparer
    {
        public static List<BalanceDelta> Compare(BalanceReport a, BalanceReport b)
        {
            var list = new List<BalanceDelta>();
            foreach (var rb in b.Rows)
            {
                var ra = a.Rows.Find(x => x.DefenseId == rb.DefenseId);
                if (ra == null) continue;
                list.Add(new BalanceDelta { DefenseId = rb.DefenseId, DamagePerSeedA = ra.DamagePerSeed, DamagePerSeedB = rb.DamagePerSeed, Delta = rb.DamagePerSeed - ra.DamagePerSeed, RankA = ra.Rank, RankB = rb.Rank, FlagA = ra.Flag, FlagB = rb.Flag });
            }
            return list;
        }
    }
}
