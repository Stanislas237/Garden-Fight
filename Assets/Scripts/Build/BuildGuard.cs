using System;
using System.IO;
using GardenFight.Configuration;
using GardenFight.Data;
using GardenFight.Validation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GardenFight.EditorBuild
{
    /// <summary>Refuse le build (exception) si les données sont invalides ou si les ScriptableObjects ne correspondent plus aux CSV.</summary>
    public static class BuildGuard
    {
        public const string DataDirArg = "-gardenFightDataDir";
        public const string DataDirEnv = "GARDENFIGHT_DATA_DIR";
        public const string DatasetPath = "Assets/Data/GameDataSet.asset";

        public static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
        public static string DefaultDataDir => Path.Combine(ProjectRoot, "donnees");

        /// <summary>Dossier validé : argument -gardenFightDataDir, sinon variable d'environnement, sinon donnees/. Permet de tester les jeux fautifs sans toucher aux vraies données.</summary>
        public static string ResolveDataDir()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == DataDirArg) return Path.GetFullPath(args[i + 1]);
            var env = Environment.GetEnvironmentVariable(DataDirEnv);
            return string.IsNullOrEmpty(env) ? DefaultDataDir : Path.GetFullPath(env);
        }

        public static void EnsureValid(string dataDir)
        {
            var load = DesignerDataLoader.Load(new DirectoryDataSource(dataDir));
            if (!load.Success) throw new BuildFailedException("BUILD REFUSÉ : données invalides dans '" + dataDir + "'.\n" + load.Report.ToText());
            if (Path.GetFullPath(dataDir) != Path.GetFullPath(DefaultDataDir)) return;
            var set = AssetDatabase.LoadAssetAtPath<GameDataSet>(DatasetPath);
            if (set == null || set.IsEmpty || set.sourceHash != load.ContentHash)
                throw new BuildFailedException("BUILD REFUSÉ : les ScriptableObjects ne correspondent pas aux CSV/JSON actuels. Lancez Tools > Potager Defense > Import Designer Data.");
            var final = DataValidator.Validate(set.ToGameData());   // données réellement embarquées, courbe dessinée dans Unity comprise
            if (final.HasErrors) throw new BuildFailedException("BUILD REFUSÉ : les ScriptableObjects (courbe de difficulté comprise) sont invalides.\n" + final.ToText());
            var scan = HardcodedNumberScanner.ScanDirectory(Path.Combine(Application.dataPath, "Scripts", "Gameplay"));
            if (scan.Count > 0) Debug.LogWarning("[Garden Fight] " + scan.Count + " nombre(s) de réglage en dur détecté(s) dans Scripts/Gameplay (premier : " + scan[0] + ").");
        }
    }

    public sealed class BuildValidationProcessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;
        public void OnPreprocessBuild(BuildReport report) { BuildGuard.EnsureValid(BuildGuard.ResolveDataDir()); }
    }

    /// <summary>Copie configuration.json à côté de l'exécutable pour le réglage sans reconstruction (touche F5 dans le jeu).</summary>
    public sealed class ExternalConfigPostprocessor : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPostprocessBuild(BuildReport report)
        {
            string outDir = Path.GetDirectoryName(report.summary.outputPath);
            if (string.IsNullOrEmpty(outDir)) return;
            File.Copy(Path.Combine(BuildGuard.DefaultDataDir, "configuration.json"), Path.Combine(outDir, "configuration.json"), true);
            Directory.CreateDirectory(Path.Combine(outDir, "telemetrie"));
        }
    }

    public static class BuildCommands
    {
        /// <summary>Ligne de commande : Unity -batchmode -quit -projectPath . -executeMethod GardenFight.EditorBuild.BuildCommands.BuildWindows [-gardenFightDataDir dossier]</summary>
        [MenuItem("Tools/Potager Defense/Build Windows (validated)")]
        public static void BuildWindows()
        {
            var scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Garden.unity" };
            var options = new BuildPlayerOptions { scenes = scenes, locationPathName = "Builds/Windows/GardenFight.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None };
            try
            {
                var result = BuildPipeline.BuildPlayer(options);
                if (result.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Build non réussi : " + result.summary.result);
            }
            catch (Exception e)
            {
                Debug.LogError(e.Message);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }
    }
}
