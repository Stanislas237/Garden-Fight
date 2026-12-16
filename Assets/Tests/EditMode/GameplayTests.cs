using System;
using System.Collections.Generic;
using System.Linq;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Gameplay;
using GardenFight.Gameplay.Defenses;
using GardenFight.Simulation;
using GardenFight.Telemetry;
using NUnit.Framework;

namespace GardenFight.Tests
{
    public class GameplayTests
    {
        // Monde minimal : un nuisible, une protection, une vague configurables par le test.
        private static GameData Mini(float hp, float speed, int reward, float armor = 0f)
        {
            var d = TestSupport.LoadValid();
            d.Enemies.RemoveAll(e => e.Id != "aphid"); d.Enemies[0].MaxHp = hp; d.Enemies[0].Speed = speed; d.Enemies[0].RewardSeeds = reward; d.Enemies[0].Armor = armor;
            d.Waves.RemoveRange(1, d.Waves.Count - 1);
            d.Waves[0].Groups.Clear(); d.Waves[0].Groups.Add(new WaveGroup { EnemyId = "aphid", Count = 1, SpawnInterval = 0, StartDelay = 0 });
            d.Waves[0].ClearBonus = 0; d.Waves[0].PrepTime = 0;
            d.Curve.Points.Clear(); d.Curve.Points.Add(new DifficultyPoint { Wave = 1 });
            d.Settings.SpawnJitter = 0; d.Settings.StartingSeeds = 1000;
            d.BuildIndex();
            return d;
        }

        private static BattleWorld Run(GameData d, int seconds, params (string id, int x, int y)[] defs)
        {
            var w = new BattleWorld(d, new BattleOptions { ForceAutoStart = true });
            foreach (var p in defs) Assert.AreEqual(PlacementResult.Ok, w.TryPlaceDefense(p.id, new Cell(p.x, p.y)));
            int n = (int)(seconds / w.Step);
            for (int i = 0; i < n && w.Result == GameResult.InProgress; i++) w.Tick();
            return w;
        }

        [Test]
        public void PathDirection_FollowsSegments_AndDamageEventCarriesPosition()
        {
            var w = new BattleWorld(TestSupport.LoadValid(), new BattleOptions());
            Assert.AreEqual(1f, w.Path.DirectionAt(0f).X, 0.001);                    // départ : vers la droite
            var turn = w.Path.DirectionAt(3.2f);                                       // 2e segment : vers le bas (y décroissant)
            Assert.AreEqual(0f, turn.X, 0.001); Assert.AreEqual(-1f, turn.Y, 0.001);
            Assert.AreEqual(1f, w.Path.DirectionAt(w.Path.Length + 5f).X, 0.001);    // après la fin : dernier segment (vers la droite)
            var d = Mini(1000, 0.5f, 0); var w2 = new BattleWorld(d, new BattleOptions { ForceAutoStart = true });
            w2.TryPlaceDefense("scarecrow", new Cell(0, 4));
            Vec2? seen = null; w2.Events.Subscribe<DamageDealt>(e => seen = e.Position);
            for (int i = 0; i < 300 && !seen.HasValue; i++) w2.Tick();
            Assert.IsTrue(seen.HasValue); Assert.Greater(seen.Value.X, 0f);
        }

        [Test]
        public void PrimaryTarget_IsExactlyTheEnemyTheDefenseFiresAt_AndHasNoSideEffect()
        {
            var d = Mini(1000, 0.5f, 0); d.Waves[0].Groups[0].Count = 3; d.Waves[0].Groups[0].SpawnInterval = 0.6f;
            var w = new BattleWorld(d, new BattleOptions { ForceAutoStart = true });
            w.TryPlaceDefense("scarecrow", new Cell(1, 4));
            var inst = w.Defenses[0]; int checks = 0, mismatches = 0;
            w.Events.Subscribe<DefenseFired>(e => { var t = w.PrimaryTarget(e.Defense); checks++; if (t == null || Math.Abs(t.Position.X - e.To.X) > 1e-4 || Math.Abs(t.Position.Y - e.To.Y) > 1e-4) mismatches++; });
            ulong before = 0;
            for (int i = 0; i < 1500 && w.Result == GameResult.InProgress; i++) { if (i == 700) before = w.StateHash(); w.PrimaryTarget(inst); if (i == 700) Assert.AreEqual(before, w.StateHash(), "lecture seule"); w.Tick(); }
            Assert.Greater(checks, 2); Assert.AreEqual(0, mismatches);
            Assert.IsNull(w.PrimaryTarget(new DefenseInstance { Def = d.GetDefense("scarecrow"), Position = new Vec2(100, 100) }));
        }

        [Test]
        public void Economy_SpendAndEarn_AreConsistent()
        {
            var w = new BattleWorld(TestSupport.LoadValid(), new BattleOptions());
            int start = w.Wallet.Seeds;
            Assert.AreEqual(PlacementResult.NotBuildable, w.TryPlaceDefense("scarecrow", new Cell(0, 3)), "case du chemin");
            Assert.AreEqual(PlacementResult.Ok, w.TryPlaceDefense("scarecrow", new Cell(0, 0)));
            Assert.AreEqual(start - 50, w.Wallet.Seeds);
            Assert.AreEqual(PlacementResult.Occupied, w.TryPlaceDefense("scarecrow", new Cell(0, 0)));
            Assert.AreEqual(PlacementResult.OutOfBounds, w.TryPlaceDefense("scarecrow", new Cell(99, 0)));
            Assert.AreEqual(PlacementResult.UnknownDefense, w.TryPlaceDefense("nope", new Cell(1, 0)));
            Assert.AreEqual(50, w.Wallet.TotalSpent);
        }

        [Test]
        public void Reward_IsPaidOnKill_AndSpeedMatchesPathLength()
        {
            var d = Mini(5, 1f, 7);
            var w = Run(d, 60, ("scarecrow", 1, 2));
            Assert.AreEqual(GameResult.Victory, w.Result);
            Assert.AreEqual(1000 - 50 + 7, w.Wallet.Seeds);
            // sans protection : le nuisible traverse le chemin (longueur/vitesse secondes)
            var w2 = Run(Mini(5, 1f, 7), 60);
            Assert.AreEqual(1, w2.Leaked);
            Assert.AreEqual(w2.Path.Length / 1f, w2.Time, 0.1);
        }

        [Test]
        public void Damage_AppliesArmorAndPierce_AndNeverExceedsHp()
        {
            var d = Mini(1000, 0.2f, 0, armor: 0.5f);
            var e = new GardenFight.Gameplay.Enemies.Enemy();
            e.Reset(1, d.Enemies[0], 0, 0, new DifficultyMultipliers { Hp = 1, Speed = 1, Reward = 1, Count = 1 });
            Assert.AreEqual(5f, e.TakeDamage(10, 0f), 0.0001);
            Assert.AreEqual(7.5f, e.TakeDamage(10, 0.5f), 0.0001);
            e.Hp = 2; Assert.AreEqual(2f, e.TakeDamage(100, 0f), 0.0001);
            Assert.AreEqual(0f, e.Hp);
        }

        [Test]
        public void Range_InsideIsHit_OutsideIsNot()
        {
            var d = Mini(1000, 0.5f, 0);
            d.GetDefense("scarecrow").Range = 1.5f;
            var far = Run(d, 3, ("scarecrow", 0, 6));
            Assert.AreEqual(0, far.Defenses[0].Stats.Shots);
            var near = Run(d, 3, ("scarecrow", 0, 4));
            Assert.Greater(near.Defenses[0].Stats.Shots, 0);
        }

        [Test]
        public void Layers_GroundOnlyDefenseIgnoresAirEnemies()
        {
            var d = TestSupport.LoadValid();
            d.Enemies.RemoveAll(e => e.Id != "moth"); d.Waves.RemoveRange(1, d.Waves.Count - 1);
            d.Waves[0].Groups.Clear(); d.Waves[0].Groups.Add(new WaveGroup { EnemyId = "moth", Count = 3, SpawnInterval = 1, StartDelay = 0 });
            d.Waves[0].PrepTime = 0; d.Settings.StartingSeeds = 1000; d.BuildIndex();
            var w = Run(d, 40, ("pellets", 1, 2));
            Assert.AreEqual(0, w.Defenses[0].Stats.Shots);
        }

        [Test]
        public void Splash_HitsSeveralTargets_AndSlowReducesSpeed()
        {
            var d = Mini(1000, 0.5f, 0);
            d.Waves[0].Groups[0].Count = 4; d.Waves[0].Groups[0].SpawnInterval = 0.1f; d.GetDefense("sprayer").Damage = 1;
            var w = Run(d, 6, ("sprayer", 1, 2));
            var s = w.Defenses[0].Stats;
            Assert.Greater(s.Hits, s.Shots, "une salve de zone touche plusieurs cibles");
            var e = new GardenFight.Gameplay.Enemies.Enemy();
            e.Reset(1, d.Enemies[0], 0, 0, new DifficultyMultipliers { Hp = 1, Speed = 1, Reward = 1, Count = 1 });
            float v = e.EffectiveSpeed; e.ApplySlow(0.4f, 1f, 0);
            Assert.AreEqual(v * 0.6f, e.EffectiveSpeed, 0.0001);
        }

        [Test]
        public void Waves_SpawnExpectedCountWithDifficultyMultiplier_AndPayClearBonus()
        {
            var d = Mini(1, 1f, 0);
            d.Waves[0].Groups[0].Count = 10; d.Waves[0].Groups[0].SpawnInterval = 0.5f; d.Waves[0].ClearBonus = 33;
            d.Curve.Points[0].Count = 1.5f;
            var w = Run(d, 120, ("herbicide", 1, 2), ("scarecrow", 2, 2));
            Assert.AreEqual(15, w.Spawned);
            Assert.AreEqual(GameResult.Victory, w.Result);
            Assert.AreEqual(w.Wallet.TotalEarned, 33 + w.Killed * 0);
        }

        [Test]
        public void SpawnOnDeath_CreatesChildrenInSameWave()
        {
            var d = TestSupport.LoadValid();
            d.Waves.RemoveRange(1, d.Waves.Count - 1);
            d.Waves[0].Groups.Clear(); d.Waves[0].Groups.Add(new WaveGroup { EnemyId = "queen_aphid", Count = 1, SpawnInterval = 0, StartDelay = 0 });
            d.Waves[0].PrepTime = 0; d.Settings.StartingSeeds = 1000; d.BuildIndex();
            var w = Run(d, 120, ("herbicide", 1, 2), ("scarecrow", 2, 2), ("scarecrow", 4, 2));
            Assert.AreEqual(5, w.Spawned);
            Assert.AreEqual(GameResult.Victory, w.Result);
        }

        [Test]
        public void Determinism_SameSeedSameHash_AndAccelerationDoesNotChangeResult()
        {
            var d = TestSupport.LoadValid();
            SimulationRequest Req(double frame, int seed) { var def = d.GetDefense("scarecrow"); return new SimulationRequest { Seed = seed, MaxSeconds = 400, FrameDelta = frame, Budget = 300, InfiniteLives = true, Placements = PlacementPlanner.PlanSingleType(d, def, 300) }; }
            var a = BattleSimulator.Run(d, Req(0, 7));
            var b = BattleSimulator.Run(d, Req(0, 7));
            var fast = BattleSimulator.Run(d, Req(8 * d.Settings.FixedStepSeconds, 7));
            var odd = BattleSimulator.Run(d, Req(0.05, 7));
            Assert.AreEqual(a.StateHash, b.StateHash);
            Assert.AreEqual(a.StateHash, fast.StateHash, "simulation accélérée = simulation normale");
            Assert.AreEqual(a.StateHash, odd.StateHash, "découpage du temps arbitraire");
            Assert.AreEqual(a.Steps, fast.Steps);
            Assert.AreNotEqual(a.StateHash, BattleSimulator.Run(d, Req(0, 8)).StateHash, "autre graine = autre partie (jitter > 0)");
        }

        [Test]
        public void GameSession_PauseStopsTime_AndSpeedMultipliesSteps()
        {
            var d = TestSupport.LoadValid();
            var s1 = new GameSession(new BattleWorld(d, new BattleOptions { ForceAutoStart = true }));
            var s2 = new GameSession(new BattleWorld(d, new BattleOptions { ForceAutoStart = true })) { Speed = 4f };
            s1.Update(1.0); s2.Update(1.0);
            Assert.AreEqual(s1.World.StepCount * 4, s2.World.StepCount, 4);
            s1.Paused = true; long before = s1.World.StepCount; s1.Update(5);
            Assert.AreEqual(before, s1.World.StepCount);
        }

        [Test]
        public void Telemetry_RowsAreCoherent_AndCsvIsExcelFriendly()
        {
            var d = Mini(5, 1f, 2);
            d.Waves[0].Groups[0].Count = 3; d.Waves[0].Groups[0].SpawnInterval = 1;
            var w = new BattleWorld(d, new BattleOptions { ForceAutoStart = true });
            var rec = new TelemetryRecorder(w, "g1");
            w.TryPlaceDefense("scarecrow", new Cell(1, 2));
            for (int i = 0; i < 20000 && w.Result == GameResult.InProgress; i++) w.Tick();
            Assert.AreEqual(2, rec.Rows.Count);
            var total = rec.Rows.Last();
            Assert.AreEqual("TOTAL", total.WaveId); Assert.AreEqual("Victoire", total.Result);
            Assert.AreEqual(total.Spawned, total.Killed + total.Leaked);
            Assert.AreEqual("scarecrowx1", rec.Rows[0].DefensesUsed);
            string line = TelemetryCsv.FormatRow(total, ",");
            Assert.AreEqual(TelemetryCsv.Header.Split(';').Length, line.Split(';').Length);
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gf_telemetry_test.csv");
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            TelemetryCsv.Append(path, rec.Rows, ",");
            var bytes = System.IO.File.ReadAllBytes(path);
            Assert.AreEqual(0xEF, bytes[0]); Assert.AreEqual(3, System.IO.File.ReadAllLines(path).Length);
        }

        [Test]
        public void BalanceAnalyzer_RanksByDamagePerSeed_AndFlagsDominantAndControl()
        {
            var d = TestSupport.LoadValid();
            var rep = BalanceAnalyzer.Analyze(d, d.Scenarios.First(s => s.Id == "mid"));
            Assert.AreEqual(d.Defenses.Count, rep.Rows.Count);
            for (int i = 1; i < rep.Rows.Count; i++) Assert.GreaterOrEqual(rep.Rows[i - 1].DamagePerSeed, rep.Rows[i].DamagePerSeed);
            foreach (var r in rep.Rows.Where(r => r.SeedsSpent > 0)) Assert.AreEqual(r.Damage / r.SeedsSpent, r.DamagePerSeed, 0.0001);
            Assert.AreEqual(BalanceFlag.Control, rep.Rows.First(r => r.DefenseId == "sprinkler").Flag);
            // une protection volontairement cassée doit être déclarée dominante
            d.GetDefense("scarecrow").Damage = 200;
            var cheat = BalanceAnalyzer.Analyze(d, d.Scenarios.First(s => s.Id == "mid"));
            Assert.AreEqual(BalanceFlag.Dominant, cheat.Rows.First(r => r.DefenseId == "scarecrow").Flag);
            Assert.AreEqual("scarecrow", cheat.Rows[0].DefenseId);
        }

        [Test]
        public void BalanceReport_JsonRoundTrip_AndComparison()
        {
            var d = TestSupport.LoadValid();
            var sc = d.Scenarios.First(s => s.Id == "mid");
            var a = BalanceAnalyzer.Analyze(d, sc);
            var a2 = BalanceReport.FromJson(a.ToJson());
            Assert.AreEqual(a.Rows.Count, a2.Rows.Count); Assert.AreEqual(a.Rows[0].DefenseId, a2.Rows[0].DefenseId);
            d.GetDefense("catapult").Damage *= 2;
            var b = BalanceAnalyzer.Analyze(d, sc);
            var delta = BalanceComparer.Compare(a2, b).First(x => x.DefenseId == "catapult");
            Assert.Greater(delta.Delta, 0f);
        }
    }
}
