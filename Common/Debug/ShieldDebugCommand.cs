
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MoreSupportClasses.Common.Shielding;
using MoreSupportClasses.Common.Targeting;

namespace MoreSupportClasses.Common.Debug
{
    public class ShieldDebugCommand : ModCommand
    {
        public override CommandType Type =>
            CommandType.Chat;

        public override string Command =>
            "shielddebug";

        public override string Usage =>
            "/shielddebug [damage]";

        public override string Description =>
            "Tests shield absorption on the current target.";

        public override void Action(
            CommandCaller caller,
            string input,
            string[] args)
        {
            if (Main.netMode != NetmodeID.SinglePlayer)
            {
                caller.Reply(
                    "Single-player debug command only."
                );

                return;
            }

            Entity target =
                TargetResolver.GetAbilityTarget(
                    caller.Player
                );

            if (target == null)
            {
                caller.Reply("Invalid target.");
                return;
            }

            if (args.Length > 0)
            {
                if (!int.TryParse(
                    args[0], out int damage) ||
                    damage <= 0)
                {
                    caller.Reply(Usage);
                    return;
                }

                int absorbed = ShieldSystem.AbsorbDamage(
                    target,
                    damage
                );

                int remainingDamage = damage - absorbed;

                caller.Reply($"Absorbed: {absorbed}");

                caller.Reply(
                    $"Unabsorbed damage: {remainingDamage}"
                );
            }

            caller.Reply(
                $"Shield: {ShieldSystem.GetShield(target)}" +
                $"/{ShieldSystem.GetCapacity(target)}"
            );
        }
    }
}
