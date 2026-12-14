
using Terraria;
using MoreSupportClasses.Common.Abilities;

namespace MoreSupportClasses.Content.Priest.Abilities
{
    public static class LesserHeal
    {
        private static readonly HealingAbilityStats Stats =
            new HealingAbilityStats(
                baseHealing: 50,
                range: 400f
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
