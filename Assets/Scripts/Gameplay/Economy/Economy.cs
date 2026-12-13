using GardenFight.Core;

namespace GardenFight.Gameplay.Economy
{
    /// <summary>Portefeuille de graines. Seul point d'entrée pour gagner ou dépenser de la monnaie.</summary>
    public sealed class SeedWallet
    {
        private readonly EventHub _events;
        public int Seeds { get; private set; }
        public int TotalEarned { get; private set; }
        public int TotalSpent { get; private set; }

        public SeedWallet(int starting, EventHub events) { Seeds = starting; _events = events; }

        public bool CanAfford(int cost) => cost <= Seeds;

        public void Earn(int amount)
        {
            if (amount <= 0) return;
            Seeds += amount; TotalEarned += amount;
            _events.Publish(new SeedsChanged(Seeds, amount));
        }

        public bool TrySpend(int cost)
        {
            if (cost < 0 || cost > Seeds) return false;
            Seeds -= cost; TotalSpent += cost;
            _events.Publish(new SeedsChanged(Seeds, -cost));
            return true;
        }
    }
}
