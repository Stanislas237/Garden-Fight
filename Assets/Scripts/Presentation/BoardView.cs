using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Gameplay;
using GardenFight.Gameplay.Defenses;
using GardenFight.Gameplay.Enemies;
using GardenFight.Utilities;
using UnityEngine;

namespace GardenFight.Runtime
{
    /// <summary>Représentation visuelle provisoire du monde (carrés colorés). Lit l'état du BattleWorld, ne le modifie jamais.</summary>
    public sealed class BoardView
    {
        // VISUAL : constantes d'affichage, sans effet sur le gameplay.
        private const float SpriteFill = 0.7f; // VISUAL: part de la cellule 512 px occupée par l'objet dans les planches
        private const float TracerSeconds = 0.08f, FlashSeconds = 0.15f, BarWidth = 0.8f, BarHeight = 0.1f, BarOffset = 0.12f;
        private static readonly Color Grass = new Color(0.60f, 0.72f, 0.55f), Grass2 = new Color(0.55f, 0.68f, 0.50f), Soil = new Color(0.76f, 0.45f, 0.32f), Rock = new Color(0.35f, 0.42f, 0.33f);

        private sealed class EnemyView { public GameObject Go; public SpriteRenderer Body, Bg, Fill; public int Stamp; public float Half; public bool Final; public Color Base; }
        private sealed class Fx { public GameObject Go; public SpriteRenderer Sr; public float Left; }

        private readonly Transform _root;
        private readonly BattleWorld _world;
        private readonly Dictionary<int, EnemyView> _enemies = new Dictionary<int, EnemyView>();
        private readonly List<int> _stale = new List<int>();
        private readonly Stack<EnemyView> _enemyPool = new Stack<EnemyView>();
        private readonly List<Fx> _fx = new List<Fx>();
        private readonly Stack<Fx> _fxPool = new Stack<Fx>();
        private readonly List<GameObject> _defenseViews = new List<GameObject>();
        private SpriteRenderer _rangeRing;
        private int _stamp;

        public BoardView(Transform root, BattleWorld world)
        {
            _root = root; _world = world;
            BuildTiles();
            _rangeRing = NewSprite("range", SpriteFactory.Ring, new Color(1, 1, 1, 0.8f), 50, root); _rangeRing.gameObject.SetActive(false);
            world.Events.Subscribe<DefensePlaced>(e => AddDefense(e.Defense));
            world.Events.Subscribe<DefenseFired>(OnFired);
        }

        private SpriteRenderer NewSprite(string name, Sprite sprite, Color color, int order, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.color = color; sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Crée un sprite ajusté à <paramref name="cells"/> cases, quel que soit le PPU importé. Sprite final : non teinté ; sinon forme provisoire teintée.</summary>
        private SpriteRenderer NewFit(string name, Sprite final, Sprite placeholder, Color tint, float cells, bool isObject, int order, Transform parent)
        {
            var sr = NewSprite(name, final != null ? final : placeholder, final != null ? Color.white : tint, order, parent);
            float visual = final != null && isObject ? cells / SpriteFill : cells;
            sr.transform.localScale = Vector3.one * (visual / sr.sprite.bounds.size.x);
            return sr;
        }

        private void BuildTiles()
        {
            var t = _world.Data.Terrain;
            var grass = SpriteFactory.Final("terrain", "tile_grass"); var soil = SpriteFactory.Final("terrain", "tile_soil");
            for (int y = 0; y < t.Height; y++)
                for (int x = 0; x < t.Width; x++)
                {
                    bool onPath = _world.Path.Cells.Contains(new Cell(x, y));
                    var sr = NewFit("tile", onPath ? soil : grass, SpriteFactory.Square, onPath ? Soil : ((x + y) % 2 == 0 ? Grass : Grass2), 1f, false, 0, _root);
                    sr.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0);
                }
            var rock = SpriteFactory.Final("terrain", "rock");
            foreach (var b in t.BlockedCells)
            {
                var sr = NewFit("rock", rock, SpriteFactory.Circle, Rock, 0.7f, true, 1, _root);
                sr.transform.position = new Vector3(b.X + 0.5f, b.Y + 0.5f, 0);
            }
            Marker(t.Path[0], SpriteFactory.Final("terrain", "spawn"), new Color(0.3f, 0.1f, 0.1f));
            Marker(t.Path[t.Path.Count - 1], SpriteFactory.Final("terrain", "goal"), new Color(1f, 0.85f, 0.2f));
        }

        private void Marker(Cell c, Sprite final, Color col)
        {
            var sr = NewFit("marker", final, SpriteFactory.Circle, col, 0.8f, true, 2, _root);
            sr.transform.position = new Vector3(c.X + 0.5f, c.Y + 0.5f, 0);
        }

        private void AddDefense(DefenseInstance d)
        {
            var def = d.Def;
            var sr = NewFit(def.Id, SpriteFactory.Final("defenses", def.Id), SpriteFactory.Square, ColorUtil.Parse(def.ColorHex, Color.white), def.Size, true, 10, _root);
            sr.transform.position = new Vector3(d.Position.X, d.Position.Y, 0);
            _defenseViews.Add(sr.gameObject);
        }

        public void ShowRange(DefenseDefinition def, Vec2 at)
        {
            _rangeRing.gameObject.SetActive(def != null);
            if (def == null) return;
            _rangeRing.transform.position = new Vector3(at.X, at.Y, 0); _rangeRing.transform.localScale = Vector3.one * def.Range * 2f;
        }

        private void OnFired(DefenseFired e)
        {
            var def = e.Defense.Def;
            Color col = ColorUtil.Parse(def.ColorHex, Color.white);
            if (def.AttackType == AttackType.Splash)
                Flash(SpriteFactory.Circle, new Vector2(e.To.X, e.To.Y), Vector3.one * def.SplashRadius * 2f, new Color(col.r, col.g, col.b, 0.45f));
            else if (def.AttackType == AttackType.Aura)
                Flash(SpriteFactory.Ring, new Vector2(e.From.X, e.From.Y), Vector3.one * def.Range * 2f, new Color(col.r, col.g, col.b, 0.6f));
            else
            {
                var from = new Vector2(e.From.X, e.From.Y); var to = new Vector2(e.To.X, e.To.Y);
                var diff = to - from;
                Flash(SpriteFactory.Square, (from + to) * 0.5f, new Vector3(diff.magnitude, 0.07f, 1f), col, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
            }
        }

        private void Flash(Sprite sprite, Vector2 pos, Vector3 scale, Color color, float angle = 0f)
        {
            var fx = _fxPool.Count > 0 ? _fxPool.Pop() : NewFx();
            fx.Go.SetActive(true); fx.Sr.sprite = sprite; fx.Sr.color = color;
            fx.Go.transform.position = new Vector3(pos.x, pos.y, 0); fx.Go.transform.localScale = scale; fx.Go.transform.rotation = Quaternion.Euler(0, 0, angle);
            fx.Left = sprite == SpriteFactory.Square ? TracerSeconds : FlashSeconds;
            _fx.Add(fx);
        }

        private Fx NewFx() { var sr = NewSprite("fx", SpriteFactory.Square, Color.white, 30, _root); return new Fx { Go = sr.gameObject, Sr = sr }; }

        /// <summary>À appeler chaque image : synchronise les nuisibles et fait vieillir les effets.</summary>
        public void Sync(float realDt)
        {
            _stamp++;
            var list = _world.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (!_enemies.TryGetValue(e.UniqueId, out var v)) { v = _enemyPool.Count > 0 ? _enemyPool.Pop() : NewEnemyView(); v.Go.SetActive(true); v.Bg.gameObject.SetActive(true); v.Fill.gameObject.SetActive(true); Setup(v, e); _enemies[e.UniqueId] = v; }
                v.Stamp = _stamp;
                v.Go.transform.position = new Vector3(e.Position.X, e.Position.Y, 0);
                float frac = e.MaxHp > 0 ? Mathf.Clamp01(e.Hp / e.MaxHp) : 0f;
                float barY = e.Position.Y + v.Half + BarOffset;
                v.Bg.transform.position = new Vector3(e.Position.X, barY, 0);
                v.Fill.transform.position = new Vector3(e.Position.X - BarWidth * (1f - frac) * 0.5f, barY, 0);
                v.Fill.transform.localScale = new Vector3(BarWidth * frac, BarHeight * 0.7f, 1f);
                v.Body.color = e.IsSlowed ? Color.Lerp(v.Base, new Color(0.3f, 0.6f, 1f), 0.5f) : v.Base;
            }
            _stale.Clear();
            foreach (var kv in _enemies) if (kv.Value.Stamp != _stamp) _stale.Add(kv.Key);
            foreach (var id in _stale) { var v = _enemies[id]; v.Go.SetActive(false); v.Bg.gameObject.SetActive(false); v.Fill.gameObject.SetActive(false); _enemyPool.Push(v); _enemies.Remove(id); }
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                _fx[i].Left -= realDt;
                if (_fx[i].Left > 0f) continue;
                _fx[i].Go.SetActive(false); _fxPool.Push(_fx[i]); _fx.RemoveAt(i);
            }
        }

        private EnemyView NewEnemyView()
        {
            var body = NewSprite("enemy", SpriteFactory.Square, Color.white, 20, _root);
            var bg = NewSprite("hpbg", SpriteFactory.Square, new Color(0, 0, 0, 0.6f), 25, _root);
            var fill = NewSprite("hp", SpriteFactory.Square, new Color(0.3f, 0.9f, 0.3f), 26, _root);
            bg.transform.localScale = new Vector3(BarWidth, BarHeight, 1f);
            return new EnemyView { Go = body.gameObject, Body = body, Bg = bg, Fill = fill };
        }

        private void Setup(EnemyView v, Enemy e)
        {
            var final = SpriteFactory.Final("enemies", e.Def.Id);
            v.Final = final != null;
            v.Body.sprite = final != null ? final : SpriteFactory.Square;
            v.Base = v.Final ? Color.white : ColorUtil.Parse(e.Def.ColorHex, Color.white);
            float visual = v.Final ? e.Def.Size / SpriteFill : e.Def.Size;
            v.Go.transform.localScale = Vector3.one * (visual / v.Body.sprite.bounds.size.x);
            v.Half = e.Def.Size * 0.5f;
            v.Go.transform.rotation = Quaternion.Euler(0, 0, !v.Final && e.Def.Movement == Movement.Air ? 45f : 0f);
        }
    }
}
