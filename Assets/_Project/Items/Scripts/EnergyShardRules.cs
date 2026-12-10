namespace GarlicGame.Data
{
    /// <summary>Shard maths, heart-piece style: every N shards = one upgrade. Tested.</summary>
    public static class EnergyShardRules
    {
        public static int Upgrades(int shards, int shardsPerUpgrade) =>
            shards <= 0 || shardsPerUpgrade <= 0 ? 0 : shards / shardsPerUpgrade;

        public static float MaxEnergyBonus(int shards, int shardsPerUpgrade, float energyPerUpgrade) =>
            Upgrades(shards, shardsPerUpgrade) * energyPerUpgrade;

        /// <summary>Shards towards the next upgrade (0 .. shardsPerUpgrade - 1).</summary>
        public static int TowardNext(int shards, int shardsPerUpgrade) =>
            shards <= 0 || shardsPerUpgrade <= 0 ? 0 : shards % shardsPerUpgrade;
    }
}
