
using Terraria;
using MoreSupportClasses.Common.Abilities;

namespace MoreSupportClasses.Content.Priest.Abilities
{
    public static class Sanctom
    {
        private static readonly ShieldingAbilityStats Stats =
            new ShieldingAbilityStats(
                baseShielding: 0,
                range: 400f,
                duration: 900,
                percentShielding: 0.25f
            );

        public static AbilityResult Cast(Player caster, Entity target)
        {
            return ShieldingAbilitySystem.Cast(
                caster,
                target,
                Stats
            );
        }
    }
}
