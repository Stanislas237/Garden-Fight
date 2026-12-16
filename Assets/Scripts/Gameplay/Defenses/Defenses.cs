using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Gameplay.Enemies;
using GardenFight.Gameplay.Pathfinding;

namespace GardenFight.Gameplay.Defenses
{
    public sealed class DefenseStats
    {
        public float Damage;
        public int Hits, Kills, Shots;
        public float SlowSeconds;   // secondes-nuisibles passées ralenties à cause de cette protection
    }

    public sealed class DefenseInstance
    {
        public int Index;
        public DefenseDefinition Def;
        public Cell Cell;
        public Vec2 Position;
        public float Cooldown;
        public readonly DefenseStats Stats = new DefenseStats();
    }

    public enum PlacementResult { Ok, UnknownDefense, OutOfBounds, NotBuildable, Occupied, NotEnoughSeeds, GameOver }

    public sealed class PlacementGrid
    {
        private readonly bool[] _blocked, _occupied;
        public int Width { get; }
        public int Height { get; }

        public PlacementGrid(TerrainDefinition t, PathTrack path)
        {
            Width = t.Width; Height = t.Height;
            _blocked = new bool[Width * Height]; _occupied = new bool[Width * Height];
            foreach (var c in path.Cells) _blocked[c.Y * Width + c.X] = true;
            foreach (var c in t.BlockedCells) _blocked[c.Y * Width + c.X] = true;
        }

        public bool IsInside(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;
        public bool IsBuildable(Cell c) => IsInside(c) && !_blocked[c.Y * Width + c.X];
        public bool IsOccupied(Cell c) => IsInside(c) && _occupied[c.Y * Width + c.X];
        public void Occupy(Cell c) { _occupied[c.Y * Width + c.X] = true; }
    }

    /// <summary>Tir des protections : sélection de cibles, dégâts, ralentissement. Aucune allocation après échauffement.</summary>
    public sealed class CombatSystem
    {
        private readonly List<Enemy> _targets = new List<Enemy>(); // TECH
        private readonly EventHub _events;
        public CombatSystem(EventHub events) { _events = events; }

        public void Update(float dt, List<DefenseInstance> defenses, List<Enemy> enemies)
        {
            for (int i = 0; i < defenses.Count; i++)
            {
                var d = defenses[i];
                d.Cooldown -= dt;
                if (d.Cooldown > 0f) continue;
                d.Cooldown = d.Cooldown < 0f ? 0f : d.Cooldown;
                if (!Acquire(d, enemies)) continue;
                Fire(d, enemies);
                d.Cooldown += 1f / d.Def.FireRate;
            }
        }

        /// <summary>
        /// Cible que cette protection viserait maintenant (la même que celle choisie au tir). Sans effet de bord :
        /// utilisé par l'affichage pour orienter la protection vers sa cible, même entre deux tirs.
        /// </summary>
        public Enemy PeekPrimary(DefenseInstance d, List<Enemy> enemies)
        {
            Enemy best = null;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (!Eligible(d, e)) continue;
                if (best == null || Better(e, best, d)) best = e;
            }
            return best;
        }

        private bool Acquire(DefenseInstance d, List<Enemy> enemies)
        {
            int k = d.Def.AttackType == AttackType.Splash ? 1 : d.Def.MaxTargets;
            _targets.Clear();
            for (int pass = 0; pass < k; pass++)
            {
                Enemy best = null;
                for (int i = 0; i < enemies.Count; i++)
                {
                    var e = enemies[i];
                    if (!Eligible(d, e) || _targets.Contains(e)) continue;
                    if (best == null || Better(e, best, d)) best = e;
                }
                if (best == null) break;
                _targets.Add(best);
            }
            return _targets.Count > 0;
        }

        private static bool Eligible(DefenseInstance d, Enemy e)
        {
            if (!e.Alive) return false;
            if (e.Def.Movement == Movement.Air ? !d.Def.HitsAir : !d.Def.HitsGround) return false;
            return Vec2.SqrDistance(d.Position, e.Position) <= d.Def.Range * d.Def.Range;
        }

        private static bool Better(Enemy a, Enemy b, DefenseInstance d)
        {
            float va, vb;
            switch (d.Def.TargetPriority)
            {
                case TargetPriority.First: va = a.Distance; vb = b.Distance; break;
                case TargetPriority.Last: va = -a.Distance; vb = -b.Distance; break;
                case TargetPriority.Strongest: va = a.Hp; vb = b.Hp; break;
                case TargetPriority.Weakest: va = -a.Hp; vb = -b.Hp; break;
                default: va = -Vec2.SqrDistance(d.Position, a.Position); vb = -Vec2.SqrDistance(d.Position, b.Position); break;
            }
            return va > vb || (va == vb && a.UniqueId < b.UniqueId);
        }

        private void Fire(DefenseInstance d, List<Enemy> enemies)
        {
            d.Stats.Shots++;
            var first = _targets[0];
            _events.Publish(new DefenseFired(d, d.Position, first.Position, _targets.Count));
            if (d.Def.AttackType == AttackType.Splash)
            {
                var center = first.Position;
                float r2 = d.Def.SplashRadius * d.Def.SplashRadius;
                for (int i = 0; i < enemies.Count; i++)
                {
                    var e = enemies[i];
                    if (!e.Alive || (e.Def.Movement == Movement.Air ? !d.Def.HitsAir : !d.Def.HitsGround)) continue;
                    if (Vec2.SqrDistance(center, e.Position) <= r2) Hit(d, e);
                }
                return;
            }
            for (int i = 0; i < _targets.Count; i++) Hit(d, _targets[i]);
        }

        private void Hit(DefenseInstance d, Enemy e)
        {
            bool wasAlive = e.Hp > 0f;
            float applied = e.TakeDamage(d.Def.Damage, d.Def.ArmorPierce);
            d.Stats.Damage += applied; d.Stats.Hits++;
            if (d.Def.SlowFactor > 0f) e.ApplySlow(d.Def.SlowFactor, d.Def.SlowDuration, d.Index);
            _events.Publish(new DamageDealt(d.Index, e.WaveIndex, applied, e.Position));
            if (wasAlive && e.Hp <= 0f) { e.KilledBy = d.Index; d.Stats.Kills++; }
        }
    }
}
