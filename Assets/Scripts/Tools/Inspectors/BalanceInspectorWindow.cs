using System.Collections.Generic;
using System.IO;
using GardenFight.Configuration;
using GardenFight.Data;
using GardenFight.Simulation;
using UnityEditor;
using UnityEngine;

namespace GardenFight.EditorTools
{
    /// <summary>Balance Inspector : « quelle protection rapporte le plus de dégâts par graine, et laquelle domine ? »</summary>
    public sealed class BalanceInspectorWindow : EditorWindow
    {
        private GameData _data;
        private BalanceReport _report, _other;
        private int _scenario, _otherIndex, _sort;
        private bool _useCsv;
        private string _label = "ma_config", _error = "";
        private Vector2 _scroll;
        private static readonly string[] SortNames = { "Rang (dégâts/graine)", "Éliminations", "Dégâts totaux" };

        [MenuItem("Tools/Potager Defense/Balance Inspector")]
        public static void Open() { GetWindow<BalanceInspectorWindow>("Balance Inspector"); }

        private static string SnapshotDir => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "telemetrie", "comparaisons");

        private bool Reload()
        {
            _error = "";
            if (_useCsv)
            {
                var r = DesignerDataLoader.Load(new DirectoryDataSource(DesignerDataImporter.DefaultDataDir));
                if (!r.Success) { _error = r.Report.ToText(); return false; }
                _data = r.Data;
            }
            else
            {
                var set = AssetDatabase.LoadAssetAtPath<GameDataSet>(DesignerDataImporter.DatasetPath);
                if (set == null || set.IsEmpty) { _error = "Aucune donnée importée : lancez Tools > Potager Defense > Import Designer Data."; return false; }
                _data = set.ToGameData();
                var rep = DataValidator.Validate(_data);
                if (rep.HasErrors) { _error = rep.ToText(); return false; }
            }
            return true;
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Chaque protection est testée SEULE, avec le même budget, sur les mêmes vagues et la même graine, grâce au vrai moteur de jeu. Les protections de contrôle (ralentissement) ne sont pas jugées sur les dégâts : regardez leur colonne « Ralenti/graine ». Lisez aussi « % PV » : près de 100 %, le test est saturé (trop facile) et ne départage plus.", MessageType.Info);
            _useCsv = EditorGUILayout.ToggleLeft("Lire directement donnees/ (sinon : ScriptableObjects importés)", _useCsv);
            if (_data == null && !Reload()) { EditorGUILayout.HelpBox(_error, MessageType.Error); if (GUILayout.Button("Réessayer")) Reload(); return; }
            var names = new string[_data.Scenarios.Count];
            for (int i = 0; i < names.Length; i++) names[i] = _data.Scenarios[i].Name + " (" + _data.Scenarios[i].Id + ")";
            _scenario = Mathf.Clamp(EditorGUILayout.Popup("Scénario", _scenario, names), 0, Mathf.Max(0, names.Length - 1));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Recharger les données", GUILayout.Height(28))) { Reload(); _report = null; }
                if (GUILayout.Button("Lancer l'analyse", GUILayout.Height(28)) && Reload() && _data.Scenarios.Count > 0)
                {
                    EditorUtility.DisplayProgressBar("Balance Inspector", "Simulation en cours…", 0.5f);
                    try { _report = BalanceAnalyzer.Analyze(_data, _data.Scenarios[_scenario]); _report.Label = _label; } finally { EditorUtility.ClearProgressBar(); }
                }
            }
            if (!string.IsNullOrEmpty(_error)) EditorGUILayout.HelpBox(_error, MessageType.Error);
            if (_report == null) return;
            _sort = EditorGUILayout.Popup("Trier par", _sort, SortNames);
            var rows = new List<BalanceRow>(_report.Rows);
            if (_sort == 1) rows.Sort((a, b) => b.Kills.CompareTo(a.Kills)); else if (_sort == 2) rows.Sort((a, b) => b.Damage.CompareTo(a.Damage));
            EditorGUILayout.LabelField("Médiane dégâts/graine (hors contrôle) : " + _report.MedianDamagePerSeed.ToString("0.00") + "   |   seuil de dominance : ×" + _data.Settings.DominanceRatioThreshold);
            Header("Rang", "Protection", "Copies", "Graines", "Dégâts", "Dég./graine", "Élim.", "Cibles", "% PV", "Ralenti/gr.", "Ratio", "Verdict");
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MaxHeight(position.height * 0.5f));
            foreach (var r in rows)
            {
                var old = GUI.contentColor;
                GUI.contentColor = r.Flag == BalanceFlag.Dominant ? new Color(1f, 0.4f, 0.4f) : r.Flag == BalanceFlag.Weak ? new Color(1f, 0.7f, 0.3f) : r.Flag == BalanceFlag.Control ? new Color(0.5f, 0.8f, 1f) : old;
                Header(r.Rank.ToString(), r.Name, r.Copies.ToString(), r.SeedsSpent.ToString(), r.Damage.ToString("0"), r.DamagePerSeed.ToString("0.00"), r.Kills.ToString(), r.Hits.ToString(), r.PercentOfHpPool.ToString("0") + "%", r.SlowSecondsPerSeed.ToString("0.00"), "×" + r.DominanceRatio.ToString("0.00"), Verdict(r.Flag));
                GUI.contentColor = old;
            }
            EditorGUILayout.EndScrollView();
            var dom = _report.Rows.Find(x => x.Flag == BalanceFlag.Dominant);
            EditorGUILayout.HelpBox(dom != null ? "⚠ « " + dom.Name + " » domine : " + dom.DominanceRatio.ToString("0.0") + " × la médiane. Baissez ses dégâts ou augmentez son coût, puis relancez." : "Aucune protection ne dépasse le seuil de dominance sur ce scénario.", dom != null ? MessageType.Warning : MessageType.Info);
            DrawComparison();
        }

        private static string Verdict(BalanceFlag f) { switch (f) { case BalanceFlag.Dominant: return "DOMINANTE"; case BalanceFlag.Weak: return "Faible"; case BalanceFlag.Control: return "Contrôle"; case BalanceFlag.NoData: return "Budget insuffisant"; default: return "Équilibrée"; } }

        private static void Header(params string[] cols)
        {
            using (new EditorGUILayout.HorizontalScope())
                for (int i = 0; i < cols.Length; i++) GUILayout.Label(cols[i], i == 1 ? GUILayout.Width(150) : GUILayout.Width(i == 11 ? 120 : 70));
        }

        private void DrawComparison()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Comparer deux configurations", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                _label = EditorGUILayout.TextField("Nom de l'instantané", _label);
                if (GUILayout.Button("Enregistrer ce résultat", GUILayout.Width(170))) { Directory.CreateDirectory(SnapshotDir); _report.Label = _label; File.WriteAllText(Path.Combine(SnapshotDir, _label + ".json"), _report.ToJson()); }
            }
            if (!Directory.Exists(SnapshotDir)) return;
            var files = Directory.GetFiles(SnapshotDir, "*.json");
            if (files.Length == 0) return;
            var shown = new string[files.Length]; for (int i = 0; i < files.Length; i++) shown[i] = Path.GetFileNameWithoutExtension(files[i]);
            _otherIndex = Mathf.Clamp(EditorGUILayout.Popup("Comparer à", _otherIndex, shown), 0, files.Length - 1);
            if (GUILayout.Button("Comparer (instantané → résultat actuel)")) _other = BalanceReport.FromJson(File.ReadAllText(files[_otherIndex]));
            if (_other == null) return;
            foreach (var d in BalanceComparer.Compare(_other, _report))
                EditorGUILayout.LabelField(d.DefenseId + " : " + d.DamagePerSeedA.ToString("0.00") + " → " + d.DamagePerSeedB.ToString("0.00") + " (" + (d.Delta >= 0 ? "+" : "") + d.Delta.ToString("0.00") + ")   rang " + d.RankA + " → " + d.RankB + "   " + d.FlagA + " → " + d.FlagB);
        }
    }
}
