using MoreSupportClasses.Common.UI;
using MoreSupportClasses.Common.Networking;
using Terraria.ID;
using Terraria;
using System;
using MoreSupportClasses.Common.Entities;
using MoreSupportClasses.Common.Targeting;
using MoreSupportClasses.Common.Players;
using MoreSupportClasses.Content.Priest.Abilities;

namespace MoreSupportClasses.Common.Abilities
{
    public enum AbilitySlot
    {
        Slot1,
        Slot2,
        Slot3,
        Slot4
    }

    public static class AbilitySystem
    {
        public static void ActivateSlot(
            Player caster,
            AbilitySlot slot)
        {
            if (Main.netMode == NetmodeID.Server || !EntityInfo.IsAvailable(caster) || caster.whoAmI != Main.myPlayer)
                return;

            SupportPlayer supportPlayer =
                caster.GetModPlayer<SupportPlayer>();

            if (supportPlayer.HasClass(SupportClass.Priest))
            {
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    if (slot == AbilitySlot.Slot4)
                        return;
                    if (slot != AbilitySlot.Slot1 && slot != AbilitySlot.Slot2 && slot != AbilitySlot.Slot3)
                    {
                        AbilityFeedback.Show(caster, AbilityResult.MultiplayerUnavailable);
                        return;
                    }
                    AbilityPackets.RequestCast(slot, TargetResolver.GetAbilityTarget(caster));
                    return;
                }
                ActivatePriestAbility(caster, slot);
            }
        }

        internal static AbilityResult ValidateTarget(Player caster, Entity target, float range)
        {
            if (!TargetValidation.IsValidFriendlyTarget(caster, target))
                return AbilityResult.InvalidTarget;
            return TargetValidation.IsWithinRange(caster, target, range)
                ? AbilityResult.Success : AbilityResult.OutOfRange;
        }

        internal static int CalculateBaseEffect(Entity target, int flat, float percent)
        {
            return flat + (int)MathF.Ceiling(EntityInfo.GetMaxHealth(target) * percent);
        }

        private static void ActivatePriestAbility(
            Player caster,
            AbilitySlot slot)
        {
            if (slot != AbilitySlot.Slot1 && slot != AbilitySlot.Slot2 && slot != AbilitySlot.Slot3)
                return;
            Entity target = TargetResolver.GetAbilityTarget(caster);
            AbilityResult result;

            switch (slot)
            {
                case AbilitySlot.Slot1:
                    result = LesserHeal.Cast(caster, target);
                    break;

                case AbilitySlot.Slot2:
                    result = Benediction.Cast(caster, target);
                    break;
                case AbilitySlot.Slot3:
                    result = Sanctom.Cast(caster, target);
                    break;

                default:
                    // No ability assigned to this slot.
                    return;
            }

            AbilityFeedback.Show(caster, result);
        }
    }

    public enum AbilityResult
    {
        Success,
        OutOfRange,
        InvalidTarget,
        TargetAtFullHealth,
        OnCooldown,
        InsufficientResource,
        MultiplayerUnavailable
    }
}
