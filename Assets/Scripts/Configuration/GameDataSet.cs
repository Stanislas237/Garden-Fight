using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;
using UnityEngine;

namespace GardenFight.Configuration
{
    /// <summary>Ensemble des données de jeu : référence tous les ScriptableObjects et porte réglages, courbe, terrain et scénarios.</summary>
    [CreateAssetMenu(menuName = "Garden Fight/Game Data Set", fileName = "GameDataSet")]
    public sealed class GameDataSet : ScriptableObject
    {
        public string sourceHash = "";
        public string importedUtc = "";
        public List<EnemyDefinitionSO> enemies = new();
        public List<DefenseDefinitionSO> defenses = new();
        public List<WaveDefinitionSO> waves = new();
        public GameSettings settings = new();
        [Header("Courbe de difficulté : axe X = numéro de vague (1 à N) · axe Y = niveau de difficulté (1 = réglage de base, 2 = deux fois plus dur)")]
        [Tooltip("Cliquez sur la courbe pour l'ouvrir et déplacez les points à la souris. Le jeu lit sa hauteur au début de chaque vague. L'import ne l'écrase pas.")]
        public AnimationCurve difficultyCurve = new();
        [Tooltip("De combien chaque caractéristique suit le niveau : multiplicateur = 1 + (niveau - 1) x poids. Vient de donnees/difficulte.json.")]
        public DifficultyWeights difficultyWeights = new();
        [HideInInspector] public bool curveSeeded;
        public string terrainId = "", terrainName = "";
        public int terrainWidth, terrainHeight;
        public List<Vector2Int> terrainPath = new();
        public List<Vector2Int> blockedCells = new();
        public List<ScenarioDefinition> scenarios = new();
        public ExternalPolicy external = new();

        /// <summary>Convertit des clés pures en AnimationCurve Unity (mêmes temps, valeurs et tangentes).</summary>
        public static AnimationCurve ToAnimationCurve(IEnumerable<CurveKey> keys)
        {
            var c = new AnimationCurve();
            foreach (var k in keys) c.AddKey(new Keyframe(k.Time, k.Value, k.InTangent, k.OutTangent));
            return c;
        }

        public void SetCurve(IEnumerable<CurveKey> keys) { difficultyCurve = ToAnimationCurve(keys); curveSeeded = true; }

        public bool IsEmpty => string.IsNullOrEmpty(sourceHash) || enemies.Count == 0;

        /// <summary>Convertit les ScriptableObjects en données pures (copie : le jeu ne modifie jamais les assets).</summary>
        public GameData ToGameData()
        {
            var d = new GameData { ContentHash = sourceHash, Settings = settings.Clone(), External = external.Clone() };
            foreach (var e in enemies) if (e != null) d.Enemies.Add(e.data.Clone());
            foreach (var p in defenses) if (p != null) d.Defenses.Add(p.data.Clone());
            foreach (var w in waves) if (w != null) d.Waves.Add(w.data.Clone());
            foreach (var s in scenarios) d.Scenarios.Add(s.Clone());
            d.Curve.Weights = difficultyWeights.Clone();
            foreach (var k in difficultyCurve.keys) d.Curve.Keys.Add(new CurveKey(k.time, k.value, k.inTangent, k.outTangent));
            d.Terrain = new TerrainDefinition { Id = terrainId, Name = terrainName, Width = terrainWidth, Height = terrainHeight };
            foreach (var c in terrainPath) d.Terrain.Path.Add(new Cell(c.x, c.y));
            foreach (var c in blockedCells) d.Terrain.BlockedCells.Add(new Cell(c.x, c.y));
            d.BuildIndex();
            return d;
        }
    }
}
