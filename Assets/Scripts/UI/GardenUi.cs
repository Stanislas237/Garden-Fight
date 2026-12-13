using System;
using System.Collections.Generic;
using System.Text;
using GardenFight.Data;
using GardenFight.Gameplay;
using GardenFight.Gameplay.Defenses;
using GardenFight.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GardenFight.UI
{
    /// <summary>Interface de partie : HUD, sélection des protections, infos, pause, victoire/défaite. Ne connaît que le GameSession (pas de couplage au rendu du monde).</summary>
    public sealed class GardenUi
    {
        private readonly GameSession _session;
        private readonly Action _restart, _menu;
        private readonly List<RectTransform> _blockers = new List<RectTransform>();
        private readonly Dictionary<string, Button> _defenseButtons = new Dictionary<string, Button>();
        private readonly StringBuilder _sb = new StringBuilder();

        private TextMeshProUGUI _seeds, _lives, _wave, _info, _toast, _overlayTitle, _overlayBody;
        private Image _progress;
        private Button _startWave, _speed, _pause;
        private RectTransform _infoPanel, _overlay;
        private Button _resume;
        private int _lastSeeds = -1, _lastLives = -1, _lastWave = -1, _lastCountdown = -2;
        private float _toastLeft;
        private bool _ended;
        public Action<string> OnDefenseSelected;

        private const float ToastSeconds = 2.5f; // VISUAL

        public GardenUi(GameSession session, Action restart, Action menu)
        {
            _session = session; _restart = restart; _menu = menu;
            UiKit.EnsureEventSystem();
            var canvas = UiKit.CreateCanvas("GardenUI", 100).transform;
            BuildTopBar(canvas); BuildBottomBar(canvas); BuildInfoPanel(canvas); BuildOverlay(canvas);
            _toast = UiKit.Label(canvas, "", 30, TextAlignmentOptions.Center, UiKit.Cream, new Vector2(0.25f, 0.17f), new Vector2(0.75f, 0.23f), UiKit.Zero, UiKit.Zero);
            session.World.Events.Subscribe<GameEnded>(OnEnded);
        }

        public bool IsBlocked(Vector2 screenPos)
        {
            foreach (var r in _blockers) if (r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, screenPos, null)) return true;
            return false;
        }

        public void Toast(string text) { _toast.text = text; _toastLeft = ToastSeconds; }

        private void BuildTopBar(Transform canvas)
        {
            var bar = UiKit.Panel(canvas, "TopBar", new Color(UiKit.Deep.r, UiKit.Deep.g, UiKit.Deep.b, 0.92f), new Vector2(0, 1), UiKit.One, new Vector2(0, -80), UiKit.Zero); _blockers.Add(bar);
            _seeds = UiKit.Label(bar, "", 34, TextAlignmentOptions.MidlineLeft, UiKit.Seed, UiKit.Zero, new Vector2(0.2f, 1), new Vector2(24, 0), UiKit.Zero);
            _lives = UiKit.Label(bar, "", 34, TextAlignmentOptions.MidlineLeft, UiKit.Cream, new Vector2(0.2f, 0), new Vector2(0.38f, 1), UiKit.Zero, UiKit.Zero);
            _wave = UiKit.Label(bar, "", 30, TextAlignmentOptions.Center, UiKit.Cream, new Vector2(0.38f, 0.4f), new Vector2(0.7f, 1), UiKit.Zero, UiKit.Zero);
            var back = UiKit.Panel(bar, "ProgressBack", new Color(0, 0, 0, 0.4f), new Vector2(0.38f, 0.1f), new Vector2(0.7f, 0.35f), UiKit.Zero, UiKit.Zero);
            var fill = UiKit.Panel(back, "ProgressFill", UiKit.Seed, UiKit.Zero, UiKit.One, UiKit.Zero, UiKit.Zero);
            _progress = fill.GetComponent<Image>(); _progress.type = Image.Type.Filled; _progress.fillMethod = Image.FillMethod.Horizontal; _progress.fillAmount = 0;
            _speed = UiKit.MakeButton(bar, "x1", UiKit.Sage, CycleSpeed, new Vector2(0.78f, 0.1f), new Vector2(0.88f, 0.9f), UiKit.Zero, UiKit.Zero, 26);
            _pause = UiKit.MakeButton(bar, "Pause", UiKit.Terra, () => SetPause(true), new Vector2(0.89f, 0.1f), new Vector2(0.99f, 0.9f), UiKit.Zero, UiKit.Zero, 26);
        }

        private void BuildBottomBar(Transform canvas)
        {
            var bar = UiKit.Panel(canvas, "BottomBar", new Color(UiKit.Deep.r, UiKit.Deep.g, UiKit.Deep.b, 0.92f), UiKit.Zero, new Vector2(1, 0), UiKit.Zero, new Vector2(0, 150)); _blockers.Add(bar);
            var row = new GameObject("Defenses", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            var rt = (RectTransform)row.transform; rt.SetParent(bar, false); rt.anchorMin = UiKit.Zero; rt.anchorMax = new Vector2(0.82f, 1); rt.offsetMin = new Vector2(12, 10); rt.offsetMax = new Vector2(-12, -10);
            var lay = row.GetComponent<HorizontalLayoutGroup>(); lay.spacing = 10; lay.childForceExpandWidth = true; lay.childForceExpandHeight = true; lay.childControlWidth = true; lay.childControlHeight = true;
            foreach (var def in _session.World.Data.Defenses)
            {
                var id = def.Id;
                var b = UiKit.MakeButton(rt, def.Name + "\n" + def.Cost, UiKit.Cream, () => Select(id), UiKit.Zero, UiKit.One, UiKit.Zero, UiKit.Zero, 20);
                _defenseButtons[id] = b;
            }
            _startWave = UiKit.MakeButton(bar, "Lancer\nla vague", UiKit.Seed, () => { if (!_session.World.TryStartNextWave()) Toast("Attendez la fin de l'apparition en cours."); }, new Vector2(0.83f, 0.06f), new Vector2(0.99f, 0.94f), UiKit.Zero, UiKit.Zero, 24);
        }

        private void BuildInfoPanel(Transform canvas)
        {
            _infoPanel = UiKit.Panel(canvas, "InfoPanel", new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, 0.96f), new Vector2(0, 0.28f), new Vector2(0.2f, 0.9f), new Vector2(6, 0), new Vector2(0, 0)); _blockers.Add(_infoPanel);
            _info = UiKit.Label(_infoPanel, "", 20, TextAlignmentOptions.TopLeft, UiKit.Deep, UiKit.Zero, UiKit.One, new Vector2(14, 130), new Vector2(-14, -14));
            UiKit.MakeButton(_infoPanel, "Fermer", UiKit.Sage, () => _infoPanel.gameObject.SetActive(false), UiKit.Zero, new Vector2(1, 0), new Vector2(14, 8), new Vector2(-14, 56), 22);
            UiKit.MakeButton(_infoPanel, "Vague suivante", UiKit.Seed, ShowNextWave, new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 64), new Vector2(-14, 112), 22);
            _infoPanel.gameObject.SetActive(false);
        }

        private void BuildOverlay(Transform canvas)
        {
            _overlay = UiKit.Panel(canvas, "Overlay", new Color(0, 0, 0, 0.7f), UiKit.Zero, UiKit.One, UiKit.Zero, UiKit.Zero); _blockers.Add(_overlay);
            _overlayTitle = UiKit.Label(_overlay, "", 90, TextAlignmentOptions.Center, UiKit.Seed, new Vector2(0.2f, 0.65f), new Vector2(0.8f, 0.85f), UiKit.Zero, UiKit.Zero);
            _overlayBody = UiKit.Label(_overlay, "", 40, TextAlignmentOptions.Center, UiKit.Cream, new Vector2(0.2f, 0.45f), new Vector2(0.8f, 0.65f), UiKit.Zero, UiKit.Zero);
            _resume = UiKit.MakeButton(_overlay, "Reprendre", UiKit.Sage, () => SetPause(false), new Vector2(0.35f, 0.32f), new Vector2(0.65f, 0.42f), UiKit.Zero, UiKit.Zero);
            UiKit.MakeButton(_overlay, "Rejouer", UiKit.Seed, _restart, new Vector2(0.35f, 0.2f), new Vector2(0.65f, 0.3f), UiKit.Zero, UiKit.Zero);
            UiKit.MakeButton(_overlay, "Menu principal", UiKit.Terra, _menu, new Vector2(0.35f, 0.08f), new Vector2(0.65f, 0.18f), UiKit.Zero, UiKit.Zero);
            _overlay.gameObject.SetActive(false);
        }

        private void Select(string id)
        {
            _session.SelectedDefenseId = _session.SelectedDefenseId == id ? null : id;
            var def = _session.SelectedDefenseId == null ? null : _session.World.Data.GetDefense(id);
            if (def != null) ShowDefense(def);
            OnDefenseSelected?.Invoke(_session.SelectedDefenseId);
        }

        public void ShowDefense(DefenseDefinition d)
        {
            _info.text = "<b>" + d.Name + "</b>  (" + d.Cost + " graines)\n" + d.Description + "\n\nType : " + d.AttackType + "\nDégâts : " + d.Damage + "   Cadence : " + d.FireRate + "/s\nPortée : " + d.Range + " cases" + (d.SplashRadius > 0 ? "\nZone : " + d.SplashRadius : "") + (d.SlowFactor > 0 ? "\nRalentit de " + (int)(d.SlowFactor * 100) + " % pendant " + d.SlowDuration + " s" : "") + "\nCibles : " + (d.HitsGround ? "sol " : "") + (d.HitsAir ? "air" : "") + "\nPriorité : " + d.TargetPriority;
            _infoPanel.gameObject.SetActive(true);
        }

        public void ShowEnemy(EnemyDefinition e)
        {
            _info.text = "<b>" + e.Name + "</b>\n" + e.Description + "\n\nPV : " + e.MaxHp + "   Vitesse : " + e.Speed + "\nArmure : " + (int)(e.Armor * 100) + " %   Récompense : " + e.RewardSeeds + "\nVies perdues si arrivé : " + e.DamageToGoal + "\n" + (e.Movement == Movement.Air ? "Volant" : "Terrestre") + (e.SpawnOnDeathCount > 0 ? "\nLibère " + e.SpawnOnDeathCount + " × " + e.SpawnOnDeathId : "");
            _infoPanel.gameObject.SetActive(true);
        }

        private void ShowNextWave()
        {
            var w = _session.World; var dirs = w.Waves;
            if (dirs.AllStarted) { _info.text = "Toutes les vagues ont été lancées."; return; }
            var wave = w.Data.Waves[dirs.NextWaveIndex]; var m = w.Data.Curve.Evaluate(dirs.NextWaveIndex + 1);
            _sb.Length = 0; _sb.Append("<b>Vague ").Append(dirs.NextWaveIndex + 1).Append(" — ").Append(wave.Label).Append("</b>\n");
            foreach (var g in wave.Groups) { var e = w.Data.GetEnemy(g.EnemyId); _sb.Append("\n• ").Append(Mathf.Max(1, Mathf.RoundToInt(g.Count * m.Count))).Append(" × ").Append(e.Name).Append(" (PV ").Append(Mathf.RoundToInt(e.MaxHp * m.Hp)).Append(")"); }
            _info.text = _sb.ToString();
        }

        private void CycleSpeed()
        {
            float max = _session.World.Data.Settings.MaxGameSpeed;
            _session.Speed = _session.Speed * 2f > max ? 1f : _session.Speed * 2f;
            UiKit.SetText(_speed, "x" + _session.Speed);
        }

        private void SetPause(bool paused)
        {
            if (_ended) return;
            _session.Paused = paused; _overlay.gameObject.SetActive(paused);
            _overlayTitle.text = "Pause"; _overlayBody.text = ""; _resume.gameObject.SetActive(true);
        }

        private void OnEnded(GameEnded e)
        {
            _ended = true; _overlay.gameObject.SetActive(true); _resume.gameObject.SetActive(false);
            var w = _session.World;
            _overlayTitle.text = e.Result == GameResult.Victory ? "Potager sauvé !" : "Le potager est ravagé…";
            _overlayBody.text = "Nuisibles éliminés : " + w.Killed + "\nVies restantes : " + w.Lives + "\nGraines gagnées : " + w.Wallet.TotalEarned;
        }

        /// <summary>Met à jour uniquement ce qui a changé (pas d'allocation de texte à chaque image).</summary>
        public void Refresh(float realDt)
        {
            var w = _session.World;
            if (w.Wallet.Seeds != _lastSeeds) { _lastSeeds = w.Wallet.Seeds; _seeds.text = "Graines : " + _lastSeeds; }
            if (w.Lives != _lastLives) { _lastLives = w.Lives; _lives.text = "Vies : " + _lastLives; }
            int shown = Mathf.Min(w.Waves.NextWaveIndex, w.Waves.LastWaveIndex + 1);
            int cd = Mathf.CeilToInt(w.Waves.SecondsUntilNext);
            if (shown != _lastWave || cd != _lastCountdown)
            {
                _lastWave = shown; _lastCountdown = cd;
                _wave.text = "Vague " + shown + "/" + (w.Waves.LastWaveIndex + 1) + (cd >= 0 && !w.Waves.AllStarted ? "  (suivante dans " + cd + " s)" : "");
            }
            _progress.fillAmount = w.Waves.Progress01;
            _startWave.interactable = w.Waves.CanStartNext && !_ended;
            foreach (var kv in _defenseButtons) kv.Value.image.color = kv.Key == _session.SelectedDefenseId ? UiKit.Seed : (w.Wallet.CanAfford(w.Data.GetDefense(kv.Key).Cost) ? UiKit.Cream : new Color(0.6f, 0.6f, 0.55f));
            if (_toastLeft > 0f) { _toastLeft -= realDt; if (_toastLeft <= 0f) _toast.text = ""; }
        }
    }
}
