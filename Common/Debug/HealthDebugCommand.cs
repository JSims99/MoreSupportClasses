
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.Debug
{
    public class HealthDebugCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;

        public override string Command => "healthdebug";

        public override string Usage => "/healthdebug <amount|max>";

        public override string Description =>
            "Sets the player's current health for testing.";

        public override void Action(
            CommandCaller caller,
            string input,
            string[] args)
        {
            if (Main.netMode != NetmodeID.SinglePlayer)
            {
                caller.Reply(
                    "This command is single-player only."
                );

                return;
            }

            Player player = caller.Player;

            if (player.dead)
            {
                caller.Reply("You must be alive.");
                return;
            }

            if (args.Length != 1)
            {
                caller.Reply($"Usage: {Usage}");
                return;
            }

            int health;

            if (args[0].ToLowerInvariant() == "max")
            {
                health = player.statLifeMax2;
            }
            else if (!int.TryParse(args[0], out health))
            {
                caller.Reply("Invalid health amount.");
                return;
            }

            if (health < 1 || health > player.statLifeMax2)
            {
                caller.Reply(
                    $"Health must be between 1 and " +
                    $"{player.statLifeMax2}."
                );

                return;
            }

            player.statLife = health;

            caller.Reply(
                $"Health set to {player.statLife}/" +
                $"{player.statLifeMax2}."
            );
        }
    }
}
