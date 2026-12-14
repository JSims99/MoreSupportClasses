
using System;
using System.Collections.Generic;

namespace MoreSupportClasses.Common.Shielding
{
    public sealed class ShieldCollection
    {
        private struct ShieldEffect
        {
            public int Remaining;
            public int Capacity;
            public ulong ExpirationTick;
        }

        private readonly List<ShieldEffect> effects = new();

        public int TotalShield { get; private set; }
        public int TotalCapacity { get; private set; }

        public bool HasShield => TotalShield > 0;

        // Visual only: 0 = steady, 1 = expiring within 5s, 2 = within 2s.
        // Effects are sorted by expiration. Ignore already expired entries.
        internal byte GetWarningStage(ulong now)
        {
            foreach (ShieldEffect effect in effects)
            {
                if (effect.Remaining <= 0 || effect.ExpirationTick <= now)
                    continue;
                ulong remaining = effect.ExpirationTick - now;
                return remaining <= 120 ? (byte)2 : remaining <= 300 ? (byte)1 : (byte)0;
            }
            return 0;
        }

        public void Add(
            int amount,
            int duration,
            ulong currentTick)
        {
            if (amount <= 0 || duration <= 0)
                return;

            ShieldEffect effect = new ShieldEffect
            {
                Remaining = amount,
                Capacity = amount,
                ExpirationTick =
                    currentTick + (ulong)duration
            };

            // Keep effects ordered by expiration.
            int index = effects.Count;

            while (index > 0 &&
                effects[index - 1].ExpirationTick >
                effect.ExpirationTick)
            {
                index--;
            }

            effects.Insert(index, effect);

            TotalShield += amount;
            TotalCapacity += amount;
        }

        public int AbsorbDamage(int incomingDamage)
        {
            if (incomingDamage <= 0 || !HasShield)
                return 0;

            int remainingDamage = incomingDamage;

            while (remainingDamage > 0 &&
                effects.Count > 0)
            {
                ShieldEffect effect = effects[0];

                int absorbed = Math.Min(
                    remainingDamage,
                    effect.Remaining
                );

                effect.Remaining -= absorbed;
                remainingDamage -= absorbed;

                TotalShield -= absorbed;

                if (effect.Remaining <= 0)
                {
                    TotalCapacity -= effect.Capacity;
                    effects.RemoveAt(0);
                }
                else
                {
                    effects[0] = effect;
                }
            }

            return incomingDamage - remainingDamage;
        }

        public void Update(ulong currentTick)
        {
            while (effects.Count > 0 &&
                effects[0].ExpirationTick <= currentTick)
            {
                ShieldEffect effect = effects[0];

                TotalShield -= effect.Remaining;
                TotalCapacity -= effect.Capacity;

                effects.RemoveAt(0);
            }
        }

        public void Clear()
        {
            effects.Clear();

            TotalShield = 0;
            TotalCapacity = 0;
        }
    }
}
