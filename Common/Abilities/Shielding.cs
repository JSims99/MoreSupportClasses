using MoreSupportClasses.Common.Entities;

using Terraria;
using MoreSupportClasses.Common.Shielding;

namespace MoreSupportClasses.Common.Abilities
{
    public readonly struct ShieldingAbilityStats
    {
        public int BaseShielding { get; }
        public float PercentShielding { get; }
        public float Range { get; }
        public int Duration { get; }

        public ShieldingAbilityStats(
            int baseShielding,
            float range,
            int duration,
            float percentShielding = 0f)
        {
            BaseShielding = baseShielding;
            PercentShielding = percentShielding;
            Range = range;
            Duration = duration;
        }
    }

    public static class ShieldingAbilitySystem
    {
        public static AbilityResult Cast(
            Player caster,
            Entity target,
            ShieldingAbilityStats stats)
        {

            AbilityResult validation = AbilitySystem.ValidateTarget(caster, target, stats.Range);
            if (validation != AbilityResult.Success)
                return validation;

            int baseShielding = AbilitySystem.CalculateBaseEffect(target, stats.BaseShielding, stats.PercentShielding);

            bool applied = ShieldSystem.ApplyShield(
                caster,
                target,
                baseShielding,
                stats.Duration
            );

            return applied
                ? AbilityResult.Success
                : AbilityResult.InvalidTarget;
        }
    }
}
