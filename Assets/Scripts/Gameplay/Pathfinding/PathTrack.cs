using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;

namespace GardenFight.Gameplay.Pathfinding
{
    /// <summary>Chemin polyligne passant par les centres des cases du terrain. Les nuisibles s'y déplacent par abscisse curviligne.</summary>
    public sealed class PathTrack
    {
        private readonly Vec2[] _points;
        private readonly float[] _cumulative;
        public float Length { get; }
        public HashSet<Cell> Cells { get; } = new HashSet<Cell>();

        public PathTrack(TerrainDefinition t)
        {
            _points = new Vec2[t.Path.Count];
            _cumulative = new float[t.Path.Count];
            for (int i = 0; i < t.Path.Count; i++)
            {
                _points[i] = Center(t.Path[i]);
                if (i > 0) _cumulative[i] = _cumulative[i - 1] + Vec2.Distance(_points[i - 1], _points[i]);
                AddSegmentCells(i == 0 ? t.Path[0] : t.Path[i - 1], t.Path[i]);
            }
            Length = _cumulative[_cumulative.Length - 1];
        }

        public static Vec2 Center(Cell c) => new Vec2(c.X + 0.5f, c.Y + 0.5f);

        private void AddSegmentCells(Cell a, Cell b)
        {
            int dx = System.Math.Sign(b.X - a.X), dy = System.Math.Sign(b.Y - a.Y);
            for (int x = a.X, y = a.Y; ; x += dx, y += dy)
            {
                Cells.Add(new Cell(x, y));
                if (x == b.X && y == b.Y) break;
            }
        }

        /// <summary>Direction unitaire de déplacement au point d'abscisse <paramref name="distance"/>.</summary>
        public Vec2 DirectionAt(float distance)
        {
            for (int i = 1; i < _points.Length; i++)
            {
                if (distance > _cumulative[i] && i < _points.Length - 1) continue;
                var d = _points[i] - _points[i - 1];
                float m = d.Magnitude;
                return m > 0f ? d * (1f / m) : new Vec2(1f, 0f);
            }
            return new Vec2(1f, 0f);
        }

        public Vec2 PositionAt(float distance)
        {
            if (distance <= 0f) return _points[0];
            if (distance >= Length) return _points[_points.Length - 1];
            for (int i = 1; i < _points.Length; i++)
            {
                if (distance > _cumulative[i]) continue;
                float seg = _cumulative[i] - _cumulative[i - 1];
                return Vec2.Lerp(_points[i - 1], _points[i], (distance - _cumulative[i - 1]) / seg);
            }
            return _points[_points.Length - 1];
        }
    }
}
