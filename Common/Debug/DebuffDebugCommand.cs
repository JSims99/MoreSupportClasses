
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MoreSupportClasses.Common.Targeting;

namespace MoreSupportClasses.Common.Debug
{
    public class DebuffDebugCommand : ModCommand
    {
        public override CommandType Type =>
            CommandType.Chat;

        public override string Command =>
            "debuffdebug";

        public override string Usage =>
            "/debuffdebug <debuff|clear|list> [seconds]";

        public override string Description =>
            "Applies test debuffs to the selected target.";

        private static readonly Dictionary<string, int>
            Debuffs = new(StringComparer.OrdinalIgnoreCase)
        {
            ["fire"] = BuffID.OnFire,
            ["poison"] = BuffID.Poisoned,
            ["venom"] = BuffID.Venom,
            ["frostburn"] = BuffID.Frostburn,
            ["cursed"] = BuffID.CursedInferno,
            ["bleeding"] = BuffID.Bleeding,
            ["ichor"] = BuffID.Ichor
        };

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

            if (args.Length == 0)
            {
                caller.Reply(Usage);
                return;
            }

            if (args[0].Equals(
                "list",
                StringComparison.OrdinalIgnoreCase))
            {
                caller.Reply(
                    "Available debuffs: " +
                    string.Join(", ", Debuffs.Keys)
                );

                return;
            }

            Entity target =
                TargetResolver.GetAbilityTarget(
                    caller.Player
                );

            if (target == null ||
                !TargetValidation.IsValidFriendlyTarget(
                    caller.Player,
                    target
                ))
            {
                caller.Reply("Invalid friendly target.");
                return;
            }

            if (args[0].Equals(
                "clear",
                StringComparison.OrdinalIgnoreCase))
            {
                foreach (int id in Debuffs.Values)
                {
                    if (target is Player player)
                    {
                        player.ClearBuff(id);
                    }
                    else if (target is NPC npc)
                    {
                        int index = npc.FindBuffIndex(id);

                        if (index >= 0)
                            npc.DelBuff(index);
                    }
                }

                caller.Reply("Test debuffs cleared.");
                return;
            }

            if (!Debuffs.TryGetValue(
                args[0],
                out int buffID))
            {
                caller.Reply(
                    "Unknown debuff. " +
                    "Use /debuffdebug list."
                );

                return;
            }

            int seconds = 10;

            if (args.Length > 1 &&
                (!int.TryParse(args[1], out seconds) ||
                seconds < 1 ||
                seconds > 3600))
            {
                caller.Reply(
                    "Duration must be between " +
                    "1 and 3600 seconds."
                );

                return;
            }

            int duration = seconds * 60;

            if (target is Player targetPlayer)
            {
                targetPlayer.AddBuff(buffID, duration);

                caller.Reply(
                    targetPlayer.HasBuff(buffID)
                        ? $"Applied {args[0]} to " +
                          $"{targetPlayer.name}."
                        : "Player is immune to this debuff."
                );
            }
            else if (target is NPC targetNPC)
            {
                targetNPC.AddBuff(buffID, duration);

                caller.Reply(
                    targetNPC.HasBuff(buffID)
                        ? $"Applied {args[0]} to " +
                          $"{targetNPC.FullName}."
                        : "NPC is immune to this debuff."
                );
            }
        }
    }
}
