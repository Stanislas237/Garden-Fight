using System;
using System.IO;
using GardenFight.Configuration;
using GardenFight.Core;
using GardenFight.Gameplay;
using GardenFight.Telemetry;
using GardenFight.UI;
using GardenFight.Utilities;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GardenFight.Runtime
{
    /// <summary>Point d'entrée de la scène Garden : assemble données, monde de jeu, vues, interface, télémétrie.</summary>
    public sealed class GardenBootstrap : MonoBehaviour
    {
        [SerializeField] private GameDataSet dataSet;

        private const float ViewPadding = 0.6f; // VISUAL: marge horizontale autour du terrain (cases)
        private const float TopFrac = 0.09f, BottomFrac = 0.16f, VMargin = 0.02f; // VISUAL: fractions d'écran réservées au HUD
        private const float SideBand = 3f; // VISUAL: cases réservées à gauche pour le panneau d'infos

        private RuntimeDataService _data;
        private BattleWorld _world;
        private GameSession _session;
        private BoardView _board;
        private GardenUi _ui;
        private Camera _cam;
        private TelemetryRecorder _telemetry;
        private string _fatal;
        private int _seed;

        private void Start()
        {
            _data = new RuntimeDataService(dataSet);
            if (!_data.InitialLoad(out _fatal)) { Debug.LogError(_fatal); return; }
            SetupCamera(_data.Data.Terrain.Width, _data.Data.Terrain.Height);
            _seed = Environment.TickCount;
            _world = new BattleWorld(_data.Data, new BattleOptions { Seed = _seed });
            _session = new GameSession(_world);
            _board = new BoardView(new GameObject("Board").transform, _world);
            _ui = new GardenUi(_session, () => SceneManager.LoadScene("Garden"), () => SceneManager.LoadScene("MainMenu"));
            _ui.OnDefenseSelected = id => _board.ShowRange(id == null ? null : _data.Data.GetDefense(id), new Vec2(-100, -100));
            if (_data.Data.Settings.TelemetryEnabled)
            {
                _telemetry = new TelemetryRecorder(_world, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + (_seed & 0xFFFF).ToString("x4"));
                _world.Events.Subscribe<GameEnded>(WriteTelemetry);
            }
        }

        private void SetupCamera(int w, int h)
        {
            _cam = Camera.main;
            if (_cam == null) { var go = new GameObject("Main Camera") { tag = "MainCamera" }; _cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            _cam.orthographic = true; _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = UiKit.Deep;
            float aspect = Mathf.Max(0.1f, (float)Screen.width / Screen.height);
            float needH = h * 0.5f / (1f - TopFrac - BottomFrac - VMargin), needW = (w + SideBand + ViewPadding) * 0.5f / aspect;
            float size = Mathf.Max(needH, needW);
            _cam.orthographicSize = size;
            _cam.transform.position = new Vector3((w - SideBand) * 0.5f, h * 0.5f - (BottomFrac - TopFrac) * size, -10f);
        }

        private void Update()
        {
            if (_world == null) return;
            if (PointerInput.ReloadKeyPressed()) _ui.Toast(_data.Reload());
            if (PointerInput.Pressed(out var pos) && !_ui.IsBlocked(pos)) HandleTap(_cam.ScreenToWorldPoint(pos));
            _session.Update(Time.unscaledDeltaTime);
            _board.Sync(Time.unscaledDeltaTime);
            _ui.Refresh(Time.unscaledDeltaTime);
        }

        private void HandleTap(Vector3 world)
        {
            var wp = new Vec2(world.x, world.y);
            foreach (var e in _world.Enemies)
                if (Vec2.SqrDistance(e.Position, wp) <= e.Def.Size * e.Def.Size) { _ui.ShowEnemy(e.Def); return; }
            var cell = new Cell(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
            foreach (var d in _world.Defenses)
                if (d.Cell.Equals(cell)) { _ui.ShowDefense(d.Def); _board.ShowRange(d.Def, d.Position); return; }
            if (_session.SelectedDefenseId == null) return;
            var res = _world.TryPlaceDefense(_session.SelectedDefenseId, cell);
            if (res != Gameplay.Defenses.PlacementResult.Ok) _ui.Toast(Describe(res));
        }

        private static string Describe(Gameplay.Defenses.PlacementResult r)
        {
            switch (r)
            {
                case Gameplay.Defenses.PlacementResult.NotEnoughSeeds: return "Pas assez de graines.";
                case Gameplay.Defenses.PlacementResult.NotBuildable: return "Case non constructible.";
                case Gameplay.Defenses.PlacementResult.Occupied: return "Case déjà occupée.";
                default: return "Placement impossible.";
            }
        }

        private void WriteTelemetry(GameEnded _)
        {
            try { TelemetryCsv.Append(Path.Combine(ExternalPaths.TelemetryDir, "telemetrie_" + DateTime.Now.ToString("yyyyMMdd") + ".csv"), _telemetry.Rows, _data.Data.Settings.TelemetryDecimalSeparator); }
            catch (Exception e) { Debug.LogWarning("Télémétrie non écrite : " + e.Message); }
        }

        private void OnGUI()
        {
            if (_fatal != null) GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height - 40), "Garden Fight : données invalides ou absentes.\n\n" + _fatal);
        }
    }
}
