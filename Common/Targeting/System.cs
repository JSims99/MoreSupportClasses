using MoreSupportClasses.Common.Entities;

using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.Targeting
{
    public class TargetingSystem : ModSystem
    {
        // Describes what kind of entity is currently selected.
        public enum TargetType
        {
            None,
            Player,
            NPC
        }

        // The currently selected target.
        public static TargetType CurrentTargetType { get; private set; }
            = TargetType.None;

        // Index of the selected player or NPC.
        public static int CurrentTargetIndex { get; private set; } = -1;

        public override void PostUpdateEverything()
        {
            // Clear the target if we are not in a world.
            if (Main.dedServ || Main.gameMenu)
            {
                ClearTarget();
                return;
            }

            // Convert the mouse's world position into a point.
            Point mousePosition = Main.MouseWorld.ToPoint();

            Vector2 mouseWorld = mousePosition.ToVector2();
            float closestDistance = float.MaxValue;

            ClearTarget();

            // Check NPCs.
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];

                if (!EntityInfo.IsAvailable(npc))
                    continue;

                if (!npc.Hitbox.Contains(mousePosition))
                    continue;

                float distance = Vector2.DistanceSquared(
                    mouseWorld,
                    npc.Center
                );

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    CurrentTargetType = TargetType.NPC;
                    CurrentTargetIndex = i;
                }
            }

            // Check other players.
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player player = Main.player[i];

                // Don't target inactive, dead, or local players.
                if (!EntityInfo.IsAvailable(player) || i == Main.myPlayer)
                    continue;

                if (!player.Hitbox.Contains(mousePosition))
                    continue;

                float distance = Vector2.DistanceSquared(
                    mouseWorld,
                    player.Center
                );

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    CurrentTargetType = TargetType.Player;
                    CurrentTargetIndex = i;
                }
            }
        }

        public override void OnWorldUnload()
        {
            ClearTarget();
            PartyTargeting.ClearSelection();
        }

        public static void ClearTarget()
        {
            CurrentTargetType = TargetType.None;
            CurrentTargetIndex = -1;
        }
    }
}
