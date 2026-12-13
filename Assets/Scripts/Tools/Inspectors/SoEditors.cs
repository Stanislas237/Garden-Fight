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
            DrawDefaultInspector();
        }
    }
}
