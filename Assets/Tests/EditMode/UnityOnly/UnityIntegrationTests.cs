using System.Collections.Generic;
using System.IO;
using GardenFight.Configuration;
using GardenFight.Data;
using GardenFight.EditorBuild;
using GardenFight.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace GardenFight.Tests
{
    // Tests qui exigent l'éditeur Unity (non exécutables hors Unity).
    public class UnityIntegrationTests
    {
        private static string Invalid => Path.Combine(BuildGuard.ProjectRoot, "donnees_invalides");

        // Plusieurs tests importent dans les vrais assets (certains réinitialisent la courbe du designer) :
        // chaque test sauvegarde les fichiers concernés puis les remet exactement dans leur état.
        private readonly Dictionary<string, byte[]> _backup = new Dictionary<string, byte[]>();

        [SetUp]
        public void BackUpProjectFiles()
        {
            AssetDatabase.SaveAssets();   // une courbe modifiée mais pas encore enregistrée ne doit pas être perdue
            _backup.Clear();
            var assetRoot = Path.Combine(BuildGuard.ProjectRoot, DesignerDataImporter.AssetRoot);
            foreach (var f in Directory.GetFiles(assetRoot, "*.asset", SearchOption.AllDirectories)) _backup[f] = File.ReadAllBytes(f);
            foreach (var f in Directory.GetFiles(Invalid, "rapport_import.txt", SearchOption.AllDirectories)) _backup[f] = File.ReadAllBytes(f);
        }

        [TearDown]
        public void RestoreProjectFiles()
        {
            AssetDatabase.SaveAssets();   // vide les modifications en mémoire avant de restaurer les fichiers
            foreach (var file in _backup)
            {
                File.WriteAllBytes(file.Key, file.Value);
                var relative = file.Key.Substring(BuildGuard.ProjectRoot.Length + 1).Replace('\\', '/');
                if (relative.StartsWith("Assets/")) AssetDatabase.ImportAsset(relative, ImportAssetOptions.ForceUpdate);   // recharge l'objet en memoire
            }
        }

        [Test]
        public void BuildGuard_ThrowsForEveryInvalidDataset()
        {
            foreach (var dir in Directory.GetDirectories(Invalid))
                Assert.Throws<BuildFailedException>(() => BuildGuard.EnsureValid(dir), dir);
        }

        [Test]
        public void BuildGuard_AcceptsRealData_AfterImport()
        {
            DesignerDataImporter.Import(BuildGuard.DefaultDataDir, false, out bool ok);
            Assert.IsTrue(ok);
            Assert.DoesNotThrow(() => BuildGuard.EnsureValid(BuildGuard.DefaultDataDir));
        }

        [Test]
        public void Importer_RefusesInvalidData_AndLeavesAssetsUntouched()
        {
            var set = AssetDatabase.LoadAssetAtPath<GameDataSet>(DesignerDataImporter.DatasetPath);
            string before = set.sourceHash;
            DesignerDataImporter.Import(Path.Combine(Invalid, "03_cout_negatif"), false, out bool ok);
            Assert.IsFalse(ok);
            Assert.AreEqual(before, AssetDatabase.LoadAssetAtPath<GameDataSet>(DesignerDataImporter.DatasetPath).sourceHash);
        }

        [Test]
        public void DifficultyCurve_PureEvaluationMatchesUnityAnimationCurve()
        {
            DesignerDataImporter.Import(BuildGuard.DefaultDataDir, false, out _, true);
            var set = AssetDatabase.LoadAssetAtPath<GameDataSet>(DesignerDataImporter.DatasetPath); var data = set.ToGameData();
            for (float w = 0f; w <= 12f; w += 0.25f) Assert.AreEqual(set.difficultyCurve.Evaluate(w), data.Curve.Level(w), 0.001f, "vague " + w);
        }

        [Test]
        public void Import_KeepsTheCurveDrawnByTheDesigner_UnlessResetIsRequested()
        {
            DesignerDataImporter.Import(BuildGuard.DefaultDataDir, false, out _, true);
            var set = AssetDatabase.LoadAssetAtPath<GameDataSet>(DesignerDataImporter.DatasetPath);
            set.difficultyCurve = new AnimationCurve(new Keyframe(1, 2, 0, 0), new Keyframe(10, 2, 0, 0)); EditorUtility.SetDirty(set);
            DesignerDataImporter.Import(BuildGuard.DefaultDataDir, false, out _);
            Assert.AreEqual(2f, set.ToGameData().Curve.Level(5), 0.001f, "la courbe du designer est conservée");
            DesignerDataImporter.Import(BuildGuard.DefaultDataDir, false, out _, true);
            Assert.AreNotEqual(2f, set.ToGameData().Curve.Level(5), "réinitialisation explicite");
        }

        [Test]
        public void ScriptableObjects_RoundTripToIdenticalGameData()
        {
            DesignerDataImporter.Import(BuildGuard.DefaultDataDir, false, out _);
            var csv = DesignerDataLoader.Load(new DirectoryDataSource(BuildGuard.DefaultDataDir)).Data;
            var so = AssetDatabase.LoadAssetAtPath<GameDataSet>(DesignerDataImporter.DatasetPath).ToGameData();
            Assert.AreEqual(csv.Enemies.Count, so.Enemies.Count);
            Assert.AreEqual(csv.GetDefense("scarecrow").Damage, so.GetDefense("scarecrow").Damage);
            Assert.AreEqual(csv.Terrain.Path.Count, so.Terrain.Path.Count);
            Assert.IsFalse(DataValidator.Validate(so).HasErrors);
        }
    }
}
