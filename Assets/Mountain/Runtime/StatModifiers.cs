using UnityEngine;

namespace ProjectMountain
{
    public sealed class StatModifiers
    {
        private readonly GameBalance balance;
        private readonly bool[] found;

        public int FoundCount { get; private set; }
        public float DigVolume => Factor(RelicKind.Gloves);
        public float Speed => Factor(RelicKind.Boots);
        public float Radius => Factor(RelicKind.GiantHand);

        public StatModifiers(GameBalance balance)
        {
            this.balance = balance;
            found = new bool[balance.relics.Length];
        }

        public bool Has(RelicKind kind) => found[(int)kind];

        public bool Collect(RelicKind kind)
        {
            if (Has(kind)) return false;
            found[(int)kind] = true;
            FoundCount++;
            return true;
        }

        private float Factor(RelicKind kind) => Has(kind) ? balance.relics[(int)kind].multiplier : 1;
        public double Bag(double capacity) => capacity * Factor(RelicKind.Pouch);
        public double Sale(double price) => price * Factor(RelicKind.Coin);

        // The glove scales the sphere's volume; the hand independently scales its radius.
        public float DigRadius(float radius) => radius * Radius * Mathf.Pow(DigVolume, 1f / 3f);
    }
}
