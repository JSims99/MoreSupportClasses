
using Terraria;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.Damage
{
    public class HolyDamageClass : DamageClass
    {
        public override StatInheritanceData GetModifierInheritance(
            DamageClass damageClass)
        {
            // Holy damage is independent of other damage classes
            // for now.
            return StatInheritanceData.None;
        }

        public override bool GetEffectInheritance(
            DamageClass damageClass)
        {
            // Do not automatically inherit effects from
            // other damage classes.
            return false;
        }

        public override bool UseStandardCritCalcs => true;
    }
}
