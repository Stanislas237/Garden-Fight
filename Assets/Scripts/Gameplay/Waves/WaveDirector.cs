using System;
using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;

namespace GardenFight.Gameplay.Waves
{
    public readonly struct SpawnEvent
    {
        public readonly float Time; public readonly EnemyDefinition Def; public readonly int Order;
        public SpawnEvent(float t, EnemyDefinition d, int o) { Time = t; Def = d; Order = o; }
    }

    public sealed class WaveRun
    {
        public int WaveIndex;
        public DifficultyMultipliers Multipliers;
        public List<SpawnEvent> Events = new List<SpawnEvent>();
        public int Next;
        public float Elapsed;
        public int Alive;
        public float Level;            // hauteur de la courbe de difficulté lue au lancement de la vague
        public bool Cleared;
        public bool SpawnFinished => Next >= Events.Count;
    }

    /// <summary>Planifie et déclenche les apparitions. Les temps d'apparition sont calculés au lancement de la vague (graine contrôlée).</summary>
    public sealed class WaveDirector
    {
        private readonly GameData _data;
        private readonly SeededRandom _rng;
        private readonly EventHub _events;
        private readonly Action<EnemyDefinition, int, DifficultyMultipliers> _spawn;
        private readonly bool _auto;
        private float _countdown;
        private bool _countdownActive;

        public readonly List<WaveRun> Runs = new List<WaveRun>();
        public int NextWaveIndex { get; private set; }
        public int LastWaveIndex { get; }
        public int ClearedCount { get; private set; }
        public int TotalWaves => LastWaveIndex - FirstWaveIndex + 1;
        public int FirstWaveIndex { get; }

        public WaveDirector(GameData data, SeededRandom rng, EventHub events, bool forceAuto, int firstIndex, int lastIndex, Action<EnemyDefinition, int, DifficultyMultipliers> spawn)
        {
            _data = data; _rng = rng; _events = events; _spawn = spawn;
            _auto = forceAuto || data.Settings.AutoStartWaves;
            FirstWaveIndex = firstIndex; NextWaveIndex = firstIndex;
            LastWaveIndex = lastIndex < 0 || lastIndex >= data.Waves.Count ? data.Waves.Count - 1 : lastIndex;
            if (_auto) { _countdown = data.Waves[firstIndex].PrepTime; _countdownActive = true; }
        }

        public bool AllStarted => NextWaveIndex > LastWaveIndex;
        public bool AllCleared => AllStarted && ClearedCount >= TotalWaves;
        public bool IsSpawning { get { for (int i = 0; i < Runs.Count; i++) if (!Runs[i].SpawnFinished) return true; return false; } }
        /// <summary>Vrai tant qu'au moins une vague lancée n'est pas entièrement vaincue.</summary>
        public bool AnyActive { get { for (int i = 0; i < Runs.Count; i++) if (!Runs[i].Cleared) return true; return false; } }
        public bool CanStartNext => !AllStarted && !IsSpawning;
        public float SecondsUntilNext => _countdownActive ? Math.Max(0f, _countdown) : -1f;

        /// <summary>Progression globale [0..1] : vagues vaincues + fraction d'apparition de la vague en cours.</summary>
        public float Progress01
        {
            get
            {
                float p = ClearedCount;
                for (int i = 0; i < Runs.Count; i++) if (!Runs[i].Cleared && Runs[i].Events.Count > 0) p += (float)Runs[i].Next / Runs[i].Events.Count;
                return TotalWaves == 0 ? 1f : Math.Min(1f, p / TotalWaves);
            }
        }

        public bool StartNext()
        {
            if (!CanStartNext) return false;
            int idx = NextWaveIndex++;
            var wave = _data.Waves[idx];
            var run = new WaveRun { WaveIndex = idx, Level = _data.Curve.Level(idx + 1), Multipliers = _data.Curve.Evaluate(idx + 1) };   // lecture de la courbe au début de la vague
            int order = 0;
            foreach (var g in wave.Groups)
            {
                var def = _data.GetEnemy(g.EnemyId);
                int count = Math.Max(1, (int)Math.Round(g.Count * run.Multipliers.Count, MidpointRounding.AwayFromZero));
                float t = g.StartDelay;
                for (int i = 0; i < count; i++)
                {
                    run.Events.Add(new SpawnEvent(t, def, order++));
                    float jitter = 1f + _data.Settings.SpawnJitter * (2f * _rng.NextFloat() - 1f);
                    t += g.SpawnInterval * jitter;
                }
            }
            run.Events.Sort((a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) : a.Order.CompareTo(b.Order));
            Runs.Add(run);
            _countdownActive = false;
            _events.Publish(new WaveStarted(idx, wave.Id, run.Level));
            return true;
        }

        public void Tick(float dt)
        {
            if (_countdownActive && _auto)
            {
                _countdown -= dt;
                if (_countdown <= 0f) StartNext();
            }
            for (int r = 0; r < Runs.Count; r++)
            {
                var run = Runs[r];
                run.Elapsed += dt;
                while (!run.SpawnFinished && run.Events[run.Next].Time <= run.Elapsed)
                {
                    run.Alive++;
                    _spawn(run.Events[run.Next].Def, run.WaveIndex, run.Multipliers);
                    run.Next++;
                }
            }
            if (_auto && !_countdownActive && !IsSpawning && !AllStarted)
            {
                _countdown = _data.Waves[NextWaveIndex].PrepTime;
                _countdownActive = true;
            }
        }

        public WaveRun RunFor(int waveIndex) { for (int i = 0; i < Runs.Count; i++) if (Runs[i].WaveIndex == waveIndex) return Runs[i]; return null; }

        public void OnEnemySpawnedExtra(int waveIndex) { var r = RunFor(waveIndex); if (r != null) r.Alive++; }
        public void OnEnemyRemoved(int waveIndex) { var r = RunFor(waveIndex); if (r != null) r.Alive--; }

        /// <summary>Marque les vagues terminées (toutes apparues, plus aucun vivant) et renvoie leur bonus via événement.</summary>
        public int CheckCleared(Action<int> earn)
        {
            int n = 0;
            for (int i = 0; i < Runs.Count; i++)
            {
                var r = Runs[i];
                if (r.Cleared || !r.SpawnFinished || r.Alive > 0) continue;
                r.Cleared = true; ClearedCount++; n++;
                var w = _data.Waves[r.WaveIndex];
                earn(w.ClearBonus);
                _events.Publish(new WaveCleared(r.WaveIndex, w.Id, w.ClearBonus));
            }
            return n;
        }
    }
}
