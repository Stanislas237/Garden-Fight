using System;
using System.Collections.Generic;
using GardenFight.Core;
using GardenFight.Data;
using GardenFight.Gameplay.Defenses;
using GardenFight.Gameplay.Economy;
using GardenFight.Gameplay.Enemies;
using GardenFight.Gameplay.Pathfinding;
using GardenFight.Gameplay.Waves;

namespace GardenFight.Gameplay
{
    public sealed class BattleOptions
    {
        public int Seed;
        public bool ForceAutoStart;
        public int FirstWaveIndex;          // index 0-based
        public int LastWaveIndex = -1;      // -1 = dernière vague
        public int StartingSeedsOverride = -1;
        public bool InfiniteLives;          // utilisé par les analyses d'équilibrage
    }

    /// <summary>
    /// Règles du jeu, indépendantes d'Unity. La partie réelle ET la simulation utilisent cette même classe.
    /// Ordre d'un pas : apparitions → statuts → déplacements → tirs → résolution (morts/fuites) → vagues → issue.
    /// </summary>
    public sealed class BattleWorld
    {
        public readonly GameData Data;
        public readonly BattleOptions Options;
        public readonly EventHub Events = new EventHub();
        public readonly PathTrack Path;
        public readonly PlacementGrid Grid;
        public readonly SeedWallet Wallet;
        public readonly WaveDirector Waves;
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<DefenseInstance> Defenses = new List<DefenseInstance>();

        private readonly EnemyPool _pool = new EnemyPool();
        private readonly CombatSystem _combat;
        private readonly List<Enemy> _children = new List<Enemy>();
        private int _nextEnemyId = 1;

        private float _lifeAcc;
        public int Lives { get; private set; }
        public IReadOnlyList<Projectile> Projectiles => _combat.Projectiles;
        public GameResult Result { get; private set; }
        public long StepCount { get; private set; }
        public float Step { get; }
        public double Time => StepCount * (double)Step;
        public int Spawned, Killed, Leaked;
        public float TotalHpSpawned;

        public BattleWorld(GameData data, BattleOptions options)
        {
            Data = data; Options = options ?? new BattleOptions();
            Step = data.Settings.FixedStepSeconds;
            Path = new PathTrack(data.Terrain);
            Grid = new PlacementGrid(data.Terrain, Path);
            Wallet = new SeedWallet(Options.StartingSeedsOverride >= 0 ? Options.StartingSeedsOverride : data.Settings.StartingSeeds, Events);
            Lives = data.Settings.StartingLives;
            _combat = new CombatSystem(Events, Path);
            Waves = new WaveDirector(data, new SeededRandom(Options.Seed), Events, Options.ForceAutoStart, Options.FirstWaveIndex, Options.LastWaveIndex, SpawnFromWave);
        }

        public PlacementResult TryPlaceDefense(string defenseId, Cell cell)
        {
            if (Result != GameResult.InProgress) return PlacementResult.GameOver;
            var def = Data.GetDefense(defenseId);
            if (def == null) return PlacementResult.UnknownDefense;
            if (!Grid.IsInside(cell)) return PlacementResult.OutOfBounds;
            if (!Grid.IsBuildable(cell)) return PlacementResult.NotBuildable;
            if (Grid.IsOccupied(cell)) return PlacementResult.Occupied;
            if (!Wallet.TrySpend(def.Cost)) return PlacementResult.NotEnoughSeeds;
            Grid.Occupy(cell);
            var inst = new DefenseInstance { Index = Defenses.Count, Def = def, Cell = cell, Position = PathTrack.Center(cell) };
            Defenses.Add(inst);
            Events.Publish(new DefensePlaced(inst));
            return PlacementResult.Ok;
        }

        /// <summary>Ennemi actuellement visé par une protection (null si aucun à portée). Lecture seule.</summary>
        public Enemy PrimaryTarget(DefenseInstance d) => _combat.PeekPrimary(d, Enemies);

        public bool TryStartNextWave() => Result == GameResult.InProgress && Waves.StartNext();

        public void Tick()
        {
            if (Result != GameResult.InProgress) return;
            StepCount++;
            float dt = Step;
            Waves.Tick(dt);
            RegenLives(dt);
            UpdateStatuses(dt);
            MoveEnemies(dt);
            _combat.Update(dt, Defenses, Enemies);
            _combat.UpdateProjectiles(dt, Enemies);
            ResolveEnemies();
            int cleared = Waves.CheckCleared(Wallet.Earn);
            if (cleared > 0) Heal(cleared * Data.Settings.LivesOnWaveClear);
            EvaluateOutcome();
        }

        /// <summary>La santé du potager se régénère progressivement tant qu'une vague est en cours.</summary>
        private void RegenLives(float dt)
        {
            if (Options.InfiniteLives || Lives >= Data.Settings.MaxLives || !Waves.AnyActive) { return; }
            _lifeAcc += Data.Settings.LivesRegenPerSecond * dt;
            if (_lifeAcc < 1f) return;
            int whole = (int)_lifeAcc; _lifeAcc -= whole;
            Heal(whole);
        }

        private void Heal(int amount)
        {
            if (amount <= 0 || Options.InfiniteLives) return;
            int before = Lives;
            Lives = Math.Min(Data.Settings.MaxLives, Lives + amount);
            if (Lives != before) Events.Publish(new LivesChanged(Lives));
        }

        private void SpawnFromWave(EnemyDefinition def, int waveIndex, DifficultyMultipliers m)
        {
            Spawn(def, waveIndex, 0f, m, Enemies);
        }

        private Enemy Spawn(EnemyDefinition def, int waveIndex, float distance, DifficultyMultipliers m, List<Enemy> into)
        {
            var e = _pool.Rent();
            e.Reset(_nextEnemyId++, def, waveIndex, distance, m);
            e.Position = Path.PositionAt(distance);
            into.Add(e);
            Spawned++; TotalHpSpawned += e.MaxHp;
            Events.Publish(new EnemySpawned(e));
            return e;
        }

        private void UpdateStatuses(float dt)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e.IsSlowed)
                {
                    if (e.SlowSource >= 0) Defenses[e.SlowSource].Stats.SlowSeconds += dt;
                    e.SlowRemaining -= dt;
                }
                if (e.Hp > 0f && e.Def.RegenPerSecond > 0f) e.Hp = Math.Min(e.MaxHp, e.Hp + e.Def.RegenPerSecond * dt);
            }
        }

        private void MoveEnemies(float dt)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (!e.Alive) continue;
                e.Distance += e.EffectiveSpeed * dt;
                if (e.Distance >= Path.Length) { e.Distance = Path.Length; e.ReachedGoal = true; }
                e.Position = Path.PositionAt(e.Distance);
            }
        }

        private void ResolveEnemies()
        {
            int write = 0, count = Enemies.Count;
            _children.Clear();
            for (int read = 0; read < count; read++)
            {
                var e = Enemies[read];
                if (e.ReachedGoal)
                {
                    Leaked++;
                    if (!Options.InfiniteLives) Lives = Math.Max(0, Lives - e.Def.DamageToGoal);
                    Events.Publish(new EnemyLeaked(e, e.Def.DamageToGoal));
                    Events.Publish(new LivesChanged(Lives));
                    Waves.OnEnemyRemoved(e.WaveIndex);
                    _pool.Return(e);
                }
                else if (e.Hp <= 0f)
                {
                    Killed++;
                    Wallet.Earn(e.RewardSeeds);
                    Events.Publish(new EnemyKilled(e, e.RewardSeeds, e.KilledBy));
                    var parentDef = e.Def;
                    if (!string.IsNullOrEmpty(parentDef.SpawnOnDeathId))
                    {
                        var childDef = Data.GetEnemy(parentDef.SpawnOnDeathId);
                        var mult = new DifficultyMultipliers { Hp = e.HpMult, Speed = e.SpeedMult, Reward = e.RewardMult, Count = 1f };
                        for (int c = 0; c < parentDef.SpawnOnDeathCount; c++) { Waves.OnEnemySpawnedExtra(e.WaveIndex); Spawn(childDef, e.WaveIndex, e.Distance, mult, _children); }
                    }
                    Waves.OnEnemyRemoved(e.WaveIndex);
                    _pool.Return(e);
                }
                else Enemies[write++] = e;
            }
            Enemies.RemoveRange(write, count - write);
            Enemies.AddRange(_children);
        }

        private void EvaluateOutcome()
        {
            if (Lives <= 0 && !Options.InfiniteLives) Finish(GameResult.Defeat);
            else if (Waves.AllCleared && Enemies.Count == 0) Finish(GameResult.Victory);
        }

        private void Finish(GameResult r) { Result = r; Events.Publish(new GameEnded(r)); }

        /// <summary>Empreinte de l'état courant : sert à comparer deux exécutions (déterminisme).</summary>
        public ulong StateHash()
        {
            ulong h = 14695981039346656037UL; // TECH: FNV offset
            void Mix(ulong v) { h ^= v; h *= 1099511628211UL; } // TECH: FNV prime
            Mix((ulong)StepCount); Mix((ulong)Lives); Mix((ulong)Wallet.Seeds); Mix((ulong)Killed); Mix((ulong)Leaked); Mix((ulong)Spawned);
            for (int i = 0; i < Enemies.Count; i++) { Mix((ulong)Enemies[i].UniqueId); Mix((uint)BitConverter.SingleToInt32Bits(Enemies[i].Hp)); Mix((uint)BitConverter.SingleToInt32Bits(Enemies[i].Distance)); }
            for (int i = 0; i < Defenses.Count; i++) Mix((uint)BitConverter.SingleToInt32Bits(Defenses[i].Stats.Damage));
            var pr = _combat.Projectiles;
            for (int i = 0; i < pr.Count; i++) { Mix((ulong)pr[i].Id); Mix((uint)BitConverter.SingleToInt32Bits(pr[i].Position.X)); Mix((uint)BitConverter.SingleToInt32Bits(pr[i].Position.Y)); }
            return h;
        }
    }

    /// <summary>Pilote la partie en temps réel : pause, vitesse, conversion du temps réel en pas fixes.</summary>
    public sealed class GameSession
    {
        public readonly BattleWorld World;
        private readonly SimulationClock _clock;
        public bool Paused;
        public float Speed = 1f;
        public string SelectedDefenseId;

        public GameSession(BattleWorld world)
        {
            World = world;
            _clock = new SimulationClock(world.Step, world.Data.Settings.MaxStepsPerFrame);
        }

        public void Update(double realDelta)
        {
            if (Paused || World.Result != GameResult.InProgress) return;
            int steps = _clock.Advance(realDelta * Speed);
            for (int i = 0; i < steps && World.Result == GameResult.InProgress; i++) World.Tick();
        }
    }
}
