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

    /// <summary>
    /// Projectile en vol. Les dégâts et effets sont appliqués à l'ARRIVÉE (pas au tir).
    /// Homing : suit sa cible (perdu si elle meurt ou arrive avant). Lob : vise un point d'impact anticipé (zone).
    /// </summary>
    public sealed class Projectile
    {
        public int Id;
        public DefenseInstance Source;
        public Enemy Target; public int TargetId;        // identifiant vérifié : les Enemy sont recyclés
        public bool Homing, Lob;
        public Vec2 Position, Destination, Direction;
        public float Speed, Traveled, TotalDistance;
        public float Progress01 => TotalDistance <= 0f ? 1f : (Traveled >= TotalDistance ? 1f : Traveled / TotalDistance);
    }

    /// <summary>Tir des protections : sélection de cibles, projectiles, dégâts, ralentissement. Aucune allocation après échauffement.</summary>
    public sealed class CombatSystem
    {
        private readonly List<Enemy> _targets = new List<Enemy>(); // TECH
        private readonly List<Projectile> _projectiles = new List<Projectile>(); // TECH
        private readonly Stack<Projectile> _pool = new Stack<Projectile>();
        private readonly EventHub _events;
        private readonly PathTrack _path;
        private int _nextProjectileId = 1;

        public CombatSystem(EventHub events, PathTrack path) { _events = events; _path = path; }

        public IReadOnlyList<Projectile> Projectiles => _projectiles;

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
            float speed = d.Def.ProjectileSpeed;
            if (speed > 0f)
            {
                if (d.Def.AttackType == AttackType.Splash) Spawn(d, null, Anticipate(d, first, speed), true, speed);
                else for (int i = 0; i < _targets.Count; i++) Spawn(d, _targets[i], _targets[i].Position, false, speed);
                return;
            }
            if (d.Def.AttackType == AttackType.Splash) { ApplySplash(d, first.Position, enemies); return; }
            for (int i = 0; i < _targets.Count; i++) Hit(d, _targets[i]);
        }

        /// <summary>Point d'impact d'un tir en cloche : où sera la cible à l'arrivée (tous les nuisibles suivent le chemin).</summary>
        private Vec2 Anticipate(DefenseInstance d, Enemy e, float speed)
        {
            Vec2 p = e.Position;
            for (int pass = 0; pass < 2; pass++)
            {
                float flight = Vec2.Distance(d.Position, p) / speed;
                float ahead = e.Distance + e.EffectiveSpeed * flight;
                p = _path.PositionAt(ahead > _path.Length ? _path.Length : ahead);
            }
            return p;
        }

        private void Spawn(DefenseInstance d, Enemy target, Vec2 destination, bool lob, float speed)
        {
            var p = _pool.Count > 0 ? _pool.Pop() : new Projectile();
            p.Id = _nextProjectileId++; p.Source = d; p.Target = target; p.TargetId = target != null ? target.UniqueId : -1;
            p.Homing = !lob; p.Lob = lob; p.Position = d.Position; p.Destination = destination; p.Speed = speed; p.Traveled = 0f;
            p.TotalDistance = Vec2.Distance(d.Position, destination); p.Direction = destination - d.Position;
            _projectiles.Add(p);
        }

        /// <summary>Fait avancer les projectiles ; effets et dégâts à l'arrivée. Un projectile à tête chercheuse dont la cible a disparu est perdu.</summary>
        public void UpdateProjectiles(float dt, List<Enemy> enemies)
        {
            int write = 0, count = _projectiles.Count;
            for (int read = 0; read < count; read++)
            {
                var p = _projectiles[read];
                Vec2 dest = p.Destination;
                if (p.Homing)
                {
                    var t = p.Target;
                    if (t.UniqueId != p.TargetId || !t.Alive) { _pool.Push(p); continue; }
                    dest = t.Position;
                }
                var diff = dest - p.Position; float dist = diff.Magnitude, step = p.Speed * dt;
                if (dist <= step)
                {
                    if (p.Lob) { _events.Publish(new ProjectileLanded(p.Source.Index, dest, p.Source.Def.SplashRadius)); ApplySplash(p.Source, dest, enemies); }
                    else Hit(p.Source, p.Target);
                    _pool.Push(p);
                    continue;
                }
                p.Direction = diff * (1f / dist); p.Position = p.Position + p.Direction * step; p.Traveled += step;
                p.TotalDistance = p.Traveled + (dist - step);
                _projectiles[write++] = p;
            }
            _projectiles.RemoveRange(write, count - write);
        }

        private void ApplySplash(DefenseInstance d, Vec2 center, List<Enemy> enemies)
        {
            float r2 = d.Def.SplashRadius * d.Def.SplashRadius;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (!e.Alive || (e.Def.Movement == Movement.Air ? !d.Def.HitsAir : !d.Def.HitsGround)) continue;
                if (Vec2.SqrDistance(center, e.Position) <= r2) Hit(d, e);
            }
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
