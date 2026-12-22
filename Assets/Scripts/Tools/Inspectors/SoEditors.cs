using System.Collections.Generic;
using System.IO;
using GardenFight.Configuration;
using GardenFight.Data;
using GardenFight.Simulation;
using UnityEditor;
using UnityEngine;

namespace GardenFight.EditorTools
{
    [CustomEditor(typeof(DefenseDefinitionSO))]
    public sealed class DefenseDefinitionSOEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var d = ((DefenseDefinitionSO)target).data;
            if (d.Cost <= 0) return;
            float shots = d.FireRate * (d.AttackType == AttackType.Splash ? 1f : d.MaxTargets);
            float dps = d.Damage * shots;
            EditorGUILayout.HelpBox("Théorique (cible unique, sans armure) : " + dps.ToString("0.0") + " dégâts/s → " + (dps / d.Cost).ToString("0.000") + " par graine. Le Balance Inspector donne la valeur réelle en simulation.", MessageType.None);
            EditorGUILayout.HelpBox("Ces valeurs sont régénérées par l'import des CSV : pour un changement durable, modifiez donnees/protections.csv. Une modification ici sert aux essais en Play Mode (touche F5 pour recharger).", MessageType.Warning);
        }
    }

    [CustomEditor(typeof(GameDataSet))]
    public sealed class GameDataSetEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var set = (GameDataSet)target;
            EditorGUILayout.HelpBox(set.IsEmpty ? "Vide : lancez l'import." : "Importé le " + set.importedUtc + "\nEmpreinte des CSV : " + set.sourceHash.Substring(0, 12), set.IsEmpty ? MessageType.Warning : MessageType.Info);
            if (GUILayout.Button("Ouvrir l'importateur")) DesignerImporterWindow.Open();
            if (GUILayout.Button("Valider ces données")) { var r = DataValidator.Validate(set.ToGameData()); Debug.Log(r.ToText()); }
            EditorGUILayout.HelpBox("COURBE DE DIFFICULTÉ — axe X : numéro de vague · axe Y : niveau de difficulté (1 = réglage de base). Cliquez sur la courbe ci-dessous pour l'ouvrir, déplacez les points à la souris (clic droit > Add Key pour en ajouter). Le jeu lit la hauteur de la courbe au début de chaque vague. En Play Mode : modifiez puis appuyez sur F5.", MessageType.None);
            DrawDefaultInspector();
            if (GUILayout.Button("Réinitialiser la courbe depuis difficulte.json"))
            {
                var load = DesignerDataLoader.Load(new DirectoryDataSource(DesignerDataImporter.DefaultDataDir));
                if (load.Success) { Undo.RecordObject(set, "Réinitialiser la courbe"); set.SetCurve(load.Data.Curve.Keys); set.difficultyWeights = load.Data.Curve.Weights.Clone(); EditorUtility.SetDirty(set); }
                else Debug.LogError(load.Report.ToText());
            }
            _showPreview = EditorGUILayout.Foldout(_showPreview, "Aperçu : ce que le jeu lit au début de chaque vague", true);
            if (_showPreview && !set.IsEmpty)
            {
                var data = set.ToGameData();
                for (int n = 1; n <= data.Waves.Count; n++)
                {
                    var m = data.Curve.Evaluate(n);
                    EditorGUILayout.LabelField("Vague " + n + " — " + data.Waves[n - 1].Label, "niveau ×" + data.Curve.Level(n).ToString("0.00") + "   PV ×" + m.Hp.ToString("0.00") + "   vitesse ×" + m.Speed.ToString("0.00") + "   effectifs ×" + m.Count.ToString("0.00") + "   graines ×" + m.Reward.ToString("0.00"));
                }
                var rep = DataValidator.Validate(data);
                if (rep.HasErrors) EditorGUILayout.HelpBox(rep.ToText(), MessageType.Error);
            }
        }
        private static bool _showPreview = true;
    }
}
