using System;
using System.IO;
using GardenFight.Configuration;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Gameplay;
using GardenFight.Gameplay.Defenses;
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

        private RuntimeDataService _data;
        private BattleWorld _world;
        private GameSession _session;
        private BoardView _board;
        private GardenUi _ui;
        private Camera _cam;
        private TelemetryRecorder _telemetry;
        private string _fatal;
        private int _seed;
        private string _gameId;
        private Cell? _ghostCell;
        private int _screenW, _screenH;

        private void Start()
        {
            _data = new RuntimeDataService(dataSet);
            if (!_data.InitialLoad(out _fatal)) { Debug.LogError(_fatal); return; }
            _cam = Camera.main;
            if (_cam == null) { var go = new GameObject("Main Camera") { tag = "MainCamera" }; _cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); }
            _cam.orthographic = true; _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = Pal.Forest;
            _seed = Environment.TickCount;
            _gameId = DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + (_seed & 0xFFFF).ToString("x4");
            _world = new BattleWorld(_data.Data, new BattleOptions { Seed = _seed });
            _session = new GameSession(_world);
            _board = new BoardView(new GameObject("Board").transform, _world);
            _ui = new GardenUi(_session, _cam, () => SceneManager.LoadScene("Garden"), () => SceneManager.LoadScene("MainMenu"));
            _ui.OnDefenseSelected = id => { ClearGhost(); };
            if (_data.LastOutcome != null && _data.LastOutcome.Status == ConfigStatus.ExternalRejected) _ui.Toast("Configuration externe refusée : valeurs du build utilisées (voir journal_configuration.log)");
            _world.Events.Subscribe<WaveStarted>(e =>
            {
                var m = _data.Data.Curve.Evaluate(e.WaveIndex + 1);   // ce que la courbe de difficulté donne à cet instant
                string msg = "Vague " + (e.WaveIndex + 1) + " · difficulté ×" + e.Level.ToString("0.00") + " (PV ×" + m.Hp.ToString("0.00") + ", effectifs ×" + m.Count.ToString("0.00") + ")";
                Debug.Log("[Difficulté] " + msg + " · vitesse ×" + m.Speed.ToString("0.00") + " · graines ×" + m.Reward.ToString("0.00"));
                _ui.Toast(msg);
                var run = _world.Waves.RunFor(e.WaveIndex); float totalHp = 0f; int planned = run != null ? run.Events.Count : 0;
                if (run != null) foreach (var ev in run.Events) totalHp += ev.Def.MaxHp * run.Multipliers.Hp;
                try { DifficultyLog.Append(Path.Combine(ExternalPaths.TelemetryDir, "difficulte_observee.csv"), DifficultyLog.Row(DateTime.Now, _gameId, e.WaveIndex + 1, e.Level, m.Hp, m.Speed, m.Count, m.Reward, planned, totalHp)); }
                catch (Exception ex) { Debug.LogWarning("Journal de difficulté non écrit : " + ex.Message); }
            });
            if (_data.Data.Settings.TelemetryEnabled)
            {
                _telemetry = new TelemetryRecorder(_world, _gameId);
                _world.Events.Subscribe<GameEnded>(WriteTelemetry);
            }
            LayoutBoard();
        }

        private void LayoutBoard() { _screenW = Screen.width; _screenH = Screen.height; _board.Layout(_cam, GardenUi.BoardRegion()); }

        private void Update()
        {
            if (_world == null) return;
            if (Screen.width != _screenW || Screen.height != _screenH) LayoutBoard();
            if (PointerInput.ReloadKeyPressed()) _ui.Toast(_data.Reload());
            if (PointerInput.Pressed(out var pos) && !_ui.IsBlocked(pos)) HandleTap(_cam.ScreenToWorldPoint(pos));
            _session.Update(Time.unscaledDeltaTime);
            UpdateGhost();
            _board.Sync(Time.unscaledDeltaTime);
            _ui.Refresh(Time.unscaledDeltaTime);
        }

        private void ClearGhost() { _ghostCell = null; if (_board != null) _board.HideGhost(); if (_ui != null) _ui.SetGhostLabel(null, "", true); }

        private void UpdateGhost()
        {
            if (!_ghostCell.HasValue || _session.SelectedDefenseId == null) return;
            var def = _data.Data.GetDefense(_session.SelectedDefenseId);
            bool ok = _world.Wallet.CanAfford(def.Cost);
            _board.ShowGhost(def, _ghostCell.Value, ok);
            var c = _ghostCell.Value;
            _ui.SetGhostLabel(new Vec2(c.X + 0.5f, c.Y + 1.15f), ok ? "Poser ici · " + def.Cost : "Graines insuffisantes", ok);
        }

        /// <summary>Pose en deux touches : un premier toucher place le fantôme, un second sur la même case confirme (évite les erreurs au doigt).</summary>
        private void HandleTap(Vector3 world)
        {
            var wp = new Vec2(world.x, world.y);
            foreach (var e in _world.Enemies)
                if (Vec2.SqrDistance(e.Position, wp) <= e.Def.Size * e.Def.Size) { _ui.ShowEnemy(e.Def); return; }
            var cell = new Cell(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));
            foreach (var d in _world.Defenses)
                if (d.Cell.Equals(cell)) { ClearGhost(); _ui.ShowDefense(d.Def); _board.ShowRange(d.Def, d.Position); return; }
            if (_session.SelectedDefenseId == null) return;
            if (_ghostCell.HasValue && _ghostCell.Value.Equals(cell))
            {
                var res = _world.TryPlaceDefense(_session.SelectedDefenseId, cell);
                if (res == PlacementResult.Ok) ClearGhost(); else _ui.Toast(Describe(res));
                return;
            }
            if (!_world.Grid.IsInside(cell) || !_world.Grid.IsBuildable(cell)) { _ui.Toast("Case non constructible."); return; }
            if (_world.Grid.IsOccupied(cell)) { _ui.Toast("Case déjà occupée."); return; }
            _ghostCell = cell;
        }

        private static string Describe(PlacementResult r)
        {
            switch (r)
            {
                case PlacementResult.NotEnoughSeeds: return "Pas assez de graines.";
                case PlacementResult.NotBuildable: return "Case non constructible.";
                case PlacementResult.Occupied: return "Case déjà occupée.";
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
