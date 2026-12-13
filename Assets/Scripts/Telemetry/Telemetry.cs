using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using GardenFight.Gameplay;

namespace GardenFight.Telemetry
{
    public sealed class TelemetryRow
    {
        public string GameId, Terrain, WaveId, DefensesUsed, Result;
        public double TimeSeconds;
        public int Spawned, Killed, Leaked, SeedsEarned, SeedsSpent;
        public float Damage;
    }

    /// <summary>Format CSV ouvrable dans Excel (UTF-8 avec BOM, séparateur ';', décimale configurable).</summary>
    public static class TelemetryCsv
    {
        public const string Header = "partie_id;terrain;vague_id;temps_s;nuisibles_apparus;nuisibles_elimines;nuisibles_arrives;graines_gagnees;graines_depensees;protections_utilisees;degats_infliges;resultat";

        public static string FormatRow(TelemetryRow r, string decimalSeparator)
        {
            string F(double v) => v.ToString("0.00", CultureInfo.InvariantCulture).Replace(".", decimalSeparator);
            return string.Join(";", r.GameId, r.Terrain, r.WaveId, F(r.TimeSeconds), r.Spawned, r.Killed, r.Leaked, r.SeedsEarned, r.SeedsSpent, r.DefensesUsed, F(r.Damage), r.Result);
        }

        public static void Append(string path, IEnumerable<TelemetryRow> rows, string decimalSeparator)
        {
            bool isNew = !File.Exists(path);
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            if (isNew) sb.AppendLine(Header);
            foreach (var r in rows) sb.AppendLine(FormatRow(r, decimalSeparator));
            File.AppendAllText(path, sb.ToString(), new UTF8Encoding(isNew));
        }
    }

    /// <summary>
    /// Écoute les événements du monde de jeu et produit une ligne par vague vaincue, plus une ligne "TOTAL" en fin de partie.
    /// Les graines gagnées/dépensées sont celles écoulées depuis la ligne précédente.
    /// </summary>
    public sealed class TelemetryRecorder
    {
        private readonly BattleWorld _world;
        private readonly string _gameId;
        private readonly Dictionary<int, int[]> _perWave = new Dictionary<int, int[]>(); // 0 spawned,1 killed,2 leaked
        private readonly Dictionary<int, float> _damage = new Dictionary<int, float>();
        private int _lastEarned, _lastSpent;
        private float _totalDamage;
        public readonly List<TelemetryRow> Rows = new List<TelemetryRow>();

        public TelemetryRecorder(BattleWorld world, string gameId)
        {
            _world = world; _gameId = gameId;
            var ev = world.Events;
            ev.Subscribe<EnemySpawned>(e => Counter(e.Enemy.WaveIndex)[0]++);
            ev.Subscribe<EnemyKilled>(e => Counter(e.Enemy.WaveIndex)[1]++);
            ev.Subscribe<EnemyLeaked>(e => Counter(e.Enemy.WaveIndex)[2]++);
            ev.Subscribe<DamageDealt>(e => { _damage.TryGetValue(e.WaveIndex, out var v); _damage[e.WaveIndex] = v + e.Amount; _totalDamage += e.Amount; });
            ev.Subscribe<WaveCleared>(e => Emit(_world.Data.Waves[e.WaveIndex].Id, e.WaveIndex, "EnCours"));
            ev.Subscribe<GameEnded>(e => Emit("TOTAL", -1, e.Result == GameResult.Victory ? "Victoire" : "Defaite"));
        }

        private int[] Counter(int wave) { if (!_perWave.TryGetValue(wave, out var c)) { c = new int[3]; _perWave[wave] = c; } return c; }

        private void Emit(string waveId, int waveIndex, string result)
        {
            int spawned, killed, leaked; float dmg;
            if (waveIndex >= 0) { var c = Counter(waveIndex); spawned = c[0]; killed = c[1]; leaked = c[2]; _damage.TryGetValue(waveIndex, out dmg); }
            else { spawned = _world.Spawned; killed = _world.Killed; leaked = _world.Leaked; dmg = _totalDamage; }
            Rows.Add(new TelemetryRow
            {
                GameId = _gameId, Terrain = _world.Data.Terrain.Id, WaveId = waveId, TimeSeconds = _world.Time,
                Spawned = spawned, Killed = killed, Leaked = leaked,
                SeedsEarned = _world.Wallet.TotalEarned - _lastEarned, SeedsSpent = _world.Wallet.TotalSpent - _lastSpent,
                DefensesUsed = DefensesUsed(), Damage = dmg, Result = result,
            });
            _lastEarned = _world.Wallet.TotalEarned; _lastSpent = _world.Wallet.TotalSpent;
        }

        private string DefensesUsed()
        {
            var counts = new SortedDictionary<string, int>();
            foreach (var d in _world.Defenses) { counts.TryGetValue(d.Def.Id, out int n); counts[d.Def.Id] = n + 1; }
            var parts = new List<string>();
            foreach (var kv in counts) parts.Add(kv.Key + "x" + kv.Value);
            return string.Join("|", parts);
        }
    }
}
