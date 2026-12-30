using System;
using System.Collections.Generic;
using System.IO;
using GardenFight.Configuration;
using GardenFight.Data;
using GardenFight.Telemetry;
using GardenFight.Utilities;
using UnityEngine;

namespace GardenFight.Runtime
{
    /// <summary>
    /// Charge les ScriptableObjects, applique le fichier de configuration externe (à côté du build) et gère le rechargement (touche F5).
    /// Règles : un fichier externe absent, illisible, interdit ou incohérent n'empêche jamais de jouer ; au démarrage on utilise les valeurs du build,
    /// au rechargement on garde les valeurs précédentes. Chaque chargement est écrit dans journal_configuration.log (avec les valeurs changées).
    /// </summary>
    public sealed class RuntimeDataService
    {
        private readonly GameDataSet _set;
        public GameData Data { get; private set; }
        public string Log { get; private set; } = "";
        public ConfigLoadOutcome LastOutcome { get; private set; }

        public static string JournalPath => Path.Combine(ExternalPaths.BaseDir, "journal_configuration.log");

        public RuntimeDataService(GameDataSet set) { _set = set; }

        public bool InitialLoad(out string error)
        {
            if (!Fresh(out var fresh, out error)) return false;
            var o = Merge(fresh);
            Data = o.Data; LastOutcome = o; Log = o.Message;
            Journal("Chargement initial", o.Status == ConfigStatus.ExternalRejected ? "REFUSÉ (valeurs du build utilisées)" : "OK", o.Message, o.Changes);
            if (o.Status == ConfigStatus.ExternalRejected) Debug.LogWarning("[Configuration] " + o.Message + "\n" + o.Report.ToText());
            error = null;
            return true;
        }

        /// <summary>Recharge sans redémarrer. Les données courantes ne changent que si tout est valide ; le résultat est écrit dans le journal.</summary>
        public string Reload()
        {
            string msg, result; IList<string> changes = null;
            if (!Fresh(out var fresh, out var err)) { msg = "Rechargement REFUSÉ (valeurs précédentes conservées) : " + First(err); result = "REFUSÉ"; }
            else
            {
                var o = Merge(fresh);
                if (o.Status == ConfigStatus.ExternalRejected) { msg = "Rechargement REFUSÉ (valeurs précédentes conservées) : " + o.Message; result = "REFUSÉ"; }
                else
                {
                    var diff = GameDataDiff.Diff(Data, o.Data);
                    if (!Data.TryApplyLiveValues(o.Data, out string note)) { msg = "Rechargement non appliqué : " + note; result = "NON APPLIQUÉ"; }
                    else { msg = diff.Count == 0 ? "Rechargement réussi : aucune différence." : "Rechargement réussi : " + diff.Count + " changement(s) appliqué(s)."; result = "OK"; changes = diff; LastOutcome = o; }
                }
            }
            Log = msg; Journal("Rechargement (F5)", result, msg, changes);
            if (result == "OK") Debug.Log("[Configuration] " + msg + (changes != null && changes.Count > 0 ? "\n" + string.Join("\n", changes) : "")); else Debug.LogWarning("[Configuration] " + msg);
            return msg;
        }

        private bool Fresh(out GameData data, out string error)
        {
            data = null; error = null;
            if (_set == null || _set.IsEmpty) { error = "Aucune donnée importée : menu Tools > Potager Defense > Import Designer Data."; return false; }
            data = _set.ToGameData();
            var report = DataValidator.Validate(data);
            if (report.HasErrors) { error = report.ToText(); return false; }
            return true;
        }

        private ConfigLoadOutcome Merge(GameData fresh)
        {
            string text = null, readError = null; string path = ExternalPaths.ExternalConfig;
            if (File.Exists(path)) { try { text = File.ReadAllText(path); } catch (Exception e) { readError = e.Message; } }
            if (readError != null) return new ConfigLoadOutcome { Data = fresh, Status = ConfigStatus.ExternalRejected, Message = "Fichier de configuration externe REFUSÉ : lecture impossible (" + readError + ")." };
            return ConfigLoader.Load(fresh, text);
        }

        private static string First(string text) { int i = text.IndexOf('\n', text.IndexOf("[ERREUR]", StringComparison.Ordinal) < 0 ? 0 : text.IndexOf("[ERREUR]", StringComparison.Ordinal)); return i < 0 ? text : text.Substring(0, i).Trim(); }

        private static void Journal(string evt, string result, string msg, IList<string> changes)
        {
            try { ConfigJournal.Append(JournalPath, ConfigJournal.Format(DateTime.Now, evt, result, msg, changes)); }
            catch (Exception e) { Debug.LogWarning("[Configuration] journal non écrit : " + e.Message); }
        }
    }
}
