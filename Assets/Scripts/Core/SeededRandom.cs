namespace GardenFight.Core
{
    /// <summary>
    /// Générateur pseudo-aléatoire déterministe (xorshift32). Même graine = même séquence,
    /// quelle que soit la plateforme. N'utilise ni System.Random ni UnityEngine.Random.
    /// </summary>
    public sealed class SeededRandom
    {
        private uint _state;

        public SeededRandom(int seed)
        {
            _state = unchecked((uint)seed) ^ 0x9E3779B9u;
            if (_state == 0) _state = 1;
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>Valeur dans [0, 1[.</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

        public float Range(float min, float max) => min + (max - min) * NextFloat();
    }
}
