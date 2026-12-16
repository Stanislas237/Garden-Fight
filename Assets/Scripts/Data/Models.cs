using System;
using System.Collections.Generic;
using GardenFight.Core;

namespace GardenFight.Data
{
    public enum Movement { Ground, Air }
    /// <summary>Rotate : le sprite pivote vers sa direction. Flip : miroir gauche/droite seulement (sprites de profil). FlipTilt : miroir + inclinaison limitée vers la hauteur de la cible. None : ne s'oriente jamais (objet symétrique).</summary>
    public enum SpriteOrient { Rotate, Flip, FlipTilt, None }
    public enum AttackType { SingleTarget, Splash, Aura, Slow }
    public enum TargetPriority { First, Last, Strongest, Weakest, Closest }
    public enum CurveInterpolation { Linear, Smoothstep, Step }

    /// <summary>Définition d'un nuisible (une ligne de nuisibles.csv). Conteneur de données : traité comme immuable après chargement, sauf rechargement à chaud.</summary>
    [Serializable]
    public sealed class EnemyDefinition
    {
        public string Id = "";
        public string Name = "";
        public string Description = "";
        public Movement Movement = Movement.Ground;
        public float MaxHp;
        public float Speed;              // cases par seconde
        public int RewardSeeds;
        public int DamageToGoal;         // vies perdues si le nuisible atteint l'objectif
        public float Armor;              // réduction de dégâts [0..1[
        public float SlowResistance;     // 0 = subit tout le ralentissement, 1 = immunisé
        public float RegenPerSecond;
        public string SpawnOnDeathId = "";
        public int SpawnOnDeathCount;
        public float Size;               // taille d'affichage (cases)
        public string ColorHex = "#FFFFFF";
        public SpriteOrient SpriteOrient = SpriteOrient.Rotate;
        public float SpriteFacingDeg;    // direction regardée par le sprite : 0 = droite, 90 = haut, 180 = gauche, 270 = bas
        public int SourceLine;

        public EnemyDefinition Clone() { var c = (EnemyDefinition)MemberwiseClone(); return c; }

        /// <summary>Copie uniquement les valeurs numériques d'équilibrage (rechargement à chaud).</summary>
        public void CopyBalanceValuesFrom(EnemyDefinition o)
        {
            MaxHp = o.MaxHp; Speed = o.Speed; RewardSeeds = o.RewardSeeds; DamageToGoal = o.DamageToGoal;
            Armor = o.Armor; SlowResistance = o.SlowResistance; RegenPerSecond = o.RegenPerSecond;
            SpawnOnDeathCount = o.SpawnOnDeathCount; Size = o.Size; ColorHex = o.ColorHex;
            Name = o.Name; Description = o.Description; SpriteOrient = o.SpriteOrient; SpriteFacingDeg = o.SpriteFacingDeg;
        }
    }

    /// <summary>Définition d'une protection (une ligne de protections.csv).</summary>
    [Serializable]
    public sealed class DefenseDefinition
    {
        public string Id = "";
        public string Name = "";
        public string Description = "";
        public AttackType AttackType = AttackType.SingleTarget;
        public TargetPriority TargetPriority = TargetPriority.First;
        public int Cost;
        public float Damage;
        public float Range;              // en cases
        public float FireRate;           // tirs par seconde
        public float SplashRadius;       // utilisé par Splash
        public int MaxTargets = 1;
        public float SlowFactor;         // fraction de vitesse retirée [0..1[
        public float SlowDuration;
        public float ArmorPierce;        // fraction d'armure ignorée [0..1]
        public bool HitsGround = true;
        public bool HitsAir = true;
        public float Size;
        public string ColorHex = "#FFFFFF";
        public SpriteOrient SpriteOrient = SpriteOrient.Flip;   // comment la protection se tourne vers sa cible
        public float SpriteFacingDeg;                           // direction regardée par le dessin : 0 = droite, 180 = gauche
        public int SourceLine;

        public DefenseDefinition Clone() { return (DefenseDefinition)MemberwiseClone(); }

        public void CopyBalanceValuesFrom(DefenseDefinition o)
        {
            AttackType = o.AttackType; TargetPriority = o.TargetPriority; Cost = o.Cost; Damage = o.Damage;
            Range = o.Range; FireRate = o.FireRate; SplashRadius = o.SplashRadius; MaxTargets = o.MaxTargets;
            SlowFactor = o.SlowFactor; SlowDuration = o.SlowDuration; ArmorPierce = o.ArmorPierce;
            HitsGround = o.HitsGround; HitsAir = o.HitsAir; Size = o.Size; ColorHex = o.ColorHex;
            Name = o.Name; Description = o.Description; SpriteOrient = o.SpriteOrient; SpriteFacingDeg = o.SpriteFacingDeg;
        }
    }

    [Serializable]
    public sealed class WaveGroup
    {
        public string EnemyId = "";
        public int Count;
        public float SpawnInterval;
        public float StartDelay;
        public int SourceLine;
        public WaveGroup Clone() { return (WaveGroup)MemberwiseClone(); }
    }

    [Serializable]
    public sealed class WaveDefinition
    {
        public string Id = "";
        public string Label = "";
        public float PrepTime;           // secondes d'attente avant le lancement automatique de cette vague
        public int ClearBonus;           // graines offertes quand la vague est entièrement vaincue
        public List<WaveGroup> Groups = new List<WaveGroup>();
        public int SourceLine;

        public WaveDefinition Clone()
        {
            var c = (WaveDefinition)MemberwiseClone();
            c.Groups = new List<WaveGroup>();
            foreach (var g in Groups) c.Groups.Add(g.Clone());
            return c;
        }
    }

    public struct DifficultyMultipliers
    {
        public float Hp;
        public float Speed;
        public float Count;
        public float Reward;
    }

    [Serializable]
    public sealed class DifficultyPoint
    {
        public float Wave;               // numéro de vague (1 = première)
        public float Hp = 1f;
        public float Speed = 1f;
        public float Count = 1f;
        public float Reward = 1f;
    }

    /// <summary>Courbe de difficulté pilotée par des points (difficulte.json), interpolée entre les points.</summary>
    public sealed class DifficultyCurve
    {
        public CurveInterpolation Interpolation = CurveInterpolation.Linear;
        public List<DifficultyPoint> Points = new List<DifficultyPoint>();

        public DifficultyCurve Clone()
        {
            var c = new DifficultyCurve { Interpolation = Interpolation };
            foreach (var p in Points) c.Points.Add(new DifficultyPoint { Wave = p.Wave, Hp = p.Hp, Speed = p.Speed, Count = p.Count, Reward = p.Reward });
            return c;
        }

        /// <summary>Multiplicateurs pour un numéro de vague. Avant le premier point / après le dernier : valeur maintenue.</summary>
        public DifficultyMultipliers Evaluate(float wave)
        {
            if (Points.Count == 0) return new DifficultyMultipliers { Hp = 1f, Speed = 1f, Count = 1f, Reward = 1f };
            var first = Points[0];
            var last = Points[Points.Count - 1];
            if (wave <= first.Wave) return From(first);
            if (wave >= last.Wave) return From(last);
            for (int i = 1; i < Points.Count; i++)
            {
                var b = Points[i];
                if (wave > b.Wave) continue;
                var a = Points[i - 1];
                if (Interpolation == CurveInterpolation.Step) return From(a);
                float t = (wave - a.Wave) / (b.Wave - a.Wave);
                if (Interpolation == CurveInterpolation.Smoothstep) t = t * t * (3f - 2f * t);
                return new DifficultyMultipliers
                {
                    Hp = a.Hp + (b.Hp - a.Hp) * t,
                    Speed = a.Speed + (b.Speed - a.Speed) * t,
                    Count = a.Count + (b.Count - a.Count) * t,
                    Reward = a.Reward + (b.Reward - a.Reward) * t,
                };
            }
            return From(last);
        }

        private static DifficultyMultipliers From(DifficultyPoint p) => new DifficultyMultipliers { Hp = p.Hp, Speed = p.Speed, Count = p.Count, Reward = p.Reward };
    }

    public sealed class TerrainDefinition
    {
        public string Id = "";
        public string Name = "";
        public int Width;
        public int Height;
        public List<Cell> Path = new List<Cell>();       // points de passage (cases), segments orthogonaux
        public List<Cell> BlockedCells = new List<Cell>();

        public TerrainDefinition Clone()
        {
            var c = (TerrainDefinition)MemberwiseClone();
            c.Path = new List<Cell>(Path);
            c.BlockedCells = new List<Cell>(BlockedCells);
            return c;
        }
    }

    [Serializable]
    public sealed class GameSettings
    {
        public int StartingSeeds;
        public int StartingLives;
        public bool AutoStartWaves;
        public float SpawnJitter;               // fraction [0..0.5] de variation aléatoire des intervalles d'apparition
        public float FixedStepSeconds;          // pas de la simulation
        public float MaxGameSpeed;
        public int MaxStepsPerFrame;
        public int MaxEnemiesPerWave;
        public float DominanceRatioThreshold;   // seuil du Balance Inspector
        public int BalanceTestBudget;           // graines dépensées par protection lors d'un test d'équilibrage
        public float BalanceTestMaxSeconds;
        public bool TelemetryEnabled;
        public string TelemetryDecimalSeparator = ",";

        public GameSettings Clone() { return (GameSettings)MemberwiseClone(); }
    }

    [Serializable]
    public sealed class ScenarioDefinition
    {
        public string Id = "";
        public string Name = "";
        public int FirstWave = 1;
        public int LastWave = 1;
        public int Seed;
        public int Budget;                      // 0 = utiliser GameSettings.BalanceTestBudget

        public ScenarioDefinition Clone() { return (ScenarioDefinition)MemberwiseClone(); }
    }

    /// <summary>Liste blanche des champs modifiables par le fichier externe placé à côté du build. Elle vient des données figées dans le build, jamais du fichier externe lui-même.</summary>
    [Serializable]
    public sealed class ExternalPolicy
    {
        public List<string> AllowedSettings = new List<string>();
        public List<string> AllowedEnemyFields = new List<string>();
        public List<string> AllowedDefenseFields = new List<string>();

        public ExternalPolicy Clone()
        {
            return new ExternalPolicy
            {
                AllowedSettings = new List<string>(AllowedSettings),
                AllowedEnemyFields = new List<string>(AllowedEnemyFields),
                AllowedDefenseFields = new List<string>(AllowedDefenseFields),
            };
        }
    }

    /// <summary>Ensemble complet des données de jeu, issu des CSV/JSON (ou des ScriptableObjects).</summary>
    public sealed class GameData
    {
        public List<EnemyDefinition> Enemies = new List<EnemyDefinition>();
        public List<DefenseDefinition> Defenses = new List<DefenseDefinition>();
        public List<WaveDefinition> Waves = new List<WaveDefinition>();
        public DifficultyCurve Curve = new DifficultyCurve();
        public GameSettings Settings = new GameSettings();
        public TerrainDefinition Terrain = new TerrainDefinition();
        public List<ScenarioDefinition> Scenarios = new List<ScenarioDefinition>();
        public ExternalPolicy External = new ExternalPolicy();
        public string ContentHash = "";

        private readonly Dictionary<string, EnemyDefinition> _enemyIndex = new Dictionary<string, EnemyDefinition>();
        private readonly Dictionary<string, DefenseDefinition> _defenseIndex = new Dictionary<string, DefenseDefinition>();

        /// <summary>Construit les index par identifiant (le premier doublon gagne ; les doublons sont signalés par le validateur).</summary>
        public void BuildIndex()
        {
            _enemyIndex.Clear();
            _defenseIndex.Clear();
            foreach (var e in Enemies) if (!string.IsNullOrEmpty(e.Id) && !_enemyIndex.ContainsKey(e.Id)) _enemyIndex[e.Id] = e;
            foreach (var d in Defenses) if (!string.IsNullOrEmpty(d.Id) && !_defenseIndex.ContainsKey(d.Id)) _defenseIndex[d.Id] = d;
        }

        public EnemyDefinition GetEnemy(string id) { _enemyIndex.TryGetValue(id ?? "", out var e); return e; }
        public DefenseDefinition GetDefense(string id) { _defenseIndex.TryGetValue(id ?? "", out var d); return d; }

        public GameData Clone()
        {
            var c = new GameData { ContentHash = ContentHash, Curve = Curve.Clone(), Settings = Settings.Clone(), Terrain = Terrain.Clone(), External = External.Clone() };
            foreach (var e in Enemies) c.Enemies.Add(e.Clone());
            foreach (var d in Defenses) c.Defenses.Add(d.Clone());
            foreach (var w in Waves) c.Waves.Add(w.Clone());
            foreach (var s in Scenarios) c.Scenarios.Add(s.Clone());
            c.BuildIndex();
            return c;
        }

        /// <summary>
        /// Rechargement à chaud : recopie les valeurs d'équilibrage de <paramref name="fresh"/> dans les objets déjà
        /// utilisés par une partie en cours. Renvoie false (sans rien modifier) si la structure diffère
        /// (identifiants, vagues, terrain) : un redémarrage de partie est alors nécessaire.
        /// </summary>
        public bool TryApplyLiveValues(GameData fresh, out string note)
        {
            if (!SameIds(Enemies, fresh.Enemies, e => e.Id) || !SameIds(Defenses, fresh.Defenses, d => d.Id))
            {
                note = "Les identifiants de nuisibles/protections ont changé : redémarrez la partie pour appliquer.";
                return false;
            }
            if (Waves.Count != fresh.Waves.Count || Terrain.Width != fresh.Terrain.Width || Terrain.Height != fresh.Terrain.Height || Terrain.Path.Count != fresh.Terrain.Path.Count)
            {
                note = "La structure des vagues ou du terrain a changé : redémarrez la partie pour appliquer.";
                return false;
            }
            for (int i = 0; i < Enemies.Count; i++) Enemies[i].CopyBalanceValuesFrom(fresh.Enemies[i]);
            for (int i = 0; i < Defenses.Count; i++) Defenses[i].CopyBalanceValuesFrom(fresh.Defenses[i]);
            for (int i = 0; i < Waves.Count; i++)
            {
                Waves[i].PrepTime = fresh.Waves[i].PrepTime;
                Waves[i].ClearBonus = fresh.Waves[i].ClearBonus;
            }
            Curve.Interpolation = fresh.Curve.Interpolation;
            Curve.Points.Clear();
            foreach (var p in fresh.Curve.Points) Curve.Points.Add(new DifficultyPoint { Wave = p.Wave, Hp = p.Hp, Speed = p.Speed, Count = p.Count, Reward = p.Reward });
            var keepStep = Settings.FixedStepSeconds; // le pas de simulation ne change jamais en cours de partie
            Settings = fresh.Settings.Clone();
            Settings.FixedStepSeconds = keepStep;
            ContentHash = fresh.ContentHash;
            note = "Valeurs rechargées à chaud.";
            return true;
        }

        private static bool SameIds<T>(List<T> a, List<T> b, Func<T, string> id)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (id(a[i]) != id(b[i])) return false;
            return true;
        }
    }
}
