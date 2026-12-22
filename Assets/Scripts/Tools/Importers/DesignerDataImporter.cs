using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GardenFight.Configuration;
using GardenFight.Core;
using GardenFight.Data;
using UnityEditor;
using UnityEngine;

namespace GardenFight.EditorTools
{
    /// <summary>Pipeline CSV/JSON → ScriptableObjects. N'écrit RIEN si les données contiennent une erreur.</summary>
    public static class DesignerDataImporter
    {
        public const string AssetRoot = "Assets/Data";
        public const string DatasetPath = AssetRoot + "/GameDataSet.asset";

        public static string DefaultDataDir => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "donnees");

        public static LoadResult PreValidate(string dir) => DesignerDataLoader.Load(new DirectoryDataSource(dir));

        /// <summary>Importe. Renvoie le rapport texte ; <paramref name="ok"/> indique si les assets ont été mis à jour.</summary>
        public static string Import(string dir, bool deleteOrphans, out bool ok, bool resetCurve = false)
        {
            var load = PreValidate(dir);
            var sb = new StringBuilder();
            sb.AppendLine("Import Garden Fight — " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " — dossier : " + dir);
            sb.Append(load.Report.ToText());
            ok = false;
            if (!load.Success)
            {
                sb.AppendLine("IMPORT ANNULÉ : aucune donnée existante n'a été modifiée. Corrigez les erreurs puis relancez.");
                return Save(dir, sb.ToString());
            }
            var d = load.Data;
            var set = LoadOrCreate<GameDataSet>(DatasetPath);
            set.enemies = SyncList<EnemyDefinitionSO, EnemyDefinition>(AssetRoot + "/Enemies", d.Enemies, e => e.Id, (so, e) => so.data = e.Clone(), deleteOrphans, sb);
            set.defenses = SyncList<DefenseDefinitionSO, DefenseDefinition>(AssetRoot + "/Defenses", d.Defenses, e => e.Id, (so, e) => so.data = e.Clone(), deleteOrphans, sb);
            set.waves = SyncList<WaveDefinitionSO, WaveDefinition>(AssetRoot + "/Waves", d.Waves, e => e.Id, (so, e) => so.data = e.Clone(), deleteOrphans, sb);
            set.settings = d.Settings.Clone();
            set.difficultyWeights = d.Curve.Weights.Clone();
            if (!set.curveSeeded || resetCurve || set.difficultyCurve == null || set.difficultyCurve.length < 2)
            {
                set.SetCurve(d.Curve.Keys);
                sb.AppendLine("Courbe de difficulté initialisée depuis difficulte.json.");
            }
            else sb.AppendLine("Courbe de difficulté CONSERVÉE (elle se modifie à la souris dans Unity). Pour repartir de difficulte.json : cocher « Réinitialiser la courbe ».");
            set.terrainId = d.Terrain.Id; set.terrainName = d.Terrain.Name; set.terrainWidth = d.Terrain.Width; set.terrainHeight = d.Terrain.Height;
            set.terrainPath = new List<Vector2Int>(); foreach (var c in d.Terrain.Path) set.terrainPath.Add(new Vector2Int(c.X, c.Y));
            set.blockedCells = new List<Vector2Int>(); foreach (var c in d.Terrain.BlockedCells) set.blockedCells.Add(new Vector2Int(c.X, c.Y));
            set.scenarios = new List<ScenarioDefinition>(d.Scenarios);
            set.external = d.External.Clone();
            set.sourceHash = load.ContentHash; set.importedUtc = DateTime.UtcNow.ToString("o");
            var finalCheck = DataValidator.Validate(set.ToGameData());
            if (finalCheck.HasErrors) { sb.AppendLine("[ATTENTION] Les données importées (courbe de Unity comprise) sont invalides :"); sb.Append(finalCheck.ToText()); }
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            sb.AppendLine("IMPORT RÉUSSI : " + d.Enemies.Count + " nuisibles, " + d.Defenses.Count + " protections, " + d.Waves.Count + " vagues, " + d.Scenarios.Count + " scénarios. Empreinte " + load.ContentHash.Substring(0, 12) + ".");
            ok = true;
            return Save(dir, sb.ToString());
        }

        private static string Save(string dir, string text)
        {
            try { File.WriteAllText(Path.Combine(dir, "rapport_import.txt"), text, Encoding.UTF8); } catch (Exception e) { Debug.LogWarning("Rapport non écrit : " + e.Message); }
            return text;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static List<TSO> SyncList<TSO, TData>(string folder, List<TData> items, Func<TData, string> id, Action<TSO, TData> apply, bool deleteOrphans, StringBuilder log) where TSO : ScriptableObject
        {
            Directory.CreateDirectory(folder);
            var result = new List<TSO>(); var keep = new HashSet<string>();
            foreach (var item in items)
            {
                string path = folder + "/" + id(item) + ".asset"; keep.Add(path);
                var so = LoadOrCreate<TSO>(path);
                apply(so, item); EditorUtility.SetDirty(so); result.Add(so);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(TSO).Name, new[] { folder }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (keep.Contains(p)) continue;
                if (deleteOrphans) { AssetDatabase.DeleteAsset(p); log.AppendLine("Supprimé (plus dans les CSV) : " + p); }
                else log.AppendLine("[AVERT.] Asset orphelin conservé (absent des CSV) : " + p);
            }
            return result;
        }
    }

    public sealed class DesignerImporterWindow : EditorWindow
    {
        private string _dir;
        private string _report = "";
        private bool _deleteOrphans, _resetCurve;
        private Vector2 _scroll;

        [MenuItem("Tools/Potager Defense/Import Designer Data")]
        public static void Open() { GetWindow<DesignerImporterWindow>("Import Designer Data"); }

        private void OnEnable() { if (string.IsNullOrEmpty(_dir)) _dir = DesignerDataImporter.DefaultDataDir; }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Lit les fichiers du dossier de données (nuisibles.csv, protections.csv, vagues.csv, vagues.json, difficulte.json, configuration.json), les vérifie, puis met à jour les ScriptableObjects. Rien n'est modifié si une erreur est détectée.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                _dir = EditorGUILayout.TextField("Dossier de données", _dir);
                if (GUILayout.Button("Parcourir…", GUILayout.Width(90))) { string p = EditorUtility.OpenFolderPanel("Dossier de données", _dir, ""); if (!string.IsNullOrEmpty(p)) _dir = p; }
            }
            _deleteOrphans = EditorGUILayout.ToggleLeft("Supprimer les assets qui ne sont plus dans les CSV", _deleteOrphans);
            _resetCurve = EditorGUILayout.ToggleLeft("Réinitialiser la courbe de difficulté depuis difficulte.json (écrase vos points)", _resetCurve);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("1. Prévalider", GUILayout.Height(30))) _report = DesignerDataLoader.Load(new DirectoryDataSource(_dir)).Report.ToText();
                if (GUILayout.Button("2. Importer", GUILayout.Height(30))) _report = DesignerDataImporter.Import(_dir, _deleteOrphans, out _, _resetCurve);
            }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.SelectableLabel(_report, EditorStyles.wordWrappedLabel, GUILayout.ExpandHeight(true), GUILayout.MinHeight(300));
            EditorGUILayout.EndScrollView();
        }
    }

    /// <summary>Au premier lancement (assets vides), importe automatiquement si les données sont valides.</summary>
    [InitializeOnLoad]
    public static class FirstRunSetup
    {
        static FirstRunSetup()
        {
            if (SessionState.GetBool("GardenFight.FirstRunDone", false)) return;
            SessionState.SetBool("GardenFight.FirstRunDone", true);
            EditorApplication.delayCall += () =>
            {
                var set = AssetDatabase.LoadAssetAtPath<GardenFight.Configuration.GameDataSet>(DesignerDataImporter.DatasetPath);
                if (set == null || (!set.IsEmpty && set.curveSeeded)) return;   // vide, ou courbe jamais initialisée (ancienne version)
                var report = DesignerDataImporter.Import(DesignerDataImporter.DefaultDataDir, false, out bool ok);
                Debug.Log("[Garden Fight] Import automatique au premier lancement : " + (ok ? "réussi." : "ÉCHEC, voir donnees/rapport_import.txt"));
                if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
                    Debug.LogWarning("[Garden Fight] TextMeshPro : importez les ressources via Window > TextMeshPro > Import TMP Essential Resources (sinon les textes ne s'affichent pas).");
            };
        }
    }
}
