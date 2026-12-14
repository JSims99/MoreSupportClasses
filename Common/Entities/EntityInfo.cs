using System;
using Terraria;

namespace MoreSupportClasses.Common.Entities
{
    // Read-only entity information; no input, UI or effect ownership.
    public static class EntityInfo
    {
        public static int GetHealth(Entity target) => target switch
        {
            Player player => player.statLife,
            NPC npc => npc.life,
            _ => 0
        };

        public static int GetMaxHealth(Entity target) => target switch
        {
            Player player => player.statLifeMax2,
            NPC npc => npc.lifeMax,
            _ => 0
        };

        public static int GetMissingHealth(Entity target) =>
            Math.Max(0, GetMaxHealth(target) - GetHealth(target));

        public static bool IsAtFullHealth(Entity target) =>
            GetMaxHealth(target) > 0 && GetHealth(target) >= GetMaxHealth(target);

        // Preserve Terraria's existing player/NPC targeting eligibility.
        public static bool IsAvailable(Entity target) => target switch
        {
            Player player => player.active && !player.dead,
            NPC npc => npc.active,
            _ => false
        };

        // Recipient eligibility independent of the caster's PvP relationship.
        public static bool CanReceiveSupport(Entity target) =>
            IsAvailable(target) && GetHealth(target) > 0 &&
            (target is Player || target is NPC { friendly: true });

        public static Player GetPlayer(int index)
        {
            if (index < 0 || index >= Main.maxPlayers)
                return null;

            Player player = Main.player[index];
            return IsAvailable(player) ? player : null;
        }

        public static NPC GetNPC(int index)
        {
            if (index < 0 || index >= Main.maxNPCs)
                return null;

            NPC npc = Main.npc[index];
            return IsAvailable(npc) ? npc : null;
        }
    }
}
