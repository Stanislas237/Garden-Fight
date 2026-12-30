using System;
using System.IO;
using System.Text;
using GardenFight.Configuration;
using GardenFight.Data;
using GardenFight.Simulation;
using UnityEditor;
using UnityEngine;

namespace GardenFight.EditorTools
{
    /// <summary>
    /// Simulation complète sans joueur avec le vrai moteur : joue N parties avec un joueur automatique, vérifie que l'accélération du temps
    /// ne change pas le résultat, compare à la mesure précédente et écrit un bloc daté dans MESURES.md.
    /// </summary>
    public static class PlaytestMenu
    {
        private const int Games = 20; // VISUAL: nombre de parties jouées par mesure
        private static string Root => Directory.GetParent(Application.dataPath).FullName;
        private static string LastPath => Path.Combine(Root, "telemetrie", "comparaisons", "playtest_dernier.json");   // état local (ignoré par Git)

        [MenuItem("Tools/Potager Defense/Playtest (simulation)/Run and write into MESURES.md")]
        public static void Run()
        {
            var set = AssetDatabase.LoadAssetAtPath<GameDataSet>(DesignerDataImporter.DatasetPath);
            if (set == null || set.IsEmpty) { EditorUtility.DisplayDialog("Playtest", "Aucune donnée importée : lancez d'abord Import Designer Data.", "OK"); return; }
            AssetDatabase.SaveAssets();
            var data = set.ToGameData(); var rep = DataValidator.Validate(data);
            if (rep.HasErrors) { Debug.LogError(rep.ToText()); EditorUtility.DisplayDialog("Playtest", "Données invalides : voir la Console.", "OK"); return; }
            PlaytestSummary now; System.Collections.Generic.List<AccelerationRow> accel;
            try
            {
                string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                now = Playtest.RunBatch(data, Games, 1, "simulation complète", stamp, (i, n) => EditorUtility.DisplayProgressBar("Playtest", "Partie " + i + " / " + n, i / (float)n));
                accel = Playtest.CheckAcceleration(data, 1);
            }
            finally { EditorUtility.ClearProgressBar(); }
            PlaytestSummary previous = File.Exists(LastPath) ? PlaytestSummary.FromJson(File.ReadAllText(LastPath)) : null;
            var md = Playtest.ToMarkdown(now, previous, accel);
            File.AppendAllText(Path.Combine(Root, "MESURES.md"), "\n" + md, new UTF8Encoding(false));
            Directory.CreateDirectory(Path.GetDirectoryName(LastPath)); File.WriteAllText(LastPath, now.ToJson(), new UTF8Encoding(false));
            Debug.Log("[Playtest] Bloc ajouté à MESURES.md\n" + md);
            EditorUtility.DisplayDialog("Playtest", "Mesure du " + now.Stamp + " écrite à la fin de MESURES.md : " + now.Victories + " victoires sur " + now.Games + ".\n\nRelisez, puis commitez MESURES.md.", "OK");
        }
    }
}
