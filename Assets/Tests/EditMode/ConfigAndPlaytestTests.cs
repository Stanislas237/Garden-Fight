using System;
using System.Linq;
using GardenFight.Data;
using GardenFight.Gameplay;
using GardenFight.Simulation;
using GardenFight.Telemetry;
using NUnit.Framework;

namespace GardenFight.Tests
{
    public class ConfigAndPlaytestTests
    {
        [Test]
        public void ExternalConfig_Absent_Valid_Forbidden_Invalid_AreAllHandledWithoutBreakingTheGame()
        {
            var baked = TestSupport.LoadValid();
            // les valeurs du designer changent : le test lit celles du dépôt au lieu de les supposer
            int seeds = baked.Settings.StartingSeeds; float damage = baked.GetDefense("scarecrow").Damage;
            var none = ConfigLoader.Load(baked, null);
            Assert.AreEqual(ConfigStatus.BakedOnly, none.Status); Assert.AreEqual(baked, none.Data);
            var ok = ConfigLoader.Load(baked, "{\"settings\":{\"starting_seeds\":300},\"overrides\":{\"defenses\":{\"scarecrow\":{\"damage\":7}}}}");
            Assert.AreEqual(ConfigStatus.ExternalApplied, ok.Status);
            CollectionAssert(ok.Changes, "settings.starting_seeds : " + seeds + " → 300"); CollectionAssert(ok.Changes, "defenses.scarecrow.damage : " + damage.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " → 7");
            Assert.AreEqual(2, ok.Changes.Count);
            Assert.AreEqual(damage, baked.GetDefense("scarecrow").Damage, 0.001, "les données du build restent intactes");
            foreach (var bad in new[] { "{\"settings\":{\"fixed_step_seconds\":0.5}}", "{ pas du json", "{\"overrides\":{\"enemies\":{\"aphid\":{\"max_hp\":0}}}}", "{\"overrides\":{\"defenses\":{\"nope\":{\"damage\":1}}}}" })
            {
                var o = ConfigLoader.Load(baked, bad);
                Assert.AreEqual(ConfigStatus.ExternalRejected, o.Status, bad); Assert.AreEqual(baked, o.Data, "valeurs d'origine conservées"); StringAssert.Contains("REFUSÉ", o.Message);
            }
            var same = ConfigLoader.Load(baked, "{\"settings\":{\"starting_seeds\":" + seeds + "}}");
            Assert.AreEqual(0, same.Changes.Count);
        }

        private static void CollectionAssert(System.Collections.Generic.List<string> list, string expected) { Assert.IsTrue(list.Contains(expected), "attendu : " + expected + " ; obtenu : " + string.Join(" | ", list)); }

        [Test]
        public void GameDataDiff_ReportsCurveAndStatChanges_AndNothingElse()
        {
            var a = TestSupport.LoadValid(); var b = a.Clone();
            Assert.AreEqual(0, GameDataDiff.Diff(a, b).Count);
            b.GetEnemy("slug").MaxHp += 10; b.Curve.Keys.First(k => k.Time == 5f).Value = 2f;
            var d = GameDataDiff.Diff(a, b);
            CollectionAssert(d, "enemies.slug.max_hp : 60 → 70");
            Assert.IsTrue(d.Any(x => x.StartsWith("difficulty.level.wave5 : 1,3")) || d.Any(x => x.StartsWith("difficulty.level.wave5 : 1.3")));
        }

        [Test]
        public void ConfigJournal_WritesDatedLinesWithChanges()
        {
            var t = ConfigJournal.Format(new DateTime(2026, 12, 23, 14, 5, 9), "Rechargement (F5)", "OK", "2 changement(s)", new[] { "defenses.scarecrow.damage : 5 → 7" });
            StringAssert.Contains("2026-12-23 14:05:09 | Rechargement (F5) | OK | 2 changement(s)", t); StringAssert.Contains("    defenses.scarecrow.damage : 5 → 7", t);
        }

        [Test]
        public void Playtest_IsDeterministic_AndAcceleratingDoesNotChangeTheResult()
        {
            var d = TestSupport.LoadValid();
            var g1 = Playtest.RunOne(d, 3); var g2 = Playtest.RunOne(d, 3);
            Assert.AreEqual(g1.Hash, g2.Hash); Assert.Greater(g1.DefensesBuilt, 0, "le joueur automatique achète");
            var rows = Playtest.CheckAcceleration(d, 1);
            Assert.AreEqual(4, rows.Count); foreach (var r in rows) Assert.IsTrue(r.SameAsReference, r.Label);
        }

        [Test]
        public void Playtest_SeparatesEasyFromHardConfigurations()
        {
            var easy = TestSupport.LoadValid(); foreach (var e in easy.Enemies) e.MaxHp *= 0.05f;
            var hard = TestSupport.LoadValid(); foreach (var e in hard.Enemies) e.MaxHp *= 50f;
            var se = Playtest.RunBatch(easy, 5, 1, "facile", "t"); var sh = Playtest.RunBatch(hard, 5, 1, "dur", "t");
            Assert.AreEqual(5, se.Victories); Assert.AreEqual(0, sh.Victories); Assert.Greater(se.AvgLives, sh.AvgLives);
            var md = Playtest.ToMarkdown(sh, se, Playtest.CheckAcceleration(easy, 1));
            StringAssert.Contains("Précédente", md); StringAssert.Contains("Identique à la référence", md); StringAssert.Contains("0 / 5 (0 %)", md);
            var back = PlaytestSummary.FromJson(se.ToJson()); Assert.AreEqual(se.Victories, back.Victories);
        }
    }
}
