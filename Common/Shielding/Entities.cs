using MoreSupportClasses.Common.Networking;
using MoreSupportClasses.Common.UI;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;

namespace MoreSupportClasses.Common.Shielding
{
    internal sealed class ShieldState
    {
        internal ShieldCollection Shields { get; private set; }
        internal int PendingAbsorption { get; set; }
        internal bool FullyAbsorbed { get; private set; }
        private ShieldTextAccumulator dotCombatText;

        internal ShieldCollection GetOrCreateShields() => Shields ??= new ShieldCollection();

        internal void PrepareAbsorption(int amount, bool fullyAbsorbed)
        {
            PendingAbsorption = amount;
            FullyAbsorbed = fullyAbsorbed;
        }

        internal void ResetHitState()
        {
            PendingAbsorption = 0;
            FullyAbsorbed = false;
        }

        internal void Update(Entity target)
        {
            ResetHitState();
            dotCombatText?.Update(target);
            if (Shields?.HasShield == true)
                Shields.Update(Main.GameUpdateCount);
        }

        internal void Clear()
        {
            ResetHitState();
            Shields?.Clear();
            dotCombatText?.Clear();
        }

        internal void QueueDoTCombatText(int amount)
        {
            if (amount > 0)
                (dotCombatText ??= new ShieldTextAccumulator()).Add(amount);
        }
    }

    public class ShieldPlayer : ModPlayer
    {
        private ShieldState state;
        public ShieldCollection Shields => state?.Shields;
        public bool FullyAbsorbed => state?.FullyAbsorbed == true;
        public ShieldCollection GetOrCreateShields() => (state ??= new ShieldState()).GetOrCreateShields();
        internal void PrepareAbsorption(int amount, bool fullyAbsorbed) =>
            (state ??= new ShieldState()).PrepareAbsorption(amount, fullyAbsorbed);
        internal void ResetHitState() => state?.ResetHitState();
        internal void QueueDoTCombatText(int amount) => (state ??= new ShieldState()).QueueDoTCombatText(amount);

        public override void ModifyHurt(ref Player.HurtModifiers modifiers) => ResetHitState();
        public override void OnHurt(Player.HurtInfo info)
        {
            if (!ShieldSystem.CanIntercept(Player) || state == null || state.PendingAbsorption <= 0)
                return;
            int absorbed = ShieldSystem.AbsorbDamage(Player, state.PendingAbsorption);
            if (absorbed != state.PendingAbsorption)
                state.ResetHitState();
            else
                state.PendingAbsorption = 0;
        }
        public override void PostHurt(Player.HurtInfo info) => ResetHitState();
        public override void PostUpdate()
        {
            state?.Update(Player);
            if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer)
            {
                ShieldPackets.FlushPlayerHealth();
                ShieldPackets.SendOwnerState();
            }
        }
        public override void UpdateDead() => state?.Clear();
        public override void OnEnterWorld() { state?.Clear(); }
        public override void PlayerConnect() { state?.Clear(); }
        public override void OnRespawn() { state?.Clear(); }
        public override void PlayerDisconnect() { state?.Clear(); }
    }

    public class ShieldNPC : GlobalNPC
    {
        private ShieldState state;
        public override bool InstancePerEntity => true;
        public ShieldCollection Shields => state?.Shields;
        public bool FullyAbsorbed => state?.FullyAbsorbed == true;
        public int PendingAbsorption => state?.PendingAbsorption ?? 0;
        public override bool AppliesToEntity(NPC entity, bool lateInstantiation) => lateInstantiation && entity.friendly;
        public ShieldCollection GetOrCreateShields() => (state ??= new ShieldState()).GetOrCreateShields();
        internal void PrepareAbsorption(int amount, bool fullyAbsorbed) =>
            (state ??= new ShieldState()).PrepareAbsorption(amount, fullyAbsorbed);
        internal void ResetHitState() => state?.ResetHitState();
        internal void QueueDoTCombatText(int amount) => (state ??= new ShieldState()).QueueDoTCombatText(amount);

        public override void ModifyIncomingHit(
            NPC npc,
            ref NPC.HitModifiers modifiers)
        {
            if (!ShieldSystem.CanIntercept(npc))
                return;

            if (!npc.active ||
                !npc.friendly ||
                npc.realLife >= 0)
            {
                return;
            }

            if (Shields?.HasShield != true)
                return;

            if (!ShieldNPCDamageHooks.HealthHookInstalled)
                return;

            modifiers.ModifyHitInfo +=
                new ShieldHitContext(npc).FinalizeHit;
        }

        internal sealed class ShieldHitContext
        {
            internal NPC Target { get; }

            internal int OriginalDamage;
            internal int Absorption;
            internal bool FullyAbsorbed;

            internal ShieldHitContext(NPC target)
            {
                Target = target;
            }

            internal void FinalizeHit(ref NPC.HitInfo hit)
            {
                if (hit.InstantKill || Absorption <= 0)
                    return;

                if (!Target.TryGetGlobalNPC<ShieldNPC>(
                    out var shieldNPC))
                {
                    return;
                }

                hit.SourceDamage = OriginalDamage;

                shieldNPC.PrepareAbsorption(
                    Absorption,
                    FullyAbsorbed
                );
            }
        }

        public override void OnSpawn(NPC npc, IEntitySource source) { state = null; ShieldPackets.Invalidate(npc); }
        public override void PostAI(NPC npc)
        {
            if (!npc.friendly)
                state?.Clear();
            else
                state?.Update(npc);
        }
        public override void OnKill(NPC npc) { state?.Clear(); ShieldPackets.Invalidate(npc); }
    }
}
