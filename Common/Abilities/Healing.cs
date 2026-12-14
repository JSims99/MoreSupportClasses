using MoreSupportClasses.Common.Entities;

using Terraria;
using MoreSupportClasses.Common.Healing;

namespace MoreSupportClasses.Common.Abilities
{
    public readonly struct HealingAbilityStats
    {
        public int BaseHealing { get; }
        public float PercentHealing { get; }
        public float Range { get; }

        public int Duration { get; }
        public int PulseInterval { get; }

        public bool IsHealingOverTime => Duration > 0;

        public HealingAbilityStats(
            int baseHealing,
            float range,
            float percentHealing = 0f,
            int duration = 0,
            int pulseInterval = 0)
        {
            BaseHealing = baseHealing;
            PercentHealing = percentHealing;
            Range = range;

            Duration = duration;
            PulseInterval = pulseInterval;
        }
    }

    public static class HealingAbilitySystem
    {
        public static AbilityResult Cast(
            Player caster,
            Entity target,
            HealingAbilityStats stats)
        {

            AbilityResult validation = AbilitySystem.ValidateTarget(caster, target, stats.Range);
            if (validation != AbilityResult.Success)
                return validation;

            int baseHealing = AbilitySystem.CalculateBaseEffect(target, stats.BaseHealing, stats.PercentHealing);

            // Healing-over-time abilities.
            if (stats.IsHealingOverTime)
            {
                bool applied =
                    HealOverTime.ApplyEffect(
                        caster,
                        target,
                        baseHealing,
                        stats.Duration,
                        stats.PulseInterval
                    );

                return applied
                    ? AbilityResult.Success
                    : AbilityResult.InvalidTarget;
            }

            // Instant healing abilities.
            if (EntityInfo.IsAtFullHealth(target))
                return AbilityResult.TargetAtFullHealth;

            int healed = HealingSystem.Heal(caster, target, baseHealing);

            return healed > 0
                ? AbilityResult.Success
                : AbilityResult.InvalidTarget;
        }


    }
}
