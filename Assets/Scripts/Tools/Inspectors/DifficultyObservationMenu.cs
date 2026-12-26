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
    /// Produit la PREUVE demandée en semaine 4 : on relève ce que le jeu fait avec la courbe AVANT, le designer modifie la courbe,
    /// on relève APRÈS, et l'outil écrit dans MESURES.md un bloc daté « ce qui a changé dans la courbe / ce qui a changé dans le jeu ».
    /// Les chiffres sont mesurés en lançant chaque vague avec la vraie logique du jeu : ce n'est pas une affirmation.
    /// </summary>
    public static class DifficultyObservationMenu
    {
        private static string Root => Directory.GetParent(Application.dataPath).FullName;
        private static string BeforePath => Path.Combine(Root, "telemetrie", "comparaisons", "courbe_avant.json");   // état local (ignoré par Git)
        private static string MesuresPath => Path.Combine(Root, "MESURES.md");
        private static string Stamp() => DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        private static void Say(string m) { EditorUtility.DisplayDialog("Observation de la courbe", m, "OK"); Debug.Log("[Observation] " + m); }

        private static bool Load(out GameData data)
        {
            data = null;
            var set = AssetDatabase.LoadAssetAtPath<GameDataSet>(DesignerDataImporter.DatasetPath);
            if (set == null || set.IsEmpty) { Say("Aucune donnée importée : lancez d'abord Tools > Potager Defense > Import Designer Data."); return false; }
            AssetDatabase.SaveAssets();                    // la courbe modifiée est écrite sur disque (nécessaire pour la commiter)
            data = set.ToGameData();
            var rep = DataValidator.Validate(data);
            if (rep.HasErrors) { Debug.LogError(rep.ToText()); Say("Les données sont invalides : voir la Console."); return false; }
            return true;
        }

        [MenuItem("Tools/Potager Defense/Difficulty observation/1. Save the BEFORE state")]
        public static void SaveBefore()
        {
            if (!Load(out var data)) return;
            var obs = DifficultyObservation.Observe(data, "avant modification de la courbe", Stamp());
            Directory.CreateDirectory(Path.GetDirectoryName(BeforePath));
            File.WriteAllText(BeforePath, obs.ToJson(), new UTF8Encoding(false));
            Say("État AVANT relevé le " + obs.Stamp + " (" + obs.Waves.Count + " vagues mesurées).\n\nLe designer peut maintenant modifier la courbe (GameDataSet > Difficulty Curve), puis Ctrl+S, puis menu « 2. Compare AFTER… ».");
        }

        [MenuItem("Tools/Potager Defense/Difficulty observation/2. Compare AFTER and write into MESURES.md")]
        public static void WriteAfter()
        {
            if (!File.Exists(BeforePath)) { Say("Aucun état AVANT : lancez d'abord « 1. Save the BEFORE state » (avant de modifier la courbe)."); return; }
            if (!Load(out var data)) return;
            var before = DifficultyObservation.FromJson(File.ReadAllText(BeforePath));
            var after = DifficultyObservation.Observe(data, "après modification de la courbe", Stamp());
            var md = DifficultyObservation.ToMarkdown(before, after);
            if (md == null) { Say("Aucune différence mesurée entre AVANT et APRÈS : la courbe n'a pas changé (ou n'a pas été modifiée dans GameDataSet). Rien n'a été écrit."); return; }
            File.AppendAllText(MesuresPath, "\n" + md, new UTF8Encoding(false));
            File.WriteAllText(BeforePath, after.ToJson(), new UTF8Encoding(false));      // la prochaine observation partira de cet état
            Debug.Log("[Observation] Bloc ajouté à " + MesuresPath + "\n" + md);
            Say("Observation datée du " + after.Stamp + " écrite à la fin de MESURES.md.\n\nÀ faire : relire, remplacer [NOM DU DESIGNER], coller les lignes [Difficulté] d'une vraie partie, puis commiter MESURES.md et Assets/Data/GameDataSet.asset.");
        }
    }
}
