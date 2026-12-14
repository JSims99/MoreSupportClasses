using MoreSupportClasses.Common.Entities;

using System;
using Terraria;
using Terraria.ID;
using MoreSupportClasses.Common.Networking;
using MoreSupportClasses.Common.Players;

namespace MoreSupportClasses.Common.Healing
{
    public static class HealingSystem
    {
        public static int CalculateHealing(
            Player caster,
            int baseHealing)
        {
            SupportPlayer supportPlayer =
                caster.GetModPlayer<SupportPlayer>();

            return supportPlayer.CalculateHealing(baseHealing);
        }

        public static int Heal(Player caster, Entity target, int baseHealing)
        {
            return ApplyHealing(target, CalculateHealing(caster, baseHealing));
        }

        public static int ApplyHealing(Entity target, int healing)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || !EntityInfo.CanReceiveSupport(target))
                return 0;

            if (healing <= 0) return 0;
            if (Main.netMode == NetmodeID.Server && target is Player recipient)
            {
                if (ConnectionState.GetLife(recipient.whoAmI) == 0) return 0;
                AbilityPackets.SendPlayerHeal(recipient, healing);
                return healing; // Recipient clamps to actual missing health.
            }

            int actual = Math.Min(healing, EntityInfo.GetMissingHealth(target));
            if (actual <= 0)
                return 0;

            if (target is Player player)
            {
                player.statLife += actual;
                player.HealEffect(actual);
            }
            else if (target is NPC npc)
            {
                npc.life += actual;
                npc.HealEffect(actual);
                if (Main.netMode == NetmodeID.Server)
                    npc.netUpdate = true;
            }
            else return 0;

            return actual;
        }
    }
}
