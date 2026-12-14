
using Terraria;
using MoreSupportClasses.Common.Abilities;

namespace MoreSupportClasses.Content.Priest.Abilities
{
    public static class Benediction
    {
        private static readonly HealingAbilityStats Stats =
            new HealingAbilityStats(
                baseHealing: 0,
                range: 400f,
                percentHealing: 0.10f,
                duration: 600,
                pulseInterval: 60
            );

        public static AbilityResult Cast(Player caster, Entity target)
        {
            return HealingAbilitySystem.Cast(
                caster,
                target,
                Stats
            );
        }
    }
}
