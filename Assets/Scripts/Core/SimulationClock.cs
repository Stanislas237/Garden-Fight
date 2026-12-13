namespace GardenFight.Core
{
    /// <summary>
    /// Horloge à pas fixe, indépendante du temps réel. Convertit un temps "réel" écoulé
    /// (éventuellement multiplié par la vitesse de jeu) en nombre de pas de simulation à exécuter.
    /// Les règles ne voient jamais que des pas identiques : accélérer ne change que le nombre
    /// de pas exécutés par image, jamais leur contenu ni leur ordre.
    /// </summary>
    public sealed class SimulationClock
    {
        private readonly int _maxStepsPerAdvance;
        private double _accumulator;

        public float FixedStep { get; }

        public SimulationClock(float fixedStep, int maxStepsPerAdvance)
        {
            FixedStep = fixedStep;
            _maxStepsPerAdvance = maxStepsPerAdvance;
        }

        /// <summary>Ajoute du temps et renvoie le nombre de pas à exécuter. Le surplus au-delà du plafond est abandonné.</summary>
        public int Advance(double deltaSeconds)
        {
            if (deltaSeconds <= 0) return 0;
            _accumulator += deltaSeconds;
            int steps = (int)(_accumulator / FixedStep + Tolerance);
            if (steps > _maxStepsPerAdvance)
            {
                steps = _maxStepsPerAdvance;
                _accumulator = 0;
                return steps;
            }
            _accumulator -= steps * (double)FixedStep;
            if (_accumulator < 0) _accumulator = 0;
            return steps;
        }

        private const double Tolerance = 1e-9; // TECH: tolérance d'arrondi flottant
    }
}
