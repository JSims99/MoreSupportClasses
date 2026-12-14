using MoreSupportClasses.Common.Networking;
using MoreSupportClasses.Common.Entities;
using MoreSupportClasses.Common.UI;

using Terraria;
using Terraria.ID;
using MoreSupportClasses.Common.Players;

namespace MoreSupportClasses.Common.Shielding
{
    public static class ShieldSystem
    {
        internal static ShieldCollection GetCollection(
            Entity target,
            bool create = false)
        {
            if (!EntityInfo.CanReceiveSupport(target))
                return null;

            if (target is Player player)
            {

                ShieldPlayer shieldPlayer =
                    player.GetModPlayer<ShieldPlayer>();

                return create
                    ? shieldPlayer.GetOrCreateShields()
                    : shieldPlayer.Shields;
            }

            if (target is NPC npc)
            {
                if (!npc.TryGetGlobalNPC<ShieldNPC>(
                    out var shieldNPC))
                {
                    return null;
                }

                return create
                    ? shieldNPC.GetOrCreateShields()
                    : shieldNPC.Shields;
            }

            return null;
        }

        public static int CalculateShielding(
            Player caster,
            int baseShielding)
        {
            return caster
                .GetModPlayer<SupportPlayer>()
                .CalculateShielding(baseShielding);
        }

        public static bool ApplyShield(
            Player caster,
            Entity target,
            int baseShielding,
            int duration)
        {
            int amount = CalculateShielding(
                caster,
                baseShielding
            );

            return ApplyCalculatedShield(
                target,
                amount,
                duration
            );
        }

        public static bool ApplyCalculatedShield(
            Entity target,
            int amount,
            int duration)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return false;

            if (amount <= 0 || duration <= 0)
                return false;
            if (Main.netMode == NetmodeID.Server && target is Player recipient &&
                ConnectionState.GetLife(recipient.whoAmI) == 0) return false;

            ShieldCollection shields =
                GetCollection(target, create: true);

            if (shields == null)
                return false;

            shields.Update(Main.GameUpdateCount);

            shields.Add(
                amount,
                duration,
                Main.GameUpdateCount
            );

            if (Main.netMode == NetmodeID.Server)
            {
                ShieldPackets.OnGrant(target, amount, duration);
            }
            else
                ShieldCombatText.ShowApplication(target, amount);

            return true;
        }

        public static int GetShield(Entity target)
        {
            if (!EntityInfo.CanReceiveSupport(target)) return 0;
            return (ShieldPackets.IsObserver(target) || Main.netMode == NetmodeID.Server && target is Player) ? ShieldPackets.GetTotal(target, false) : GetCollection(target)?.TotalShield ?? 0;
        }

        public static int GetCapacity(Entity target)
        {
            if (!EntityInfo.CanReceiveSupport(target)) return 0;
            return (ShieldPackets.IsObserver(target) || Main.netMode == NetmodeID.Server && target is Player) ? ShieldPackets.GetTotal(target, true) : GetCollection(target)?.TotalCapacity ?? 0;
        }

        public static int AbsorbDamage(
            Entity target,
            int incomingDamage,
            bool damageOverTime = false)
        {
            if (!CanIntercept(target))
                return 0;

            ShieldCollection shields = GetCollection(target);

            if (shields?.HasShield != true)
                return 0;

            shields.Update(Main.GameUpdateCount);

            int absorbed = shields.AbsorbDamage(
                incomingDamage
            );

            if (absorbed > 0)
            {
                if (Main.netMode == NetmodeID.Server)
                {
                    ShieldPackets.OnNPCAbsorption((NPC)target, absorbed, damageOverTime);
                }
                else if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    ShieldPackets.ReportAbsorption(absorbed, damageOverTime);
                }
                if (damageOverTime)
                {
                    ShieldCombatText.QueueDoTAbsorption(
                        target,
                        absorbed
                    );
                }
                else
                {
                    ShieldCombatText.ShowAbsorption(
                        target,
                        absorbed
                    );
                }
            }

            return absorbed;
        }

        // Player damage is evaluated only by the owning client. NPC damage is
        // evaluated only by the server (or the single-player simulation).
        internal static bool CanIntercept(Entity target) => Main.netMode == NetmodeID.SinglePlayer ||
            (target is Player player && Main.netMode == NetmodeID.MultiplayerClient && player.whoAmI == Main.myPlayer) ||
            (target is NPC && Main.netMode == NetmodeID.Server);

        public static void ClearShields(Entity target)
        {
            GetCollection(target)?.Clear();
        }
    }
}
