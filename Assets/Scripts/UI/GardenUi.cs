using System;
using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GardenFight.UI
{
    /// <summary>
    /// Interface de partie, réplique de la maquette (Canvas 1560 x 720) : barre du haut, fiche à gauche, vague suivante à droite,
    /// plateau de protections en bas, chiffres flottants, pause / victoire / défaite. Ne connaît que le GameSession.
    /// </summary>
    public sealed class GardenUi
    {
        // Géométrie de la maquette (pixels de Canvas)
        private const float SideW = 342f, TopH = 76f, TrayH = 146f, MarginX = 24f;
        private const float ToastSeconds = 2.5f, FloatLife = 0.9f, FloatRise = 46f; // VISUAL
        private const int MaxFloaters = 24, MaxRows = 4;                          // VISUAL

        private readonly GameSession _session;
        private readonly Camera _cam;
        private readonly Action _restart, _menu;
        private readonly List<RectTransform> _blockers = new();
        private readonly Dictionary<string, CardView> _cards = new();
        private readonly float[] _wavePool; private readonly float _maxPool;
        private readonly Transform _root;

        private sealed class CardView { public RectTransform Card; public Image Skin; public TextMeshProUGUI Cost; public Image CostSkin; public Button Btn; public DefenseDefinition Def; public int State = -1; }
        private sealed class Floater { public TextMeshProUGUI T; public Vec2 World; public float Age = -1f; }
        private sealed class WaveRow { public RectTransform Root; public Image Icon; public TextMeshProUGUI Title, Sub; }

        // HUD
        private TextMeshProUGUI _seeds, _lives, _livesMax, _banner, _speedLabel, _goTitle, _goSub, _toast, _ghostLabel, _overlayTitle, _overlayBody;
        private Image[] _pipFill; private Button _go, _speed, _pause, _resume; private Image _goSkin;
        private RectTransform _ghostRect, _toastRect, _overlay, _right, _left, _chipRow, _hintBox;
        private readonly WaveRow[] _rows = new WaveRow[MaxRows];
        private TextMeshProUGUI _waveTitle, _waveSub; private readonly Image[] _dots = new Image[5];
        // Fiche
        private Image _medalIcon; private TextMeshProUGUI _name, _desc, _hint;
        private readonly TextMeshProUGUI[] _statL = new TextMeshProUGUI[3], _statV = new TextMeshProUGUI[3]; private readonly RectTransform[] _statFill = new RectTransform[3];
        private readonly Floater[] _floaters = new Floater[MaxFloaters]; private int _nextFloater;
        private int _lastSeeds = -1, _lastLives = -1, _lastShown = -1, _lastCd = -2, _lastNext = -2, _lastPips = -1; private float _toastLeft; private bool _ended, _goOn = true;
        private readonly int _lastSel = -2;
        public Action<string> OnDefenseSelected;

        public GardenUi(GameSession session, Camera cam, Action restart, Action menu)
        {
            _session = session; _cam = cam; _restart = restart; _menu = menu;
            var w = session.World; int n = w.Data.Waves.Count;
            _wavePool = new float[n];
            for (int i = 0; i < n; i++)
            {
                var m = w.Data.Curve.Evaluate(i + 1);
                foreach (var g in w.Data.Waves[i].Groups) { var e = w.Data.GetEnemy(g.EnemyId); if (e != null) _wavePool[i] += g.Count * m.Count * e.MaxHp * m.Hp; }
                _maxPool = Mathf.Max(_maxPool, _wavePool[i]);
            }
            UiKit.EnsureEventSystem();
            _root = UiKit.CreateCanvas("GardenUI", 100).transform;
            BuildTop(); BuildLeft(); BuildRight(); BuildTray(); BuildGhostLabel(); BuildToast(); BuildOverlay(); BuildFloaters();
            ShowHint();
            w.Events.Subscribe<GameEnded>(OnEnded);
            w.Events.Subscribe<EnemyKilled>(e => Float(e.Enemy.Position, "+" + e.Reward, Pal.Seed, 30f));
            w.Events.Subscribe<DamageDealt>(e => { int a = Mathf.RoundToInt(e.Amount); if (a > 0) Float(e.Position, a.ToString(), Color.white, 24f); });
        }

        /// <summary>Zone écran (pixels, origine en bas à gauche) laissée libre pour le plateau entre les panneaux.</summary>
        public static Rect BoardRegion()
        {
            float s = UiKit.ScreenScale();
            float l = (MarginX + SideW) * s, r = Screen.width - (MarginX + SideW) * s, b = (TrayH + 2f) * s, t = Screen.height - (TopH - 2f) * s;
            return new Rect(l, b, Mathf.Max(1f, r - l), Mathf.Max(1f, t - b));
        }

        public bool IsBlocked(Vector2 screenPos)
        {
            foreach (var r in _blockers) if (r != null && r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, screenPos, null)) return true;
            return false;
        }

        public void Toast(string text) { UiKit.Style(_toast, text, 22, 700, Pal.Cream, TextAlignmentOptions.Center); _toastRect.gameObject.SetActive(true); _toastLeft = ToastSeconds; }

        // ---------------- Construction ----------------
        private RectTransform Block(RectTransform r) { _blockers.Add(r); return r; }

        private void BuildTop()
        {
            var top = UiKit.Rect(_root, "TopBar", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -TopH), Vector2.zero); Block(top);
            var p1 = UiKit.At(top, "Seeds", Corner.TL, MarginX, 18, 150, 54); UiKit.Skin(p1, UiStyle.Pill, 150, 54);
            UiKit.Icon(p1, "i", UiKit.Spr("Icons", "icon_seed"), 50, Corner.TL, 6, 2);
            _seeds = UiKit.TextAt(p1, "0", 30, 700, Pal.Brown, TextAlignmentOptions.MidlineLeft, Corner.TL, 64, 0, 80, 54);
            var p2 = UiKit.At(top, "Lives", Corner.TL, MarginX + 164, 18, 190, 54); UiKit.Skin(p2, UiStyle.Pill, 190, 54);
            UiKit.Icon(p2, "i", UiKit.Spr("Icons", "icon_life"), 50, Corner.TL, 6, 2);
            _lives = UiKit.TextAt(p2, "0", 30, 700, Pal.Brown, TextAlignmentOptions.MidlineLeft, Corner.TL, 64, 0, 56, 54);
            _livesMax = UiKit.TextAt(p2, "/ " + _session.World.Data.Settings.MaxLives, 17, 500, Pal.TextSoft, TextAlignmentOptions.MidlineLeft, Corner.TL, 112, 3, 70, 54);

            var bn = UiKit.At(top, "Banner", Corner.TC, 0, 8, 520, 64);
            UiKit.Icon(bn, "flag", UiKit.Spr("Icons", "icon_wave"), 40, Corner.TL, 52, 0);
            _banner = UiKit.TextAt(bn, "", 26, 700, Pal.Cream, TextAlignmentOptions.MidlineLeft, Corner.TL, 98, 0, 420, 40); UiKit.Shadow(_banner, Pal.Forest);
            int total = _session.World.Waves.TotalWaves; _pipFill = new Image[total];
            var pips = UiKit.At(bn, "Pips", Corner.TL, 0, 46, 520, 16);
            var hl = pips.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 6; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            for (int i = 0; i < total; i++)
            {
                var pr = UiKit.Rect(pips, "Pip", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); UiKit.Skin(pr, UiStyle.Pip, 0, 16);
                var onRt = UiKit.Rect(pr, "On", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var on = onRt.gameObject.AddComponent<Image>(); var spr = UiStyle.Get(UiStyle.PipOn, 0, 16);
                on.sprite = spr.Sprite; on.type = Image.Type.Filled; on.fillMethod = Image.FillMethod.Horizontal; on.fillAmount = 0f; on.raycastTarget = false;
                onRt.offsetMin = new Vector2(-spr.Pad, -spr.Pad); onRt.offsetMax = new Vector2(spr.Pad, spr.Pad);
                _pipFill[i] = on;
            }
            _speed = UiKit.StyledButton(top, "Speed", UiStyle.Round, Corner.TR, MarginX + 74, 14, 60, 60, CycleSpeed);
            UiKit.Icon(_speed.transform, "i", UiKit.Spr("Icons", "icon_speed"), 32, Corner.TL, 4, 14);
            _speedLabel = UiKit.TextAt(_speed.transform, "x1", 17, 700, Pal.Brown, TextAlignmentOptions.Center, Corner.TL, 34, 0, 24, 60);
            _pause = UiKit.StyledButton(top, "Pause", UiStyle.Round, Corner.TR, MarginX, 14, 60, 60, () => SetPause(true));
            UiKit.Icon(_pause.transform, "i", UiKit.Spr("Icons", "icon_pause"), 38, Corner.TL, 11, 11);
        }

        private TextMeshProUGUI Lbl(Transform p, string t, float size, int w, Color c, TextAlignmentOptions a, Corner corner, float x, float y, float width, float h) => UiKit.TextAt(p, t, size, w, c, a, corner, x, y, width, h);

        private void BuildLeft()
        {
            _left = UiKit.At(_root, "Left", Corner.TL, MarginX, TopH, 318, 490); Block(_left); UiKit.Skin(_left, UiStyle.Panel, 318, 490);
            var medal = UiKit.At(_left, "Medal", Corner.TL, 18, 16, 96, 96); UiKit.Skin(medal, UiStyle.Medal, 96, 96);
            _medalIcon = UiKit.Icon(medal, "ic", null, 84, Corner.TL, 6, 6);
            _name = Lbl(_left, "", 27, 700, Pal.Brown, TextAlignmentOptions.MidlineLeft, Corner.TL, 126, 20, 176, 40); _name.enableAutoSizing = true; _name.fontSizeMin = 17; _name.fontSizeMax = 27; _name.overflowMode = TextOverflowModes.Ellipsis;
            _chipRow = UiKit.At(_left, "Chips", Corner.TL, 126, 66, 176, 28);
            _desc = Lbl(_left, "", 17, 400, Pal.TextBody, TextAlignmentOptions.TopLeft, Corner.TL, 18, 122, 282, 66);
            for (int i = 0; i < 3; i++)
            {
                float y = 192 + i * 48;
                _statL[i] = Lbl(_left, "", 17, 400, Pal.TextSoft, TextAlignmentOptions.MidlineLeft, Corner.TL, 18, y, 140, 24);
                _statV[i] = Lbl(_left, "", 17, 700, Pal.Brown, TextAlignmentOptions.MidlineRight, Corner.TL, 160, y, 140, 24);
                var track = UiKit.At(_left, "Track", Corner.TL, 18, y + 26, 282, 14); UiKit.Skin(track, UiStyle.BarTrack, 282, 14);
                var inner = UiKit.Rect(track, "Inner", Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
                var fill = UiKit.Rect(inner, "Fill", Vector2.zero, new Vector2(0.5f, 1), Vector2.zero, Vector2.zero); UiKit.Skin(fill, UiStyle.BarFill, 0, 10);
                _statFill[i] = fill;
            }
            _hintBox = UiKit.At(_left, "Hint", Corner.BL, 18, 16, 282, 56); UiKit.Skin(_hintBox, UiStyle.Hint, 282, 56);
            _hint = UiKit.Text(_hintBox, "", 16, 600, Hex("#3c5a40"), TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(8, 4), new Vector2(-8, -4));
        }

        private static Color Hex(string h) => Pal.Hex(h);

        private void BuildRight()
        {
            _right = UiKit.At(_root, "Right", Corner.TR, MarginX, TopH, 318, 372); Block(_right); UiKit.Skin(_right, UiStyle.Panel, 318, 372);
            UiKit.Icon(_right, "flag", UiKit.Spr("Icons", "icon_wave"), 34, Corner.TL, 16, 12);
            _waveTitle = Lbl(_right, "Prochaine vague", 22, 700, Pal.Brown, TextAlignmentOptions.MidlineLeft, Corner.TL, 56, 12, 250, 34);
            _waveSub = Lbl(_right, "", 16, 400, Pal.TextSoft, TextAlignmentOptions.MidlineLeft, Corner.TL, 18, 48, 282, 24);
            for (int i = 0; i < MaxRows; i++)
            {
                var row = UiKit.At(_right, "Row" + i, Corner.TL, 14, 78 + i * 64, 290, 58); UiKit.Skin(row, UiStyle.Row, 290, 58);
                var wr = new WaveRow
                {
                    Root = row,
                    Icon = UiKit.Icon(row, "ic", null, 48, Corner.TL, 8, 5),
                    Title = Lbl(row, "", 18, 700, Pal.Brown, TextAlignmentOptions.MidlineLeft, Corner.TL, 64, 4, 220, 26),
                    Sub = Lbl(row, "", 14, 400, Pal.TextSoft, TextAlignmentOptions.MidlineLeft, Corner.TL, 64, 30, 220, 22)
                };
                _rows[i] = wr;
            }
            Lbl(_right, "Danger", 15, 400, Pal.Brown, TextAlignmentOptions.MidlineLeft, Corner.BL, 18, 12, 100, 24);
            for (int i = 0; i < 5; i++)
            {
                var d = UiKit.At(_right, "Dot", Corner.BR, 18 + (4 - i) * 20, 17, 14, 14);
                var di = d.gameObject.AddComponent<Image>(); di.sprite = GardenFight.Utilities.SpriteFactory.Circle; di.raycastTarget = false; _dots[i] = di;
            }

            _go = UiKit.StyledButton(_root, "GoButton", UiStyle.Go, Corner.TR, MarginX, TopH + 372 + 14, 318, 100, () => { if (!_session.World.TryStartNextWave()) Toast("Attendez la fin de l'apparition en cours."); });
            Block((RectTransform)_go.transform);
            _goSkin = _go.transform.Find("Skin").GetComponent<Image>();
            UiKit.Icon(_go.transform, "bell", UiKit.Spr("Icons", "icon_start"), 64, Corner.TL, 18, 18);
            _goTitle = Lbl(_go.transform, "Lancer la vague", 28, 700, Pal.Brown, TextAlignmentOptions.MidlineLeft, Corner.TL, 92, 18, 220, 38); _goTitle.enableAutoSizing = true; _goTitle.fontSizeMin = 20; _goTitle.fontSizeMax = 28;
            _goSub = Lbl(_go.transform, "", 15, 400, Hex("#5a4528"), TextAlignmentOptions.MidlineLeft, Corner.TL, 92, 56, 220, 24);
        }

        private void BuildTray()
        {
            var tray = UiKit.Rect(_root, "Tray", Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, TrayH)); Block(tray);
            var sh = UiKit.Rect(tray, "ShadowUp", new Vector2(0, 1), One, Vector2.zero, new Vector2(0, 24)); var shImg = sh.gameObject.AddComponent<Image>(); shImg.sprite = UiStyle.VerticalGradient("#0000", "#00000066"); shImg.raycastTarget = false;
            var bg = UiKit.Rect(tray, "Bg", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); var bgi = bg.gameObject.AddComponent<Image>(); bgi.sprite = UiStyle.VerticalGradient("#2e5240", "#17301f"); bgi.raycastTarget = false;
            var bd = UiKit.Rect(tray, "Border", new Vector2(0, 1), One, new Vector2(0, -5), Vector2.zero); var bdi = bd.gameObject.AddComponent<Image>(); bdi.color = Pal.Brown; bdi.raycastTarget = false;
            var row = UiKit.Rect(tray, "Cards", Vector2.zero, Vector2.one, new Vector2(MarginX, 22), new Vector2(-MarginX, -10));
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 12; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            float cardH = TrayH - 22f - 10f;
            foreach (var def in _session.World.Data.Defenses)
            {
                var d = def; string id = d.Id;
                var slot = UiKit.Rect(row, "Slot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var card = UiKit.Rect(slot, "Card", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var cv = new CardView
                {
                    Card = card,
                    Def = d,
                    Skin = UiKit.Skin(card, UiStyle.Card, 0, cardH)
                };
                var hit = card.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
                cv.Btn = card.gameObject.AddComponent<Button>(); cv.Btn.targetGraphic = cv.Skin; cv.Btn.transition = Selectable.Transition.None; cv.Btn.onClick.AddListener(() => Select(id));
                UiKit.Icon(card, "ic", UiKit.Spr("Defenses", id), 68, Corner.TC, 0, 2);
                var nm = UiKit.Text(card, d.Name, 18, 700, Pal.Brown, TextAlignmentOptions.Center, new Vector2(0, 1), One, new Vector2(4, -90), new Vector2(-4, -70)); nm.enableAutoSizing = true; nm.fontSizeMin = 12; nm.fontSizeMax = 18; nm.overflowMode = TextOverflowModes.Ellipsis;
                UiKit.Text(card, Role(d), 12, 400, Pal.TextSoft, TextAlignmentOptions.Center, new Vector2(0, 1), One, new Vector2(4, -104), new Vector2(-4, -88));
                var cost = UiKit.At(card, "Cost", Corner.BC, 0, -22, 92, 34);
                cv.CostSkin = UiKit.Skin(cost, UiStyle.Cost, 0, 34);
                UiKit.Icon(cost, "s", UiKit.Spr("Icons", "icon_seed"), 30, Corner.TL, 4, 2);
                cv.Cost = UiKit.TextAt(cost, d.Cost.ToString(), 21, 700, Pal.Hex("#fbf3da"), TextAlignmentOptions.MidlineLeft, Corner.TL, 38, 0, 52, 34);
                _cards[id] = cv;
            }
        }
        private static readonly Vector2 One = Vector2.one;

        private static string Role(DefenseDefinition d)
        {
            string layers = d.HitsGround && d.HitsAir ? "" : (d.HitsAir ? " · air" : " · sol");
            return d.AttackType switch
            {
                AttackType.Slow => "Contrôle",
                AttackType.Splash => "Zone" + layers,
                AttackType.Aura => "Aura" + layers,
                _ => d.ArmorPierce > 0f ? "Perce-armure" : (d.HitsAir && !d.HitsGround ? "Anti-air" : (d.HitsAir ? "Polyvalent" : "Tir sol")),
            };
        }

        private void BuildGhostLabel()
        {
            _ghostRect = UiKit.At(_root, "GhostLabel", Corner.BL, 0, 0, 190, 30); UiKit.Skin(_ghostRect, UiStyle.Tag, 190, 30);
            _ghostLabel = UiKit.Text(_ghostRect, "", 15, 600, Pal.Cream, TextAlignmentOptions.Center, Vector2.zero, One, new Vector2(6, 0), new Vector2(-6, 0));
            _ghostRect.gameObject.SetActive(false);
        }

        private void BuildToast()
        {
            _toastRect = UiKit.At(_root, "Toast", Corner.BC, 0, TrayH + 24, 520, 44); UiKit.Skin(_toastRect, UiStyle.Tag, 520, 44);
            _toast = UiKit.Text(_toastRect, "", 22, 700, Pal.Cream, TextAlignmentOptions.Center, Vector2.zero, One, new Vector2(10, 0), new Vector2(-10, 0));
            _toastRect.gameObject.SetActive(false);
        }

        private void BuildOverlay()
        {
            _overlay = UiKit.Rect(_root, "Overlay", Vector2.zero, One, Vector2.zero, Vector2.zero); Block(_overlay);
            var dim = _overlay.gameObject.AddComponent<Image>(); dim.color = new Color(0, 0, 0, 0.7f);
            var panel = UiKit.At(_overlay, "Panel", Corner.TC, 0, 120, 560, 420); UiKit.Skin(panel, UiStyle.Panel, 560, 420);
            _overlayTitle = UiKit.Text(panel, "", 56, 700, Pal.Brown, TextAlignmentOptions.Center, new Vector2(0, 1), One, new Vector2(20, -100), new Vector2(-20, -24));
            _overlayBody = UiKit.Text(panel, "", 24, 500, Pal.TextBody, TextAlignmentOptions.Center, new Vector2(0, 1), One, new Vector2(30, -190), new Vector2(-30, -104));
            _resume = UiKit.StyledButton(panel, "Resume", UiStyle.Go, Corner.BC, 0, 150, 340, 72, () => SetPause(false)); UiKit.TextAt(_resume.transform, "Reprendre", 28, 700, Pal.Brown, TextAlignmentOptions.Center, Corner.TL, 0, 0, 340, 72);
            var again = UiKit.StyledButton(panel, "Again", UiStyle.Pill, Corner.BC, -90, 40, 170, 54, _restart); UiKit.TextAt(again.transform, "Rejouer", 22, 700, Pal.Brown, TextAlignmentOptions.Center, Corner.TL, 0, 0, 170, 54);
            var menu = UiKit.StyledButton(panel, "Menu", UiStyle.Pill, Corner.BC, 90, 40, 170, 54, _menu); UiKit.TextAt(menu.transform, "Menu", 22, 700, Pal.Brown, TextAlignmentOptions.Center, Corner.TL, 0, 0, 170, 54);
            _overlay.gameObject.SetActive(false);
        }

        private void BuildFloaters()
        {
            for (int i = 0; i < MaxFloaters; i++)
            {
                var rt = UiKit.Rect(_root, "Float", new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(120, 40));
                var t = rt.gameObject.AddComponent<TextMeshProUGUI>(); UiKit.Style(t, "", 24, 700, Color.white, TextAlignmentOptions.Center); UiKit.Outline(t, Pal.Brown, 0.28f);
                rt.gameObject.SetActive(false);
                _floaters[i] = new Floater { T = t };
            }
        }

        // ---------------- Actions ----------------
        private void Select(string id)
        {
            _session.SelectedDefenseId = _session.SelectedDefenseId == id ? null : id;
            if (_session.SelectedDefenseId != null) ShowDefense(_session.World.Data.GetDefense(id)); else ShowHint();
            OnDefenseSelected?.Invoke(_session.SelectedDefenseId);
        }

        private void CycleSpeed()
        {
            float max = _session.World.Data.Settings.MaxGameSpeed;
            _session.Speed = _session.Speed * 2f > max ? 1f : _session.Speed * 2f;
            UiKit.Style(_speedLabel, "x" + _session.Speed, 17, 700, Pal.Brown, TextAlignmentOptions.Center);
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
            _overlayTitle.text = e.Result == GameResult.Victory ? "Potager sauvé !" : "Potager ravagé…";
            _overlayBody.text = "Nuisibles éliminés : " + w.Killed + "\nVies restantes : " + w.Lives + "\nGraines gagnées : " + w.Wallet.TotalEarned;
        }

        // ---------------- Fiche de gauche ----------------
        private void ClearChips() { for (int i = _chipRow.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_chipRow.GetChild(i).gameObject); _chipX = 0f; }
        private float _chipX;
        private void Chip(string text, bool gold)
        {
            float w = Mathf.Max(48f, text.Length * 8.4f + 26f);
            var rt = UiKit.At(_chipRow, "Chip", Corner.TL, _chipX, 0, w, 28); UiKit.Skin(rt, gold ? UiStyle.ChipGold : UiStyle.Chip, w, 28);
            UiKit.Text(rt, text, 15, 600, Pal.Forest, TextAlignmentOptions.Center, Vector2.zero, One, Vector2.zero, Vector2.zero);
            _chipX += w + 6f;
        }

        private void SetStat(int i, string label, string value, float frac)
        {
            _statL[i].text = label; _statV[i].text = value;
            _statFill[i].anchorMax = new Vector2(Mathf.Clamp(frac, 0.04f, 1f), 1f);
            _statFill[i].parent.parent.gameObject.SetActive(true); _statL[i].gameObject.SetActive(true); _statV[i].gameObject.SetActive(true);
        }

        public void ShowHint()
        {
            ClearChips(); _name.text = "Protections"; _desc.text = "Choisissez une protection dans la barre du bas pour voir sa fiche. Touchez un nuisible pour connaître ses points faibles.";
            _medalIcon.sprite = UiKit.Spr("Icons", "icon_info"); _medalIcon.color = Color.white;
            for (int i = 0; i < 3; i++) { _statL[i].gameObject.SetActive(false); _statV[i].gameObject.SetActive(false); _statFill[i].parent.parent.gameObject.SetActive(false); }
            _hint.text = "Touchez une case libre pour poser"; 
            var extra = _left.Find("Extra");
            if (extra) extra.gameObject.SetActive(false);
        }

        public void ShowDefense(DefenseDefinition d)
        {
            var data = _session.World.Data; float mDmg = 1f, mRate = 1f, mRange = 1f;
            foreach (var x in data.Defenses) { mDmg = Mathf.Max(mDmg, x.Damage); mRate = Mathf.Max(mRate, x.FireRate); mRange = Mathf.Max(mRange, x.Range); }
            _medalIcon.sprite = UiKit.Spr("Defenses", d.Id); _medalIcon.color = Color.white; _name.text = d.Name; _desc.text = d.Description;
            ClearChips(); Chip(d.AttackType == AttackType.SingleTarget ? (d.MaxTargets > 1 ? d.MaxTargets + " cibles" : "Cible unique") : d.AttackType == AttackType.Splash ? "Zone" : d.AttackType == AttackType.Aura ? "Aura" : "Contrôle", false);
            SetStat(0, "Dégâts", Fmt(d.Damage), d.Damage / mDmg); SetStat(1, "Cadence", Fmt(d.FireRate) + " / s", d.FireRate / mRate); SetStat(2, "Portée", Fmt(d.Range) + " cases", d.Range / mRange);
            _hint.text = d.SlowFactor > 0f ? "Ralentit de " + Mathf.RoundToInt(d.SlowFactor * 100f) + " % pendant " + Fmt(d.SlowDuration) + " s" : "Touchez une case libre pour poser";
            // pastilles sol / air / priorité sous les barres
            var extra = (RectTransform)(_left.Find("Extra") ?? UiKit.At(_left, "Extra", Corner.TL, 18, 338, 282, 28));
            for (int i = extra.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(extra.GetChild(i).gameObject);
            extra.gameObject.SetActive(true); float x0 = 0f;
            void C(string t, bool gold) { float w = Mathf.Max(48f, t.Length * 8.4f + 26f); var rt = UiKit.At(extra, "Chip", Corner.TL, x0, 0, w, 28); UiKit.Skin(rt, gold ? UiStyle.ChipGold : UiStyle.Chip, w, 28); UiKit.Text(rt, t, 15, 600, Pal.Forest, TextAlignmentOptions.Center, Vector2.zero, One, Vector2.zero, Vector2.zero); x0 += w + 6f; }
            if (d.HitsGround) C("Sol", false); if (d.HitsAir) C("Air", false); C("Priorité : " + Priority(d.TargetPriority), true);
        }

        public void ShowEnemy(EnemyDefinition e)
        {
            var data = _session.World.Data; float mHp = 1f, mSp = 1f;
            foreach (var x in data.Enemies) { mHp = Mathf.Max(mHp, x.MaxHp); mSp = Mathf.Max(mSp, x.Speed); }
            _medalIcon.sprite = UiKit.Spr("Enemies", e.Id); _medalIcon.color = Color.white; _name.text = e.Name; _desc.text = e.Description;
            ClearChips(); Chip(e.Movement == Movement.Air ? "Volant" : "Au sol", false);
            SetStat(0, "Points de vie", Fmt(e.MaxHp), e.MaxHp / mHp); SetStat(1, "Vitesse", Fmt(e.Speed) + " c/s", e.Speed / mSp); SetStat(2, "Armure", Mathf.RoundToInt(e.Armor * 100f) + " %", e.Armor);
            var extra = _left.Find("Extra");
            if (extra) extra.gameObject.SetActive(false);
            _hint.text = "Récompense : " + e.RewardSeeds + " graines · " + e.DamageToGoal + " vie(s) si arrivé" + (e.SpawnOnDeathCount > 0 ? "\nLibère " + e.SpawnOnDeathCount + " × " + e.SpawnOnDeathId : "");
        }

        private static string Fmt(float v) => v.ToString(Mathf.Abs(v - Mathf.Round(v)) < 0.05f ? "0" : "0.#", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
        private static string Priority(TargetPriority p)  => p switch
        {
            TargetPriority.First => "premier",
            TargetPriority.Last => "dernier",
            TargetPriority.Strongest => "plus fort",
            TargetPriority.Weakest => "plus faible",
            _ => "plus proche",
        };

        // ---------------- Vague suivante ----------------
        private void RefreshNextWave()
        {
            var w = _session.World; var wd = w.Waves;
            if (wd.AllStarted) { _waveSub.text = "Toutes les vagues sont lancées"; foreach (var r in _rows) r.Root.gameObject.SetActive(false); SetDanger(0); return; }
            int idx = wd.NextWaveIndex; var wave = w.Data.Waves[idx]; var m = w.Data.Curve.Evaluate(idx + 1);
            _waveSub.text = (idx + 1) + " · " + wave.Label + " · ×" + w.Data.Curve.Level(idx + 1).ToString("0.0#", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
            var merged = new List<KeyValuePair<EnemyDefinition, int>>();
            foreach (var g in wave.Groups) { var e = w.Data.GetEnemy(g.EnemyId); int c = Mathf.Max(1, Mathf.RoundToInt(g.Count * m.Count)); int k = merged.FindIndex(p => p.Key == e); if (k >= 0) merged[k] = new KeyValuePair<EnemyDefinition, int>(e, merged[k].Value + c); else merged.Add(new KeyValuePair<EnemyDefinition, int>(e, c)); }
            for (int i = 0; i < MaxRows; i++)
            {
                var row = _rows[i]; row.Root.gameObject.SetActive(i < merged.Count);
                if (i >= merged.Count) continue;
                var e = merged[i].Key; row.Icon.sprite = UiKit.Spr("Enemies", e.Id); row.Icon.color = Color.white;
                row.Title.text = merged[i].Value + " × " + e.Name;
                row.Sub.text = "PV " + Mathf.RoundToInt(e.MaxHp * m.Hp) + " · " + (e.Movement == Movement.Air ? "Air" : "Sol") + (e.SpawnOnDeathCount > 0 ? " · libère " + e.SpawnOnDeathCount : "");
            }
            int dots = _maxPool > 0f ? Mathf.Clamp(Mathf.CeilToInt(5f * _wavePool[idx] / _maxPool), 1, 5) : 1;
            SetDanger(dots);
        }

        private void SetDanger(int dots) { for (int i = 0; i < 5; i++) _dots[i].color = i < dots ? Pal.Danger : new Color(Pal.Brown.r, Pal.Brown.g, Pal.Brown.b, 0.28f); }

        // ---------------- Flottants & étiquette ----------------
        private void Float(Vec2 pos, string text, Color color, float size)
        {
            var f = _floaters[_nextFloater]; _nextFloater = (_nextFloater + 1) % MaxFloaters;
            f.World = pos; f.Age = 0f; f.T.text = text; f.T.fontSize = size; f.T.color = color; f.T.gameObject.SetActive(true);
        }

        /// <summary>Étiquette « Poser ici » au-dessus de la case fantôme (null = masquée).</summary>
        public void SetGhostLabel(Vec2? world, string text, bool ok)
        {
            if (!world.HasValue) { _ghostRect.gameObject.SetActive(false); return; }
            _ghostRect.gameObject.SetActive(true); _ghostLabel.text = text; _ghostRect.GetComponentInChildren<Image>().color = ok ? Color.white : new Color(1f, 0.6f, 0.55f);
            var sp = _cam.WorldToScreenPoint(new Vector3(world.Value.X, world.Value.Y, 0f));
            _ghostRect.position = new Vector3(sp.x - 95f * UiKit.ScreenScale(), sp.y, 0f);
        }

        public void Refresh(float realDt)
        {
            var w = _session.World; var wd = w.Waves;
            if (w.Wallet.Seeds != _lastSeeds) { _lastSeeds = w.Wallet.Seeds; _seeds.text = _lastSeeds.ToString(); }
            if (w.Lives != _lastLives) { _lastLives = w.Lives; _lives.text = _lastLives.ToString(); }
            int shown = Mathf.Min(wd.NextWaveIndex + 1 - wd.FirstWaveIndex, wd.TotalWaves); int cd = Mathf.CeilToInt(wd.SecondsUntilNext);
            if (shown != _lastShown) { _lastShown = shown; var label = wd.NextWaveIndex > 0 ? w.Data.Waves[Mathf.Min(wd.NextWaveIndex, w.Data.Waves.Count) - 1].Label : "Préparez-vous"; _banner.text = "VAGUE " + Mathf.Max(0, wd.NextWaveIndex - wd.FirstWaveIndex) + " / " + wd.TotalWaves + "<size=18><color=#cfe3b8>   · " + label + "</color></size>"; }
            if (wd.NextWaveIndex != _lastNext) { _lastNext = wd.NextWaveIndex; RefreshNextWave(); }
            if (cd != _lastCd || wd.CanStartNext != (_lastPips == 1)) { _lastCd = cd; _lastPips = wd.CanStartNext ? 1 : 0; _goSub.text = wd.AllStarted ? "Dernière vague en cours" : (cd >= 0 ? "ou attendre " + cd + " s" : (wd.CanStartNext ? "Prêt quand vous l'êtes" : "Apparition en cours…")); }
            bool canGo = wd.CanStartNext && !_ended;
            _go.interactable = canGo;
            if (canGo != _goOn) { _goOn = canGo; _goSkin.sprite = UiStyle.Get(canGo ? UiStyle.Go : UiStyle.GoOff, 318, 100).Sprite; }
            float prog = wd.Progress01 * wd.TotalWaves;
            for (int i = 0; i < _pipFill.Length; i++) _pipFill[i].fillAmount = Mathf.Clamp01(prog - i);
            foreach (var kv in _cards)
            {
                var cv = kv.Value; bool aff = w.Wallet.CanAfford(cv.Def.Cost), sel = kv.Key == _session.SelectedDefenseId;
                int st = sel ? 2 : (aff ? 0 : 1);
                if (st == cv.State) continue;
                cv.State = st;
                cv.Skin.sprite = UiStyle.Get(sel ? UiStyle.CardSel : UiStyle.Card, 0, TrayH - 32f).Sprite;
                cv.Skin.color = aff || sel ? Color.white : new Color(0.65f, 0.65f, 0.62f, 0.85f);
                cv.CostSkin.sprite = UiStyle.Get(aff ? UiStyle.Cost : UiStyle.CostOff, 0, 34).Sprite;
                cv.Card.offsetMin = new Vector2(0, sel ? 12 : 0); cv.Card.offsetMax = new Vector2(0, sel ? 12 : 0);
            }
            if (_toastLeft > 0f) { _toastLeft -= realDt; if (_toastLeft <= 0f) _toastRect.gameObject.SetActive(false); }
            float s = UiKit.ScreenScale();
            foreach (var f in _floaters)
            {
                if (f.Age < 0f) continue;
                f.Age += realDt;
                if (f.Age >= FloatLife) { f.Age = -1f; f.T.gameObject.SetActive(false); continue; }
                var sp = _cam.WorldToScreenPoint(new Vector3(f.World.X, f.World.Y, 0f));
                f.T.rectTransform.position = new Vector3(sp.x, sp.y + FloatRise * s * (f.Age / FloatLife) + 24f * s, 0f);
                var c = f.T.color; c.a = f.Age < FloatLife * 0.6f ? 1f : 1f - (f.Age - FloatLife * 0.6f) / (FloatLife * 0.4f); f.T.color = c;
            }
        }
    }
}
