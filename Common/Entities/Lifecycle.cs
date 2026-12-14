using MoreSupportClasses.Common.Networking;
using MoreSupportClasses.Common.Healing;
using MoreSupportClasses.Common.Targeting;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.Entities
{
    // Invalidate effects and local selection before a recipient begins a new life.
    internal static class EntityLifecycle
    {
        internal static void Invalidate(Entity target)
        {
            HealOverTime.RemoveRecipient(target);
            ShieldPackets.Invalidate(target);
            if (target is Player lifecyclePlayer) ConnectionState.Invalidate(lifecyclePlayer);
            if (target is Player player && PartyTargeting.IsSelectedPlayer(player.whoAmI) ||
                target is NPC npc && PartyTargeting.IsSelectedNPC(npc.whoAmI))
                PartyTargeting.ClearSelection();
        }
    }

    public class SupportEntityPlayer : ModPlayer
    {
        private bool deathHandled;
        public override void OnEnterWorld() { deathHandled = false; EntityLifecycle.Invalidate(Player); }
        public override void PlayerConnect() { deathHandled = false; EntityLifecycle.Invalidate(Player); }
        public override void OnRespawn() { deathHandled = false; EntityLifecycle.Invalidate(Player); }
        public override void PlayerDisconnect() { deathHandled = false; EntityLifecycle.Invalidate(Player); }
        public override void UpdateDead()
        {
            if (deathHandled) return;
            deathHandled = true;
            EntityLifecycle.Invalidate(Player);
        }
    }

    public class SupportEntityNPC : GlobalNPC
    {
        public override void OnSpawn(NPC npc, IEntitySource source) => EntityLifecycle.Invalidate(npc);
        public override void OnKill(NPC npc) => EntityLifecycle.Invalidate(npc);
    }
}
