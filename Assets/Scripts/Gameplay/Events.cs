using GardenFight.Core;
using GardenFight.Gameplay.Defenses;
using GardenFight.Gameplay.Enemies;

namespace GardenFight.Gameplay
{
    public enum GameResult { InProgress, Victory, Defeat }

    // Événements typés. Les références Enemy ne sont valides que pendant la publication (objets recyclés).
    public readonly struct EnemySpawned { public readonly Enemy Enemy; public EnemySpawned(Enemy e) { Enemy = e; } }
    public readonly struct EnemyKilled { public readonly Enemy Enemy; public readonly int Reward; public readonly int KillerDefense; public EnemyKilled(Enemy e, int r, int k) { Enemy = e; Reward = r; KillerDefense = k; } }
    public readonly struct EnemyLeaked { public readonly Enemy Enemy; public readonly int LivesLost; public EnemyLeaked(Enemy e, int l) { Enemy = e; LivesLost = l; } }
    public readonly struct DamageDealt { public readonly int DefenseIndex; public readonly int WaveIndex; public readonly float Amount; public readonly Vec2 Position; public DamageDealt(int d, int w, float a, Vec2 p) { DefenseIndex = d; WaveIndex = w; Amount = a; Position = p; } }
    public readonly struct DefenseFired { public readonly DefenseInstance Defense; public readonly Vec2 From; public readonly Vec2 To; public readonly int TargetCount; public DefenseFired(DefenseInstance d, Vec2 f, Vec2 t, int n) { Defense = d; From = f; To = t; TargetCount = n; } }
    public readonly struct DefensePlaced { public readonly DefenseInstance Defense; public DefensePlaced(DefenseInstance d) { Defense = d; } }
    public readonly struct WaveStarted { public readonly int WaveIndex; public readonly string WaveId; public readonly float Level; public WaveStarted(int i, string id, float level) { WaveIndex = i; WaveId = id; Level = level; } }
    /// <summary>Un projectile de zone atterrit (les effets s'appliquent à cet instant).</summary>
    public readonly struct ProjectileLanded { public readonly int DefenseIndex; public readonly Vec2 Position; public readonly float Radius; public ProjectileLanded(int d, Vec2 p, float r) { DefenseIndex = d; Position = p; Radius = r; } }
    public readonly struct WaveCleared { public readonly int WaveIndex; public readonly string WaveId; public readonly int Bonus; public WaveCleared(int i, string id, int b) { WaveIndex = i; WaveId = id; Bonus = b; } }
    public readonly struct SeedsChanged { public readonly int Seeds; public readonly int Delta; public SeedsChanged(int s, int d) { Seeds = s; Delta = d; } }
    public readonly struct LivesChanged { public readonly int Lives; public LivesChanged(int l) { Lives = l; } }
    public readonly struct GameEnded { public readonly GameResult Result; public GameEnded(GameResult r) { Result = r; } }
}
