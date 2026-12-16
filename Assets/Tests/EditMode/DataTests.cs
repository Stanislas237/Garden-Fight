using System.Collections.Generic;
using System.Linq;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Validation;
using NUnit.Framework;

namespace GardenFight.Tests
{
    public class DataTests
    {
        [Test]
        public void RealData_LoadsWithoutErrors_AndMeetsMinimumContent()
        {
            var r = DesignerDataLoader.Load(new DirectoryDataSource(TestSupport.DataDir));
            Assert.IsFalse(r.Report.HasErrors, r.Report.ToText());
            Assert.GreaterOrEqual(r.Data.Enemies.Count, 12);
            Assert.GreaterOrEqual(r.Data.Defenses.Count, 8);
            Assert.GreaterOrEqual(r.Data.Enemies.Count + r.Data.Defenses.Count, 20);
        }

        [Test]
        public void Csv_ParsesSemicolonQuotesDecimalCommaAndBom()
        {
            var rep = new ValidationReport();
            var t = CsvParser.Parse("\uFEFFid;name\n# commentaire\n\na;\"x;y\"\nb;\"q\"\"uote\"\n;;\n", "t.csv", rep);
            Assert.AreEqual(2, t.Rows.Count);
            Assert.AreEqual("x;y", t.Rows[0].Cells[1]);
            Assert.AreEqual("q\"uote", t.Rows[1].Cells[1]);
            var r = new TableReader(t, rep, new[] { "id" }, new[] { "name" });
            var t2 = CsvParser.Parse("v\n1,5\n", "t2.csv", rep);
            Assert.AreEqual(1.5f, new TableReader(t2, rep, new[] { "v" }, new string[0]).Float(t2.Rows[0], "v"), 0.0001);
        }

        [Test]
        public void Csv_BadNumber_IsReportedWithLineAndColumn()
        {
            var src = TestSupport.LoadFiles();
            src.Files["nuisibles.csv"] = src.Files["nuisibles.csv"].Replace(";Ground;12,0;", ";Ground;abc;");
            var r = DesignerDataLoader.Load(src);
            var issue = r.Report.Issues.First(i => i.Code == "CSV_BAD_NUMBER");
            StringAssert.Contains("max_hp", issue.Message);
            Assert.Greater(issue.Line, 0);
        }

        [Test]
        public void SpriteOrientation_IsReadFromCsv_DefaultsWhenColumnsAbsent_AndRejectsBadValue()
        {
            var d = TestSupport.LoadValid();
            Assert.AreEqual(SpriteOrient.Flip, d.GetEnemy("snail").SpriteOrient);
            Assert.AreEqual(180f, d.GetEnemy("aphid").SpriteFacingDeg, 0.001);
            var bad = TestSupport.LoadFiles();
            bad.Files["nuisibles.csv"] = bad.Files["nuisibles.csv"].Replace(";Flip;", ";Spin;");
            Assert.IsTrue(DesignerDataLoader.Load(bad).Report.HasCode("CSV_BAD_ENUM"));
            var legacy = TestSupport.LoadFiles();   // fichier sans les deux colonnes : valeurs par défaut, pas d'erreur
            var lines = legacy.Files["nuisibles.csv"].Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++) if (lines[i].Length > 0 && !lines[i].TrimStart('\uFEFF').StartsWith("#")) { var c = lines[i].Split(';'); lines[i] = string.Join(";", c, 0, c.Length - 2); }
            legacy.Files["nuisibles.csv"] = string.Join("\n", lines);
            var r = DesignerDataLoader.Load(legacy);
            Assert.IsFalse(r.Report.HasErrors, r.Report.ToText());
            Assert.AreEqual(SpriteOrient.Rotate, r.Data.GetEnemy("snail").SpriteOrient);
        }

        [Test]
        public void DefenseAimRules_AreReadFromCsv()
        {
            var d = TestSupport.LoadValid();
            Assert.AreEqual(SpriteOrient.None, d.GetDefense("net").SpriteOrient);          // objet symétrique : ne se tourne pas
            Assert.AreEqual(SpriteOrient.FlipTilt, d.GetDefense("sprinkler").SpriteOrient); // jet : miroir + inclinaison
            Assert.AreEqual(SpriteOrient.Flip, d.GetDefense("scarecrow").SpriteOrient);
            Assert.AreEqual(180f, d.GetDefense("tractor").SpriteFacingDeg, 0.001);          // dessin tourné vers la gauche
            var bad = TestSupport.LoadFiles();
            bad.Files["protections.csv"] = bad.Files["protections.csv"].Replace(";FlipTilt;", ";Spin;");
            Assert.IsTrue(DesignerDataLoader.Load(bad).Report.HasCode("CSV_BAD_ENUM"));
        }

        [Test]
        public void Json_RoundTrip_AndSyntaxError()
        {
            var o = (Dictionary<string, object>)MiniJson.Parse("{\"a\":[1,2.5,{\"b\":\"x\\ny\"}],\"c\":true,\"d\":null}");
            var again = (Dictionary<string, object>)MiniJson.Parse(MiniJson.Serialize(o));
            Assert.AreEqual(2.5, (double)((List<object>)again["a"])[1], 0.0001);
            Assert.Throws<JsonParseException>(() => MiniJson.Parse("{\"a\": }"));
        }

        [Test]
        public void Validator_RejectsEachInvalidDataset()
        {
            var results = InvalidDatasetRunner.RunAll(TestSupport.InvalidDir);
            Assert.GreaterOrEqual(results.Count, 12);
            foreach (var c in results) Assert.IsTrue(c.Passed, c.Case + " : attendu " + string.Join(",", c.Expected) + " obtenu " + string.Join(",", c.Actual));
        }

        [Test]
        public void Validator_DetectsSpawnCycle_AndTooLargeWave()
        {
            var d = TestSupport.LoadValid();
            d.GetEnemy("aphid").SpawnOnDeathId = "queen_aphid"; d.GetEnemy("aphid").SpawnOnDeathCount = 1;
            Assert.IsTrue(DataValidator.Validate(d).HasCode("ENEMY_SPAWN_CYCLE"));
            var d2 = TestSupport.LoadValid();
            d2.Settings.MaxEnemiesPerWave = 5;
            Assert.IsTrue(DataValidator.Validate(d2).HasCode("WAVE_TOO_LARGE"));
        }

        [Test]
        public void Difficulty_InterpolatesLinearSmoothstepStep_AndHoldsEnds()
        {
            var c = new DifficultyCurve();
            c.Points.Add(new DifficultyPoint { Wave = 1, Hp = 1 });
            c.Points.Add(new DifficultyPoint { Wave = 5, Hp = 3 });
            Assert.AreEqual(2f, c.Evaluate(3).Hp, 0.0001);
            Assert.AreEqual(1f, c.Evaluate(0).Hp, 0.0001);
            Assert.AreEqual(3f, c.Evaluate(9).Hp, 0.0001);
            c.Interpolation = CurveInterpolation.Smoothstep;
            Assert.AreEqual(2f, c.Evaluate(3).Hp, 0.0001);
            Assert.Less(c.Evaluate(2).Hp, 1.5f);
            c.Interpolation = CurveInterpolation.Step;
            Assert.AreEqual(1f, c.Evaluate(4.9f).Hp, 0.0001);
        }

        [Test]
        public void ExternalConfig_AppliesAllowedValues_AndRejectsForbiddenOrInvalid()
        {
            var baked = TestSupport.LoadValid();
            var rep = new ValidationReport();
            var ok = ExternalConfig.Apply(baked, "{\"settings\":{\"starting_seeds\":500},\"overrides\":{\"defenses\":{\"scarecrow\":{\"damage\":9}}}}", rep);
            Assert.IsNotNull(ok, rep.ToText());
            Assert.AreEqual(500, ok.Settings.StartingSeeds);
            Assert.AreEqual(9f, ok.GetDefense("scarecrow").Damage, 0.0001);
            Assert.AreEqual(5f, baked.GetDefense("scarecrow").Damage, 0.0001, "les données d'origine ne doivent pas changer");

            var r2 = new ValidationReport();
            Assert.IsNull(ExternalConfig.Apply(baked, "{\"settings\":{\"fixed_step_seconds\":0.5}}", r2));
            Assert.IsTrue(r2.HasCode("EXT_FIELD_FORBIDDEN"));
            var r3 = new ValidationReport();
            Assert.IsNull(ExternalConfig.Apply(baked, "{\"overrides\":{\"enemies\":{\"aphid\":{\"max_hp\":0}}}}", r3));
            Assert.IsTrue(r3.HasCode("EXT_REVALIDATION"));
            var r4 = new ValidationReport();
            Assert.IsNull(ExternalConfig.Apply(baked, "{ pas du json", r4));
            Assert.IsTrue(r4.HasCode("EXT_JSON_INVALID"));
            var r5 = new ValidationReport();
            Assert.IsNull(ExternalConfig.Apply(baked, "{\"overrides\":{\"enemies\":{\"aphid\":{\"color_hex\":1}}}}", r5));
            Assert.IsTrue(r5.HasCode("EXT_FIELD_FORBIDDEN"));
        }

        [Test]
        public void LiveReload_CopiesValues_ButRefusesStructuralChange()
        {
            var live = TestSupport.LoadValid();
            var fresh = live.Clone();
            fresh.GetEnemy("aphid").MaxHp = 99;
            Assert.IsTrue(live.TryApplyLiveValues(fresh, out _));
            Assert.AreEqual(99f, live.GetEnemy("aphid").MaxHp, 0.0001);
            fresh.Enemies.RemoveAt(0);
            Assert.IsFalse(live.TryApplyLiveValues(fresh, out _));
        }

        [Test]
        public void HardcodedScanner_FlagsLiteralsButAllowsTechMarkersAndComments()
        {
            var v = HardcodedNumberScanner.ScanText("class A { float a = 60f; float b = 1f; float c = 3; // ok 99\n float d = 7; // TECH: justifie\n string s = \"12\"; }", "A.cs");
            Assert.AreEqual(2, v.Count);
        }

        [Test]
        public void RealGameplayCode_HasNoHardcodedBalanceNumbers()
        {
            foreach (var sub in new[] { "Gameplay", "Tools/Simulation" })
            {
                var v = HardcodedNumberScanner.ScanDirectory(System.IO.Path.Combine(TestSupport.Root, "Assets/Scripts", sub));
                Assert.AreEqual(0, v.Count, string.Join("\n", v.Select(x => x.ToString())));
            }
        }
    }
}
