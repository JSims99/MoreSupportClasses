using System;
using System.Collections.Generic;
using Terraria.ModLoader;
using MoreSupportClasses.Common.Damage;

namespace MoreSupportClasses.Common.Players
{
    public class SupportPlayer : ModPlayer
    {
        public const int MaxClassSlots = 2;

        private readonly HashSet<SupportClass> activeClasses = new();

        // Healing bonus expressed as a percentage.
        public float HealingPowerBonus { get; private set; }

        // Damage bonuses stored by damage type.
        private readonly Dictionary<SupportDamageType, float>
            damageBonuses = new();

        public override void ResetEffects()
        {
            activeClasses.Clear();

            HealingPowerBonus = 0f;
            ShieldPowerBonus = 0f;
            damageBonuses.Clear();
        }

        public void RegisterClass(SupportClass supportClass)
        {
            activeClasses.Add(supportClass);
        }

        public bool HasClass(SupportClass supportClass)
        {
            return activeClasses.Contains(supportClass);
        }

        public void AddHealingBonus(float bonus)
        {
            HealingPowerBonus += bonus;
        }


        public void AddShieldBonus(float bonus)
        {
            ShieldPowerBonus += bonus;
        }

        public int CalculateShielding(int baseShielding)
        {
            return ScaleSupportEffect(baseShielding, ShieldPowerBonus);
        }

        public float ShieldPowerBonus { get; private set; }

        public void AddDamageBonus(
            SupportDamageType damageType,
            float bonus)
        {
            if (!damageBonuses.ContainsKey(damageType))
            {
                damageBonuses[damageType] = 0f;
            }

            damageBonuses[damageType] += bonus;
        }

        public override void PostUpdateEquips()
        {
            Player.GetDamage<HolyDamageClass>() +=
                GetDamageBonus(SupportDamageType.Holy);
        }

        public float GetDamageBonus(SupportDamageType damageType)
        {
            return damageBonuses.TryGetValue(
                damageType,
                out float bonus)
                ? bonus
                : 0f;
        }

        public int CalculateHealing(int baseHealing)
        {
            return ScaleSupportEffect(baseHealing, HealingPowerBonus);
        }

        private static int ScaleSupportEffect(int amount, float bonus)
        {
            return Math.Max(0, (int)MathF.Ceiling(amount * (1f + bonus)));
        }

        public int CalculateDamage(
            int baseDamage,
            SupportDamageType damageType)
        {
            float bonus = GetDamageBonus(damageType);

            return (int)MathF.Round(
                baseDamage * (1f + bonus)
            );
        }
    }

    public enum SupportClass
    {
        Priest,
        Medic //Placeholder for future support classes.
    }
}
