using System.IO;
using GardenFight.Configuration;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Utilities;
using UnityEngine;

namespace GardenFight.Runtime
{
    /// <summary>Charge les ScriptableObjects, applique le fichier externe (build) et gère le rechargement avec conservation des valeurs précédentes en cas d'échec.</summary>
    public sealed class RuntimeDataService
    {
        private readonly GameDataSet _set;
        public GameData Data { get; private set; }
        public string Log { get; private set; } = "";

        public RuntimeDataService(GameDataSet set) { _set = set; }

        public bool InitialLoad(out string error)
        {
            var merged = Build(out var report);
            if (merged == null) { error = report.ToText(); return false; }
            Data = merged; error = null; Log = "Données chargées.";
            return true;
        }

        /// <summary>Recharge sans redémarrer. Renvoie un message à afficher. Les données courantes ne changent que si tout est valide.</summary>
        public string Reload()
        {
            var merged = Build(out var report);
            string msg;
            if (merged == null) msg = "Rechargement REFUSÉ (valeurs précédentes conservées) : " + FirstError(report);
            else if (!Data.TryApplyLiveValues(merged, out string note)) msg = "Rechargement non appliqué : " + note;
            else msg = "Rechargement réussi (" + System.DateTime.Now.ToString("HH:mm:ss") + ").";
            Log = msg;
            if (merged == null) Debug.LogWarning(msg + "\n" + report.ToText()); else Debug.Log(msg);
            return msg;
        }

        private GameData Build(out ValidationReport report)
        {
            report = new ValidationReport();
            if (_set == null || _set.IsEmpty) { report.Error("DATASET_EMPTY", "GameDataSet", 0, "Aucune donnée importée.", "Menu Tools > Potager Defense > Import Designer Data."); return null; }
            var fresh = _set.ToGameData();
            DataValidator.Validate(fresh, report);
            if (report.HasErrors) return null;
            string path = ExternalPaths.ExternalConfig;
            if (!File.Exists(path)) return fresh;
            string text;
            try { text = File.ReadAllText(path); }
            catch (System.Exception e) { report.Error("EXT_READ", path, 0, "Lecture impossible : " + e.Message); return null; }
            return ExternalConfig.Apply(fresh, text, report);
        }

        private static string FirstError(ValidationReport r)
        {
            foreach (var i in r.Issues) if (i.Severity == Severity.Error) return i.ToString();
            return "erreur inconnue";
        }
    }
}
