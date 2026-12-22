using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Gameplay;
using GardenFight.Gameplay.Defenses;
using GardenFight.Gameplay.Enemies;
using GardenFight.UI;
using GardenFight.Utilities;
using UnityEngine;

namespace GardenFight.Runtime
{
    /// <summary>
    /// Représentation visuelle du monde. Lit l'état du BattleWorld, ne le modifie jamais.
    /// Sprites finaux (Resources/Sprites/{Terrain,Enemies,Defenses,Anim}) avec repli sur des formes provisoires.
    /// Les animations avancent avec le temps SIMULÉ : pause et vitesse de jeu s'appliquent automatiquement.
    /// </summary>
    public sealed class BoardView
    {
        // VISUAL : constantes d'affichage, sans effet sur le gameplay.
        private const float SpriteFill = 0.84f;               // part de la case occupée par l'objet dans les sprites (script de découpe : 84 %)
        private const float TracerSeconds = 0.08f, FlashSeconds = 0.15f, BarWidth = 0.8f, BarHeight = 0.1f, BarOffset = 0.12f;
        private const float WalkFps = 8f, FireFps = 10f, TurnDegPerSecond = 720f;
        private const float DeathSeconds = 0.6f, DeathFall = 0.3f, DeathEndScale = 0.7f;
        private const float TurnDefenseDegPerSecond = 540f, MaxTiltDeg = 35f, FlipDeadZone = 0.05f; // VISUAL : orientation des protections
        private const bool IdleIsFirstFrame = true;           // le repos = cadre 1 de l'animation de tir (même dessin que les cadres suivants)
        private const float EnemyTiltMax = 90f;                // FlipTilt des ennemis : miroir selon le côté + rotation résiduelle (jusqu'à 90° pour les segments verticaux)
        private const float ProjCells = 0.5f, ProjArc = 0.7f, ProjSpinDegPerSecond = 540f;   // VISUAL : projectiles
        private const float PhaseStep = 0.37f;                // décale la marche de chaque nuisible
        private const float FramePad = 0.6f, FramePx = 70f, FrameBorder = 5f, MaskPxPerCell = 32f, GhostAlpha = 0.62f; // VISUAL : maquette (1 case = 70 px)
        private static readonly Color Grass = new(0.60f, 0.72f, 0.55f), Grass2 = new(0.55f, 0.68f, 0.50f), Soil = new(0.76f, 0.45f, 0.32f), Rock = new(0.35f, 0.42f, 0.33f);

        private sealed class EnemyView
        {
            public GameObject Go; public SpriteRenderer Body, Bg, Fill;
            public int Stamp; public float Half; public bool Final; public Color Base;
            public Sprite[] Walk; public float AnimT; public float Rot; public bool FacingRight = true; public SpriteRenderer Shadow, SlowRing;
        }
        private sealed class ProjView { public GameObject Go; public SpriteRenderer Sr; public int Stamp; public float Spin; public bool Teardrop; }
        private readonly Dictionary<int, ProjView> _projs = new Dictionary<int, ProjView>();
        private readonly Stack<ProjView> _projPool = new Stack<ProjView>();
        private readonly List<int> _projStale = new List<int>();
        private sealed class Fx { public GameObject Go; public SpriteRenderer Sr; public float Left; }
        private sealed class Ghost { public GameObject Go; public SpriteRenderer Sr; public float T; public Vector3 Pos; public float Scale; }
        private sealed class DefenseView { public SpriteRenderer Sr; public Sprite Idle; public Sprite[] Fire; public float T = -1f; public DefenseInstance Inst; public float AimX, AimY, Rot; public bool HasAim, FacesRight = true; }

        private readonly Transform _root;
        private readonly BattleWorld _world;
        private readonly Dictionary<int, EnemyView> _enemies = new();
        private readonly List<int> _stale = new();
        private readonly Stack<EnemyView> _enemyPool = new();
        private readonly List<Fx> _fx = new();
        private readonly Stack<Fx> _fxPool = new();
        private readonly List<Ghost> _ghosts = new();
        private readonly Stack<Ghost> _ghostPool = new();
        private readonly List<DefenseView> _defenses = new();
        private readonly SpriteRenderer _rangeRing, _ghost, _cellHl;
        private SpriteRenderer _backdrop;
        private readonly Sprite _tracer = UiStyle.Tracer();
        private double _lastTime;
        private int _stamp;

        public BoardView(Transform root, BattleWorld world)
        {
            _root = root; _world = world; _lastTime = world.Time;
            BuildFrame();
            BuildTiles();
            _rangeRing = NewSprite("range", UiStyle.RangeRing(), Color.white, 50, root); _rangeRing.gameObject.SetActive(false);
            _ghost = NewSprite("ghost", SpriteFactory.Square, new Color(1, 1, 1, GhostAlpha), 11, root); _ghost.gameObject.SetActive(false);
            var hl = UiStyle.Get(UiStyle.CellOk, 0, 0, FramePx);
            _cellHl = NewSprite("cell", hl.Sprite, Color.white, 3, root); _cellHl.drawMode = SpriteDrawMode.Sliced; _cellHl.size = Vector2.one * (1f + 2f * hl.Pad / FramePx); _cellHl.gameObject.SetActive(false);
            world.Events.Subscribe<DefensePlaced>(e => AddDefense(e.Defense));
            world.Events.Subscribe<DefenseFired>(OnFired);
            world.Events.Subscribe<ProjectileLanded>(OnLanded);
            world.Events.Subscribe<EnemyKilled>(OnKilled);
        }

        private SpriteRenderer NewSprite(string name, Sprite sprite, Color color, int order, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.color = color; sr.sortingOrder = order;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;   // clip aux coins arrondis du plateau (overflow: hidden)
            return sr;
        }

        // ---------------- Fond, cadre, masque ----------------

        private void BuildFrame()
        {
            var t = _world.Data.Terrain; float w = t.Width, h = t.Height; var center = new Vector3(w * 0.5f, h * 0.5f, 0f);
            var bg = new GameObject("Backdrop"); bg.transform.SetParent(_root, false);
            _backdrop = bg.AddComponent<SpriteRenderer>(); _backdrop.sprite = UiStyle.Backdrop(); _backdrop.sortingOrder = -100;
            var frame = UiStyle.Get(UiStyle.BoardFrame, 0, 0, FramePx);
            var fgo = new GameObject("Frame"); fgo.transform.SetParent(_root, false); fgo.transform.position = center;
            var fr = fgo.AddComponent<SpriteRenderer>(); fr.sprite = frame.Sprite; fr.drawMode = SpriteDrawMode.Sliced; fr.sortingOrder = 60;
            float e = 2f * (FrameBorder + frame.Pad) / FramePx; fr.size = new Vector2(w + e, h + e);
            var mgo = new GameObject("BoardMask"); mgo.transform.SetParent(_root, false); mgo.transform.position = center;
            mgo.AddComponent<SpriteMask>().sprite = RoundedMask(t.Width, t.Height, 13f / FramePx);
        }

        private static Sprite RoundedMask(int cw, int ch, float radiusCells)
        {
            int tw = Mathf.RoundToInt(cw * MaskPxPerCell), th = Mathf.RoundToInt(ch * MaskPxPerCell); float r = radiusCells * MaskPxPerCell;
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[tw * th];
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - tw * 0.5f) - (tw * 0.5f - r), qy = Mathf.Abs(y + 0.5f - th * 0.5f) - (th * 0.5f - r);
                    float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    px[y * tw + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), MaskPxPerCell);
        }

        /// <summary>Cadre la caméra pour que le plateau occupe la zone laissée libre entre les panneaux (pixels écran).</summary>
        public void Layout(Camera cam, Rect region)
        {
            var t = _world.Data.Terrain;
            float cellPx = Mathf.Min(region.width / (t.Width + FramePad), region.height / (t.Height + FramePad));
            cam.orthographic = true; cam.orthographicSize = Screen.height / (2f * cellPx);
            var pos = new Vector3(t.Width * 0.5f - (region.center.x - Screen.width * 0.5f) / cellPx, t.Height * 0.5f - (region.center.y - Screen.height * 0.5f) / cellPx, -10f);
            cam.transform.position = pos;
            float vh = cam.orthographicSize * 2f, vw = vh * cam.aspect;
            _backdrop.transform.position = new Vector3(pos.x, pos.y, 5f);
            _backdrop.transform.localScale = new Vector3(vw / 256f, vh / 144f, 1f);   // le sprite de fond fait 256 x 144 unités (PPU 1)
        }

        // ---------------- Case fantôme (pose en deux touches) ----------------

        public void ShowGhost(DefenseDefinition def, Cell cell, bool affordable)
        {
            var idle = SpriteFactory.Final("Defenses", def.Id);
            var pos = new Vector3(cell.X + 0.5f, cell.Y + 0.5f, 0f);
            _ghost.gameObject.SetActive(true); _ghost.sprite = idle != null ? idle : SpriteFactory.Square;
            _ghost.color = idle != null ? new Color(1, 1, 1, GhostAlpha) : new Color(ColorUtil.Parse(def.ColorHex, Color.white).r, ColorUtil.Parse(def.ColorHex, Color.white).g, ColorUtil.Parse(def.ColorHex, Color.white).b, GhostAlpha);
            _ghost.transform.position = pos; _ghost.transform.localScale = Vector3.one * (VisualCells(def.Size, idle != null) / _ghost.sprite.bounds.size.x);
            var hl = UiStyle.Get(affordable ? UiStyle.CellOk : UiStyle.CellBad, 0, 0, FramePx);
            _cellHl.sprite = hl.Sprite; _cellHl.gameObject.SetActive(true); _cellHl.transform.position = pos;
            ShowRange(def, new Vec2(pos.x, pos.y));
        }

        public void HideGhost() { _ghost.gameObject.SetActive(false); _cellHl.gameObject.SetActive(false); _rangeRing.gameObject.SetActive(false); }

        /// <summary>Crée un sprite ajusté à <paramref name="cells"/> cases, quel que soit le PPU importé. Sprite final : non teinté ; sinon forme provisoire teintée.</summary>
        private SpriteRenderer NewFit(string name, Sprite final, Sprite placeholder, Color tint, float cells, bool isObject, int order, Transform parent)
        {
            var sr = NewSprite(name, final != null ? final : placeholder, final != null ? Color.white : tint, order, parent);
            sr.transform.localScale = Vector3.one * (VisualCells(cells, final != null && isObject) / sr.sprite.bounds.size.x);
            return sr;
        }

        private static float VisualCells(float cells, bool isFinalObject) => isFinalObject ? cells / SpriteFill : cells;

        // ---------------- Terrain ----------------

        private void BuildTiles()
        {
            var t = _world.Data.Terrain;
            var grass = SpriteFactory.Final("Terrain", "tile_grass"); var soil = SpriteFactory.Final("Terrain", "tile_soil");
            var straight = SpriteFactory.Final("Terrain", "path_straight"); var corner = SpriteFactory.Final("Terrain", "path_corner");
            for (int y = 0; y < t.Height; y++)
                for (int x = 0; x < t.Width; x++)
                {
                    var c = new Cell(x, y);
                    bool onPath = _world.Path.Cells.Contains(c);
                    Sprite pathSprite = null; float rot = 0f;
                    if (onPath) pathSprite = PathTile(c, straight, corner, soil, out rot);
                    var sr = NewFit("tile", onPath ? pathSprite : grass, SpriteFactory.Square, onPath ? Soil : ((x + y) % 2 == 0 ? Grass : Grass2), 1f, false, 0, _root);
                    sr.transform.SetPositionAndRotation(new Vector3(x + 0.5f, y + 0.5f, 0), Quaternion.Euler(0, 0, rot));
                }
            var rock = SpriteFactory.Final("Terrain", "rock");
            foreach (var b in t.BlockedCells)
            {
                var sr = NewFit("rock", rock, SpriteFactory.Circle, Rock, 0.8f, true, 1, _root);
                sr.transform.position = new Vector3(b.X + 0.5f, b.Y + 0.5f, 0);
            }
            Marker(t.Path[0], SpriteFactory.Final("Terrain", "spawn"), new Color(0.3f, 0.1f, 0.1f));
            Marker(t.Path[^1], SpriteFactory.Final("Terrain", "goal"), new Color(1f, 0.85f, 0.2f));
        }

        /// <summary>
        /// Tuile de chemin d'après les voisins. Orientation de base des sprites (mesurée) : path_straight relie gauche-droite,
        /// path_corner relie gauche et bas ; rotation antihoraire par pas de 90°.
        /// </summary>
        private Sprite PathTile(Cell c, Sprite straight, Sprite corner, Sprite fallback, out float rot)
        {
            bool l = _world.Path.Cells.Contains(new Cell(c.X - 1, c.Y)), r = _world.Path.Cells.Contains(new Cell(c.X + 1, c.Y));
            bool u = _world.Path.Cells.Contains(new Cell(c.X, c.Y + 1)), d = _world.Path.Cells.Contains(new Cell(c.X, c.Y - 1));
            rot = 0f;
            bool horizontal = l || r, vertical = u || d;
            if (horizontal && vertical)
            {
                if (corner == null) return fallback;
                if (l && d) rot = 0f; else if (d && r) rot = 90f; else if (r && u) rot = 180f; else rot = 270f;
                return corner;
            }
            if (straight == null) return fallback;
            rot = vertical ? 90f : 0f;
            return straight;
        }

        private void Marker(Cell c, Sprite final, Color col)
        {
            var sr = NewFit("marker", final, SpriteFactory.Circle, col, 0.9f, true, 2, _root);
            sr.transform.position = new Vector3(c.X + 0.5f, c.Y + 0.5f, 0);
        }

        // ---------------- Protections ----------------

        private void AddDefense(DefenseInstance d)
        {
            var def = d.Def;
            var idle = SpriteFactory.Final("Defenses", def.Id);
            var fire = SpriteFactory.Frames("Defenses", def.Id + "_fire");
            var rest = IdleIsFirstFrame && fire.Length > 0 ? fire[0] : (idle != null ? idle : (fire.Length > 0 ? fire[0] : null));
            var sr = NewFit(def.Id, rest, SpriteFactory.Square, ColorUtil.Parse(def.ColorHex, Color.white), def.Size, true, 10, _root);
            sr.transform.position = new Vector3(d.Position.X, d.Position.Y, 0);
            var sh = NewSprite("shadow", SpriteFactory.Circle, new Color(0, 0, 0, 0.3f), 9, _root);
            sh.transform.position = new Vector3(d.Position.X, d.Position.Y - def.Size * 0.42f, 0); sh.transform.localScale = new Vector3(def.Size * 0.8f, def.Size * 0.26f, 1f);
            _defenses.Add(new DefenseView { Sr = sr, Idle = sr.sprite, Fire = fire, Inst = d });
        }

        public void ShowRange(DefenseDefinition def, Vec2 at)
        {
            _rangeRing.gameObject.SetActive(def != null);
            if (def == null) return;
            _rangeRing.transform.position = new Vector3(at.X, at.Y, 0); _rangeRing.transform.localScale = 2f * def.Range * Vector3.one;
        }

        private void OnFired(DefenseFired e)
        {
            if (e.Defense.Index < _defenses.Count && _defenses[e.Defense.Index].Fire.Length > 0) _defenses[e.Defense.Index].T = 0f;
            var def = e.Defense.Def;
            if (def.ProjectileSpeed > 0f) return;   // les effets partent du projectile : voir ProjectileLanded et SyncProjectiles
            Color col = ColorUtil.Parse(def.ColorHex, Color.white);
            if (def.AttackType == AttackType.Splash)
                Flash(SpriteFactory.Circle, new Vector2(e.To.X, e.To.Y), 2f * def.SplashRadius * Vector3.one, new Color(col.r, col.g, col.b, 0.45f));
            else if (def.AttackType == AttackType.Aura)
                Flash(SpriteFactory.Ring, new Vector2(e.From.X, e.From.Y), 2f * def.Range * Vector3.one, new Color(col.r, col.g, col.b, 0.6f));
            else
            {
                var from = new Vector2(e.From.X, e.From.Y); var to = new Vector2(e.To.X, e.To.Y);
                var diff = to - from;
                Flash(_tracer, from, new Vector3(diff.magnitude, 0.09f, 1f), Color.white, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            }
        }

        private void OnLanded(ProjectileLanded e)
        {
            var col = ColorUtil.Parse(_world.Defenses[e.DefenseIndex].Def.ColorHex, Color.white);
            Flash(SpriteFactory.Circle, new Vector2(e.Position.X, e.Position.Y), Vector3.one * e.Radius * 2f, new Color(col.r, col.g, col.b, 0.45f));
        }

        private void Flash(Sprite sprite, Vector2 pos, Vector3 scale, Color color, float angle = 0f)
        {
            var fx = _fxPool.Count > 0 ? _fxPool.Pop() : NewFx();
            fx.Go.SetActive(true); fx.Sr.sprite = sprite; fx.Sr.color = color;
            fx.Go.transform.position = new(pos.x, pos.y, 0); fx.Go.transform.localScale = scale; fx.Go.transform.rotation = Quaternion.Euler(0, 0, angle);
            fx.Left = sprite == _tracer ? TracerSeconds : FlashSeconds;
            _fx.Add(fx);
        }

        private Fx NewFx() { var sr = NewSprite("fx", SpriteFactory.Square, Color.white, 30, _root); return new Fx { Go = sr.gameObject, Sr = sr }; }

        // ---------------- Mort : chute + fondu ----------------

        private void OnKilled(EnemyKilled e)
        {
            if (!_enemies.TryGetValue(e.Enemy.UniqueId, out var v)) return;
            var g = _ghostPool.Count > 0 ? _ghostPool.Pop() : NewGhost();
            g.Go.SetActive(true); g.T = 0f; if (_enemies.TryGetValue(e.Enemy.UniqueId, out var dv)) dv.Shadow.gameObject.SetActive(true);
            g.Sr.sprite = v.Body.sprite; g.Sr.flipX = v.Body.flipX; g.Sr.color = v.Body.color;
            g.Pos = new Vector3(e.Enemy.Position.X, e.Enemy.Position.Y, 0f); g.Scale = v.Go.transform.localScale.x;
            g.Go.transform.SetPositionAndRotation(g.Pos, v.Go.transform.rotation);
            g.Go.transform.localScale = Vector3.one * g.Scale;
            _ghosts.Add(g);
        }

        private Ghost NewGhost() { var sr = NewSprite("ghost", SpriteFactory.Square, Color.white, 19, _root); return new Ghost { Go = sr.gameObject, Sr = sr }; }

        // ---------------- Mise à jour par image ----------------

        /// <summary>À appeler chaque image : synchronise nuisibles, animations et effets.</summary>
        public void Sync(float realDt)
        {
            float simDt = (float)(_world.Time - _lastTime); _lastTime = _world.Time;
            _stamp++;
            var list = _world.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (!_enemies.TryGetValue(e.UniqueId, out var v))
                {
                    v = _enemyPool.Count > 0 ? _enemyPool.Pop() : NewEnemyView();
                    v.Go.SetActive(true); v.Bg.gameObject.SetActive(true); v.Fill.gameObject.SetActive(true); v.Shadow.gameObject.SetActive(true);
                    Setup(v, e); _enemies[e.UniqueId] = v;
                }
                v.Stamp = _stamp;
                v.Go.transform.position = new Vector3(e.Position.X, e.Position.Y, 0);
                Orient(v, e, realDt);
                Animate(v, e, simDt);
                float frac = e.MaxHp > 0 ? Mathf.Clamp01(e.Hp / e.MaxHp) : 0f;
                float barY = e.Position.Y + v.Half + BarOffset;
                v.Bg.transform.position = new Vector3(e.Position.X, barY, 0);
                v.Fill.transform.position = new Vector3(e.Position.X - BarWidth * (1f - frac) * 0.5f, barY, 0);
                v.Fill.transform.localScale = new Vector3(BarWidth * frac, BarHeight * 0.7f, 1f);
                v.Body.color = e.IsSlowed ? Color.Lerp(v.Base, new Color(0.3f, 0.6f, 1f), 0.5f) : v.Base;
                float foot = e.Position.Y - (e.Def.Movement == Movement.Air ? v.Half * 1.5f : v.Half * 0.8f);
                v.Shadow.transform.position = new Vector3(e.Position.X, foot, 0);
                v.Shadow.transform.localScale = new Vector3(v.Half * 1.6f, v.Half * 0.55f, 1f);
                v.SlowRing.gameObject.SetActive(e.IsSlowed);
                if (e.IsSlowed) { v.SlowRing.transform.position = new Vector3(e.Position.X, e.Position.Y - v.Half * 0.8f, 0); v.SlowRing.transform.localScale = new Vector3(v.Half * 2.4f, v.Half * 0.9f, 1f); }
            }
            _stale.Clear();
            foreach (var kv in _enemies) if (kv.Value.Stamp != _stamp) _stale.Add(kv.Key);
            foreach (var id in _stale) { var v = _enemies[id]; v.Go.SetActive(false); v.Bg.gameObject.SetActive(false); v.Fill.gameObject.SetActive(false); v.Shadow.gameObject.SetActive(false); v.SlowRing.gameObject.SetActive(false); _enemyPool.Push(v); _enemies.Remove(id); }
            SyncProjectiles(simDt);
            AimDefenses(realDt);
            UpdateDefenses(simDt);
            UpdateGhosts(simDt);
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                _fx[i].Left -= realDt;
                if (_fx[i].Left > 0f) continue;
                _fx[i].Go.SetActive(false); _fxPool.Push(_fx[i]); _fx.RemoveAt(i);
            }
        }

        /// <summary>Oriente le sprite vers sa direction de marche (rotation douce, ou miroir pour les sprites de profil).</summary>
        private void Orient(EnemyView v, Enemy e, float realDt)
        {
            if (!v.Final) { v.Go.transform.rotation = Quaternion.Euler(0, 0, e.Def.Movement == Movement.Air ? 45f : 0f); return; }
            var dir = _world.Path.DirectionAt(e.Distance);
            if (e.Def.SpriteOrient == SpriteOrient.None) return;
            if (e.Def.SpriteOrient == SpriteOrient.FlipTilt)
            {
                // Le dessin n'est jamais retourné la tête en bas : miroir gauche/droite selon le sens de marche, puis rotation résiduelle.
                if (Mathf.Abs(dir.X) > FlipDeadZone) v.FacingRight = dir.X > 0f;
                bool imageRight = Mathf.Cos(e.Def.SpriteFacingDeg * Mathf.Deg2Rad) >= 0f;
                v.Body.flipX = v.FacingRight != imageRight;
                float effective = v.Body.flipX ? 180f - e.Def.SpriteFacingDeg : e.Def.SpriteFacingDeg;
                float heading = Mathf.Atan2(dir.Y, dir.X) * Mathf.Rad2Deg;
                float goal = Mathf.Clamp(Mathf.DeltaAngle(effective, heading), -EnemyTiltMax, EnemyTiltMax);
                v.Rot = Mathf.MoveTowardsAngle(v.Rot, goal, TurnDegPerSecond * realDt);
                v.Go.transform.rotation = Quaternion.Euler(0, 0, v.Rot);
                return;
            }
            if (e.Def.SpriteOrient == SpriteOrient.Flip)
            {
                if (Mathf.Abs(dir.X) > Mathf.Abs(dir.Y)) v.FacingRight = dir.X > 0f;   // en déplacement vertical : on garde le dernier côté
                bool spriteFacesRight = Mathf.Cos(e.Def.SpriteFacingDeg * Mathf.Deg2Rad) >= 0f;
                v.Body.flipX = v.FacingRight != spriteFacesRight;
                return;
            }
            float target = Mathf.Atan2(dir.Y, dir.X) * Mathf.Rad2Deg - e.Def.SpriteFacingDeg;
            v.Rot = Mathf.MoveTowardsAngle(v.Rot, target, TurnDegPerSecond * realDt);
            v.Go.transform.rotation = Quaternion.Euler(0, 0, v.Rot);
        }

        /// <summary>Cycle de marche : la cadence suit la vitesse réelle (ralentissement compris).</summary>
        private void Animate(EnemyView v, Enemy e, float simDt)
        {
            if (v.Walk.Length < 2) return;
            float ratio = e.BaseSpeed > 0f ? e.EffectiveSpeed / e.BaseSpeed : 1f;
            v.AnimT += simDt * ratio * WalkFps;
            v.Body.sprite = v.Walk[(int)v.AnimT % v.Walk.Length];
        }

        /// <summary>
        /// Tourne chaque protection vers l'ennemi qu'elle cible (et garde la dernière direction quand plus rien n'est à portée).
        /// Rotate : pivote ; Flip : miroir gauche/droite ; FlipTilt : miroir + inclinaison limitée ; None : jamais.
        /// Le sprite de repos, les cadres de tir et la rotation partagent le même SpriteRenderer : tout suit.
        /// </summary>
        private void AimDefenses(float realDt)
        {
            for (int i = 0; i < _defenses.Count; i++)
            {
                var dv = _defenses[i]; var def = dv.Inst.Def;
                if (def.SpriteOrient == SpriteOrient.None) continue;
                var t = _world.PrimaryTarget(dv.Inst);
                if (t != null) { dv.AimX = t.Position.X - dv.Inst.Position.X; dv.AimY = t.Position.Y - dv.Inst.Position.Y; dv.HasAim = true; }
                if (!dv.HasAim) continue;
                float heading = Mathf.Atan2(dv.AimY, dv.AimX) * Mathf.Rad2Deg, facing = def.SpriteFacingDeg, goal;
                if (def.SpriteOrient == SpriteOrient.Rotate) goal = heading - facing;
                else
                {
                    if (Mathf.Abs(dv.AimX) > FlipDeadZone) dv.FacesRight = dv.AimX > 0f;
                    bool imageFacesRight = Mathf.Cos(facing * Mathf.Deg2Rad) >= 0f;
                    dv.Sr.flipX = dv.FacesRight != imageFacesRight;
                    float effective = dv.Sr.flipX ? 180f - facing : facing;   // direction regardée par l'image après miroir
                    goal = def.SpriteOrient == SpriteOrient.FlipTilt ? Mathf.Clamp(Mathf.DeltaAngle(effective, heading), -MaxTiltDeg, MaxTiltDeg) : 0f;
                }
                dv.Rot = Mathf.MoveTowardsAngle(dv.Rot, goal, TurnDefenseDegPerSecond * realDt);
                dv.Sr.transform.rotation = Quaternion.Euler(0, 0, dv.Rot);
            }
        }

        /// <summary>Projectiles en vol (la logique est dans BattleWorld : effets à l'arrivée). Tir en cloche : trajectoire en arc et rotation.</summary>
        private void SyncProjectiles(float simDt)
        {
            var list = _world.Projectiles;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                if (!_projs.TryGetValue(p.Id, out var v))
                {
                    v = _projPool.Count > 0 ? _projPool.Pop() : NewProj(); v.Go.SetActive(true); v.Spin = 0f; SetupProj(v, p); _projs[p.Id] = v;
                }
                v.Stamp = _stamp;
                float arc = p.Lob ? Mathf.Sin(Mathf.PI * p.Progress01) * ProjArc : 0f;
                v.Go.transform.position = new Vector3(p.Position.X, p.Position.Y + arc, 0f);
                if (p.Lob) { v.Spin += ProjSpinDegPerSecond * simDt; v.Go.transform.rotation = Quaternion.Euler(0, 0, v.Spin); }
                else if (v.Teardrop) v.Go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(p.Direction.Y, p.Direction.X) * Mathf.Rad2Deg - 90f);   // goutte : pointe vers le haut dans le dessin
            }
            _projStale.Clear();
            foreach (var kv in _projs) if (kv.Value.Stamp != _stamp) _projStale.Add(kv.Key);
            foreach (var id in _projStale) { var v = _projs[id]; v.Go.SetActive(false); _projPool.Push(v); _projs.Remove(id); }
        }

        private ProjView NewProj() { var sr = NewSprite("projectile", SpriteFactory.Square, Color.white, 28, _root); return new ProjView { Go = sr.gameObject, Sr = sr }; }

        private void SetupProj(ProjView v, Projectile p)
        {
            var def = p.Source.Def;
            var final = string.IsNullOrEmpty(def.ProjectileSprite) ? null : SpriteFactory.Final("Enemies", def.ProjectileSprite);
            v.Sr.sprite = final != null ? final : SpriteFactory.Circle;
            v.Sr.color = final != null ? Color.white : ColorUtil.Parse(def.ColorHex, Color.white);
            v.Go.transform.localScale = Vector3.one * (VisualCells(ProjCells, final != null) / v.Sr.sprite.bounds.size.x);
            v.Teardrop = final != null && (def.ProjectileSprite.EndsWith("drop") || def.ProjectileSprite.EndsWith("water"));
            v.Go.transform.rotation = Quaternion.identity;
        }

        private void UpdateDefenses(float simDt)
        {
            for (int i = 0; i < _defenses.Count; i++)
            {
                var d = _defenses[i];
                if (d.T < 0f) continue;
                d.T += simDt;
                int frame = (int)(d.T * FireFps);
                if (frame >= d.Fire.Length) { d.Sr.sprite = d.Idle; d.T = -1f; }
                else d.Sr.sprite = d.Fire[frame];
            }
        }

        private void UpdateGhosts(float simDt)
        {
            for (int i = _ghosts.Count - 1; i >= 0; i--)
            {
                var g = _ghosts[i];
                g.T += simDt;
                float p = Mathf.Clamp01(g.T / DeathSeconds);
                if (p >= 1f) { g.Go.SetActive(false); _ghostPool.Push(g); _ghosts.RemoveAt(i); continue; }
                g.Go.transform.position = g.Pos + Vector3.down * (DeathFall * p);
                g.Go.transform.localScale = Vector3.one * Mathf.Lerp(g.Scale, g.Scale * DeathEndScale, p);
                var c = g.Sr.color; c.a = 1f - p * p; g.Sr.color = c;
            }
        }

        private EnemyView NewEnemyView()
        {
            var body = NewSprite("enemy", SpriteFactory.Square, Color.white, 20, _root);
            var bg = NewSprite("hpbg", SpriteFactory.Square, new Color(0, 0, 0, 0.6f), 25, _root);
            var fill = NewSprite("hp", SpriteFactory.Square, new Color(0.3f, 0.9f, 0.3f), 26, _root);
            bg.transform.localScale = new Vector3(BarWidth, BarHeight, 1f);
            var shadow = NewSprite("shadow", SpriteFactory.Circle, new Color(0, 0, 0, 0.3f), 18, _root);
            var slow = NewSprite("slow", SpriteFactory.Circle, new Color(0.43f, 0.78f, 1f, 0.45f), 17, _root);
            return new EnemyView { Go = body.gameObject, Body = body, Bg = bg, Fill = fill, Shadow = shadow, SlowRing = slow };
        }

        private void Setup(EnemyView v, Enemy e)
        {
            var still = SpriteFactory.Final("Enemies", e.Def.Id);
            v.Walk = SpriteFactory.Frames("Enemies", e.Def.Id + "_walk");
            var first = v.Walk.Length > 0 ? v.Walk[0] : still;
            v.Final = first != null;
            v.Body.sprite = first != null ? first : SpriteFactory.Square;
            v.Body.flipX = false;
            v.Base = v.Final ? Color.white : ColorUtil.Parse(e.Def.ColorHex, Color.white);
            v.Go.transform.localScale = Vector3.one * (VisualCells(e.Def.Size, v.Final) / v.Body.sprite.bounds.size.x);
            v.Half = e.Def.Size * 0.5f;
            v.AnimT = e.UniqueId * PhaseStep;
            var dir = _world.Path.DirectionAt(e.Distance);
            v.FacingRight = dir.X >= 0f;
            v.Rot = e.Def.SpriteOrient == SpriteOrient.Rotate ? Mathf.Atan2(dir.Y, dir.X) * Mathf.Rad2Deg - e.Def.SpriteFacingDeg : 0f;
        }
    }
}
