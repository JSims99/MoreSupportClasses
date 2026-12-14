using MoreSupportClasses.Common.Abilities;
using MoreSupportClasses.Common.Shielding;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.UI
{
    internal static class SupportColors
    {
        internal static readonly Color Shield = new Color(225, 195, 105);
    }

    public static class ShieldCombatText
    {
        private static readonly Color AbsorptionColor =
            SupportColors.Shield;

        public static void ShowAbsorption(
            Entity target,
            int amount)
        {
            if (Main.dedServ ||
                target == null ||
                !target.active ||
                amount <= 0)
            {
                return;
            }

            CombatText.NewText(
                target.Hitbox,
                AbsorptionColor,
                amount
            );
        }

        public static void ShowApplication(
            Entity target,
            int amount)
        {
            if (Main.dedServ ||
                target == null ||
                !target.active ||
                amount <= 0)
            {
                return;
            }

            CombatText.NewText(
                target.Hitbox,
                AbsorptionColor,
                $"+{amount}"
            );
        }


        internal static void QueueDoTAbsorption(
            Entity target,
            int amount)
        {
            if (Main.dedServ ||
                target == null ||
                !target.active ||
                amount <= 0)
            {
                return;
            }

            if (target is Player player)
            {
                player.GetModPlayer<ShieldPlayer>()
                    .QueueDoTCombatText(amount);
            }
            else if (target is NPC npc &&
                npc.TryGetGlobalNPC<ShieldNPC>(
                    out var shieldNPC))
            {
                shieldNPC.QueueDoTCombatText(amount);
            }
        }
    }


    internal sealed class ShieldTextAccumulator
    {
        private const ulong DisplayInterval = 30;

        private int pendingDamage;
        private ulong displayTick;

        internal void Add(int amount)
        {
            if (amount <= 0)
                return;

            if (pendingDamage == 0)
            {
                displayTick =
                    Main.GameUpdateCount + DisplayInterval;
            }

            pendingDamage += amount;
        }

        internal void Update(Entity target)
        {
            if (pendingDamage <= 0)
                return;

            if (Main.GameUpdateCount < displayTick)
                return;

            ShieldCombatText.ShowAbsorption(
                target,
                pendingDamage
            );

            Clear();
        }

        internal void Clear()
        {
            pendingDamage = 0;
            displayTick = 0;
        }
    }

    public static class AbilityFeedback
    {
        public static void Show(
            Player player,
            AbilityResult result)
        {
            if (Main.dedServ || player == null || !player.active)
                return;

            string message = result switch
            {
                AbilityResult.OutOfRange =>
                    "Target not in range",

                AbilityResult.InvalidTarget =>
                    "Invalid target",

                AbilityResult.TargetAtFullHealth =>
                    "Target already at full health",

                AbilityResult.OnCooldown =>
                    "Ability on cooldown",

                AbilityResult.MultiplayerUnavailable =>
                    "Ability not enabled in multiplayer yet",

                AbilityResult.InsufficientResource =>
                    "Not enough resources",

                _ => null
            };

            if (message == null)
                return;

            CombatText.NewText(
                player.Hitbox,
                new Color(255, 90, 90),
                message,
                dramatic: true
            );
        }
    }
}
