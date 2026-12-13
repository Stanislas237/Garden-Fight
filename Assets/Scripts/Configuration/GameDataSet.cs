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
        public CurveInterpolation interpolation;
        public List<DifficultyPoint> curvePoints = new();
        public string terrainId = "", terrainName = "";
        public int terrainWidth, terrainHeight;
        public List<Vector2Int> terrainPath = new();
        public List<Vector2Int> blockedCells = new();
        public List<ScenarioDefinition> scenarios = new();
        public ExternalPolicy external = new();

        public bool IsEmpty => string.IsNullOrEmpty(sourceHash) || enemies.Count == 0;

        /// <summary>Convertit les ScriptableObjects en données pures (copie : le jeu ne modifie jamais les assets).</summary>
        public GameData ToGameData()
        {
            var d = new GameData { ContentHash = sourceHash, Settings = settings.Clone(), External = external.Clone() };
            foreach (var e in enemies) if (e != null) d.Enemies.Add(e.data.Clone());
            foreach (var p in defenses) if (p != null) d.Defenses.Add(p.data.Clone());
            foreach (var w in waves) if (w != null) d.Waves.Add(w.data.Clone());
            foreach (var s in scenarios) d.Scenarios.Add(s.Clone());
            d.Curve.Interpolation = interpolation;
            foreach (var p in curvePoints) d.Curve.Points.Add(new DifficultyPoint { Wave = p.Wave, Hp = p.Hp, Speed = p.Speed, Count = p.Count, Reward = p.Reward });
            d.Terrain = new TerrainDefinition { Id = terrainId, Name = terrainName, Width = terrainWidth, Height = terrainHeight };
            foreach (var c in terrainPath) d.Terrain.Path.Add(new Cell(c.x, c.y));
            foreach (var c in blockedCells) d.Terrain.BlockedCells.Add(new Cell(c.x, c.y));
            d.BuildIndex();
            return d;
        }
    }
}
