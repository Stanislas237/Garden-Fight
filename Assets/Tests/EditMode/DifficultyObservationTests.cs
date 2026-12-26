using System.Linq;
using GardenFight.Data;
using GardenFight.Simulation;
using GardenFight.Telemetry;
using NUnit.Framework;

namespace GardenFight.Tests
{
    public class DifficultyObservationTests
    {
        private static DifficultyObservation Obs(GameData d, string label) => DifficultyObservation.Observe(d, label, "2026-12-23 10:00");

        [Test]
        public void Observation_ShowsWhatChangedInTheGame_WhenTheCurveChanges()
        {
            var a = TestSupport.LoadValid(); var b = TestSupport.LoadValid();
            var k = b.Curve.Keys.First(x => x.Time == 5f); k.Value = 2.0f; k.InTangent = 0f; k.OutTangent = 0f;   // le designer relève le point de la vague 5
            var before = Obs(a, "avant"); var after = Obs(b, "après");
            Assert.AreEqual(1.3f, before.Waves[4].Level, 0.001); Assert.AreEqual(2.0f, after.Waves[4].Level, 0.001);          // niveau lu au lancement de la vague 5
            Assert.AreEqual(before.Waves[4].EnemyHp * (1f + 1.0f * a.Curve.Weights.Hp) / (1f + 0.3f * a.Curve.Weights.Hp), after.Waves[4].EnemyHp, 0.05);
            Assert.Greater(after.Waves[4].TotalHp, before.Waves[4].TotalHp);
            Assert.AreEqual(before.Waves[0].Level, after.Waves[0].Level, 0.001);                                                // la vague 1 ne change pas
            Assert.AreEqual(before.Waves[0].EnemyHp, after.Waves[0].EnemyHp, 0.001);
        }

        [Test]
        public void Report_IsDatedNamesChangedAndUnchangedWaves_AndIsNullWhenNothingChanged()
        {
            var a = TestSupport.LoadValid(); var b = TestSupport.LoadValid();
            Assert.IsNull(DifficultyObservation.ToMarkdown(Obs(a, "avant"), Obs(b, "après")), "rien n'a changé : pas d'observation");
            b.Curve.Keys.First(x => x.Time == 8f).Value = 3f;
            var md = DifficultyObservation.ToMarkdown(Obs(a, "avant"), Obs(b, "après"));
            StringAssert.Contains("2026-12-23 10:00", md); StringAssert.Contains("→", md); StringAssert.Contains("**←**", md);
            StringAssert.Contains("Vagues inchangées", md); StringAssert.Contains("Aucun fichier de code", md);
        }

        [Test]
        public void Observation_JsonRoundTrip_KeepsTheBeforeState()
        {
            var o = Obs(TestSupport.LoadValid(), "avant");
            var r = DifficultyObservation.FromJson(o.ToJson());
            Assert.AreEqual(o.Waves.Count, r.Waves.Count); Assert.AreEqual(o.Keys.Count, r.Keys.Count);
            Assert.AreEqual(o.Waves[6].EnemyHp, r.Waves[6].EnemyHp, 0.001); Assert.AreEqual(o.Weights.Count, r.Weights.Count, 0.0001);
            Assert.AreEqual(o.Keys[2].OutTangent, r.Keys[2].OutTangent, 0.0001);
        }

        [Test]
        public void DifficultyLogRow_MatchesItsHeader()
        {
            var row = DifficultyLog.Row(new System.DateTime(2026, 12, 23, 14, 5, 9), "g1", 3, 1.15f, 1.15f, 1.02f, 1.04f, 1.03f, 20, 410.5f);
            Assert.AreEqual(DifficultyLog.Header.Split(';').Length, row.Split(';').Length);
            StringAssert.Contains("2026-12-23 14:05:09", row); StringAssert.Contains("1,15", row);
        }
    }
}
