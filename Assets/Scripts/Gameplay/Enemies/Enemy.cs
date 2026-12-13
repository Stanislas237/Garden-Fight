using GardenFight.Core;
using GardenFight.Data;

namespace GardenFight.Gameplay.Enemies
{
    /// <summary>Instance d'un nuisible en jeu (recyclée par <see cref="EnemyPool"/>).</summary>
    public sealed class Enemy
    {
        public int UniqueId;
        public EnemyDefinition Def;
        public int WaveIndex;
        public float Hp, MaxHp, BaseSpeed;
        public int RewardSeeds;
        public float HpMult, SpeedMult, RewardMult;
        public float Distance;
        public Vec2 Position;
        public float SlowFactor, SlowRemaining;
        public int SlowSource = -1;
        public int KilledBy = -1;
        public bool ReachedGoal;

        public bool Alive => Hp > 0f && !ReachedGoal;
        public bool IsSlowed => SlowRemaining > 0f;

        public float EffectiveSpeed => IsSlowed ? BaseSpeed * (1f - SlowFactor * (1f - Def.SlowResistance)) : BaseSpeed;

        public void Reset(int id, EnemyDefinition def, int waveIndex, float distance, DifficultyMultipliers m)
        {
            UniqueId = id; Def = def; WaveIndex = waveIndex;
            HpMult = m.Hp; SpeedMult = m.Speed; RewardMult = m.Reward;
            MaxHp = def.MaxHp * m.Hp; Hp = MaxHp;
            BaseSpeed = def.Speed * m.Speed;
            RewardSeeds = (int)System.Math.Round(def.RewardSeeds * m.Reward, System.MidpointRounding.AwayFromZero);
            Distance = distance; SlowFactor = 0f; SlowRemaining = 0f; SlowSource = -1; KilledBy = -1; ReachedGoal = false;
        }

        /// <summary>Applique des dégâts après armure. Renvoie les dégâts réellement retirés (jamais plus que les PV restants).</summary>
        public float TakeDamage(float raw, float armorPierce)
        {
            float reduction = Def.Armor * (1f - armorPierce);
            float applied = raw * (1f - reduction);
            if (applied > Hp) applied = Hp;
            if (applied < 0f) applied = 0f;
            Hp -= applied;
            return applied;
        }

        public void ApplySlow(float factor, float duration, int sourceDefense)
        {
            if (factor >= SlowFactor || !IsSlowed) { SlowFactor = factor; SlowSource = sourceDefense; }
            if (duration > SlowRemaining) SlowRemaining = duration;
        }
    }

    public sealed class EnemyPool
    {
        private readonly System.Collections.Generic.Stack<Enemy> _free = new System.Collections.Generic.Stack<Enemy>();
        public Enemy Rent() => _free.Count > 0 ? _free.Pop() : new Enemy();
        public void Return(Enemy e) { _free.Push(e); }
    }
}
