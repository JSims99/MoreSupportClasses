using System;
using System.IO;
using System.Collections.Generic;
using MoreSupportClasses.Common.Entities;
using MoreSupportClasses.Common.Shielding;
using MoreSupportClasses.Common.UI;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Kind = MoreSupportClasses.Common.Networking.AbilityPackets.PacketKind;

namespace MoreSupportClasses.Common.Networking
{
    // The server approves grants. The owning player consumes its local copy;
    // the server tracks a bounded mirror for display and report validation.
    // NPC collections are consumed on the server only.
    internal static class ShieldPackets
    {
        private static readonly Dictionary<(bool, int), (int remaining, int capacity, byte warning)> published = new();
        private static readonly Dictionary<(bool, int), (int remaining, int capacity, byte warning)> observed = new();
        private static bool playerHealthDirty;
        private static readonly uint[] grantRevision = new uint[Main.maxPlayers];
        private static readonly (int remaining, int capacity)[] ownerCeiling = new (int, int)[Main.maxPlayers];
        private static uint localRevision;
        private static int sentRemaining = -1, sentCapacity = -1;
        private static byte sentWarning;
        private static ulong nextOwnerState, nextOwnerRefresh;

        private static (bool, int) Key(Entity target) => (target is Player, target.whoAmI);
        private static Entity Resolve(bool player, int index) => player ? (Entity)EntityInfo.GetPlayer(index) : EntityInfo.GetNPC(index);
        internal static bool IsObserver(Entity target) => Main.netMode == NetmodeID.MultiplayerClient &&
            (target is NPC || target is Player p && p.whoAmI != Main.myPlayer);
        internal static int GetTotal(Entity target, bool capacity) => target != null &&
            (Main.netMode == NetmodeID.Server ? published : observed).TryGetValue(Key(target), out var totals)
            ? (capacity ? totals.capacity : totals.remaining) : 0;

        internal static byte GetWarningStage(Entity target)
        {
            if (target == null) return 0;
            if (IsObserver(target))
                return observed.TryGetValue(Key(target), out var display) ? display.warning : (byte)0;
            return ShieldSystem.GetCollection(target)?.GetWarningStage(Main.GameUpdateCount) ?? 0;
        }

        internal static void OnGrant(Entity target, int amount, int duration)
        {
            if (target is Player player)
            {
                int index = player.whoAmI;
                ulong life = ConnectionState.GetLife(index);
                if (life == 0) return;
                uint revision = ++grantRevision[index];
                var previous = ownerCeiling[index];
                ownerCeiling[index] = (previous.remaining + amount, previous.capacity + amount);
                var packet = AbilityPackets.Create(Kind.ShieldGrant);
                packet.Write(life);
                packet.Write(revision);
                packet.Write(amount);
                packet.Write(duration);
                packet.Send(toClient: player.whoAmI);
                PublishTotals(Key(player), ownerCeiling[index].remaining, ownerCeiling[index].capacity,
                    published.TryGetValue(Key(player), out var old) ? old.warning : (byte)0);
            }
            else Publish(target);
            Visual(target, amount, 0, target is Player ? target.whoAmI : -1);
        }

        internal static void ReportAbsorption(int amount, bool dot)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient || amount <= 0) return;
            var packet = AbilityPackets.Create(Kind.ShieldReport);
            packet.Write(ConnectionState.LocalLife);
            packet.Write(localRevision);
            packet.Write(amount);
            packet.Write(dot);
            packet.Send();
            playerHealthDirty = true;
            SendOwnerState(force: true);
        }

        // Report the actual owner collection, including local expiration. Never overwrite
        // the damage-owning collection from a display snapshot.
        internal static void SendOwnerState(bool force = false)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient || localRevision == 0 ||
                !ConnectionState.AcceptLocalLife(ConnectionState.LocalLife)) return;
            var collection = ShieldSystem.GetCollection(Main.LocalPlayer);
            int remaining = collection?.TotalShield ?? 0, capacity = collection?.TotalCapacity ?? 0;
            ulong now = Main.GameUpdateCount;
            byte warning = collection?.GetWarningStage(now) ?? 0;
            if (!force && remaining == sentRemaining && capacity == sentCapacity && warning == sentWarning && now < nextOwnerRefresh) return;
            if (!force && now < nextOwnerState) return;
            sentRemaining = remaining; sentCapacity = capacity; sentWarning = warning; nextOwnerState = now + 6;
            nextOwnerRefresh = now + 120;
            var packet = AbilityPackets.Create(Kind.ShieldOwnerState);
            packet.Write(ConnectionState.LocalLife); packet.Write(localRevision);
            packet.Write(remaining); packet.Write(capacity); packet.Write(warning); packet.Send();
        }

        internal static void ResetOwner()
        {
            localRevision = 0; sentRemaining = sentCapacity = -1; sentWarning = 0;
            nextOwnerState = nextOwnerRefresh = 0; playerHealthDirty = false;
        }

        internal static void ClearObserved() => observed.Clear();

        internal static void FlushPlayerHealth()
        {
            if (!playerHealthDirty) return;
            playerHealthDirty = false;
            if (Main.netMode == NetmodeID.MultiplayerClient && Main.LocalPlayer.active)
                NetMessage.SendData(MessageID.PlayerLifeMana, number: Main.myPlayer);
        }

        internal static void OnNPCAbsorption(NPC npc, int amount, bool dot)
        {
            Publish(npc);
            Visual(npc, amount, dot ? (byte)2 : (byte)1);
            // Send the actual post-hit health via vanilla NPC synchronization.
            npc.netUpdate = true;
        }

        private static void Visual(Entity target, int amount, byte style, int ignore = -1)
        {
            var packet = AbilityPackets.Create(Kind.ShieldVisual);
            packet.Write(target is Player);
            packet.Write((short)target.whoAmI);
            packet.Write(amount);
            packet.Write(style);
            packet.Send(ignoreClient: ignore);
        }

        private static void SendTotals((bool, int) key, int remaining, int capacity, byte warning, int client = -1)
        {
            var packet = AbilityPackets.Create(Kind.ShieldTotals);
            packet.Write(key.Item1);
            packet.Write((short)key.Item2);
            packet.Write(remaining);
            packet.Write(capacity);
            packet.Write(warning);
            packet.Send(toClient: client);
        }

        private static void Publish(Entity target)
        {
            var key = Key(target);
            var collection = ShieldSystem.GetCollection(target);
            int remaining = collection?.TotalShield ?? 0;
            int capacity = collection?.TotalCapacity ?? 0;
            PublishTotals(key, remaining, capacity, collection?.GetWarningStage(Main.GameUpdateCount) ?? 0);
        }

        private static void PublishTotals((bool, int) key, int remaining, int capacity, byte warning)
        {
            if (remaining == 0) warning = 0;
            if (published.TryGetValue(key, out var previous) && previous == (remaining, capacity, warning)) return;
            if (remaining == 0 && !published.ContainsKey(key)) return;
            if (remaining == 0) published.Remove(key);
            else published[key] = (remaining, capacity, warning);
            SendTotals(key, remaining, capacity, warning);
        }

        internal static void SendInitial(int client)
        {
            foreach (var entry in published)
                if (EntityInfo.CanReceiveSupport(Resolve(entry.Key.Item1, entry.Key.Item2)))
                    SendTotals(entry.Key, entry.Value.remaining, entry.Value.capacity, entry.Value.warning, client);
        }

        internal static void Invalidate(Entity target)
        {
            var key = Key(target);
            observed.Remove(key);
            if (Main.netMode == NetmodeID.Server)
            {
                if (target is Player p) { grantRevision[p.whoAmI] = 0; ownerCeiling[p.whoAmI] = default; }
                if (published.Remove(key)) SendTotals(key, 0, 0, 0);
            }
            if (target is Player player && player.whoAmI == Main.myPlayer) playerHealthDirty = false;
        }

        internal static void UpdateServer()
        {
            if (Main.netMode != NetmodeID.Server || published.Count == 0) return;
            // Only tracked recipients, not all world entities. Copy keys because
            // expiration can remove entries. Reuse the scratch list each tick.
            scratch.Clear();
            foreach (var key in published.Keys) scratch.Add(key);
            foreach (var key in scratch)
            {
                Entity target = Resolve(key.Item1, key.Item2);
                if (target == null || !EntityInfo.CanReceiveSupport(target))
                {
                    published.Remove(key);
                    SendTotals(key, 0, 0, 0);
                    continue;
                }
                // Player expiry is reported by its owner, not by a separate server clock.
                if (target is Player) continue;
                ShieldSystem.GetCollection(target)?.Update(Main.GameUpdateCount);
                Publish(target);
            }
        }
        private static readonly List<(bool, int)> scratch = new();

        internal static void Handle(Kind kind, BinaryReader reader, int sender)
        {
            switch (kind)
            {
                case Kind.ShieldGrant when Main.netMode == NetmodeID.MultiplayerClient:
                {
                    ulong life = reader.ReadUInt64();
                    uint revision = reader.ReadUInt32();
                    int amount = reader.ReadInt32(), duration = reader.ReadInt32();
                    if (!ConnectionState.AcceptLocalLife(life) || revision <= localRevision) return;
                    var player = Main.LocalPlayer;
                    if (amount <= 0 || duration <= 0 || !EntityInfo.CanReceiveSupport(player)) return;
                    var collection = ShieldSystem.GetCollection(player, create: true);
                    if (collection == null) return;
                    collection.Update(Main.GameUpdateCount);
                    collection.Add(amount, duration, Main.GameUpdateCount);
                    localRevision = revision;
                    ShieldCombatText.ShowApplication(player, amount);
                    SendOwnerState(force: true);
                    break;
                }
                case Kind.ShieldReport when Main.netMode == NetmodeID.Server:
                {
                    ulong life = reader.ReadUInt64();
                    uint revision = reader.ReadUInt32();
                    int amount = reader.ReadInt32();
                    bool dot = reader.ReadBoolean();
                    Player player = EntityInfo.GetPlayer(sender);
                    if (player == null || life == 0 || ConnectionState.GetLife(sender) != life ||
                        revision == 0 || revision > grantRevision[sender] || amount <= 0) return;
                    // Bound visual reports to the approved outstanding balance. The owner
                    // state packet which follows reconciles capacity and expiration.
                    var ceiling = ownerCeiling[sender];
                    int absorbed = Math.Min(amount, ceiling.remaining);
                    if (absorbed <= 0) return;
                    ownerCeiling[sender] = (ceiling.remaining - absorbed, ceiling.capacity);
                    Visual(player, absorbed, dot ? (byte)2 : (byte)1, sender);
                    break;
                }
                case Kind.ShieldOwnerState when Main.netMode == NetmodeID.Server:
                {
                    ulong life = reader.ReadUInt64();
                    uint revision = reader.ReadUInt32();
                    int remaining = reader.ReadInt32(), capacity = reader.ReadInt32();
                    byte warning = reader.ReadByte();
                    Player player = EntityInfo.GetPlayer(sender);
                    if (player == null || life == 0 || ConnectionState.GetLife(sender) != life ||
                        revision == 0 || revision != grantRevision[sender] || remaining < 0 || capacity < remaining || warning > 2) return;
                    var ceiling = ownerCeiling[sender];
                    // A report can reduce, never increase, the approved shield balance.
                    if (remaining > ceiling.remaining || capacity > ceiling.capacity) return;
                    ownerCeiling[sender] = (remaining, capacity);
                    PublishTotals(Key(player), remaining, capacity, warning);
                    break;
                }
                case Kind.ShieldTotals when Main.netMode == NetmodeID.MultiplayerClient:
                {
                    bool player = reader.ReadBoolean();
                    int index = reader.ReadInt16();
                    int remaining = reader.ReadInt32(), capacity = reader.ReadInt32();
                    byte warning = reader.ReadByte();
                    if (index < 0 || index >= (player ? Main.maxPlayers : Main.maxNPCs) || remaining < 0 || capacity < remaining || warning > 2) return;
                    var key = (player, index);
                    if (remaining == 0) observed.Remove(key);
                    else observed[key] = (remaining, capacity, warning);
                    break;
                }
                case Kind.ShieldVisual when Main.netMode == NetmodeID.MultiplayerClient:
                {
                    bool player = reader.ReadBoolean();
                    int index = reader.ReadInt16(), amount = reader.ReadInt32();
                    byte style = reader.ReadByte();
                    Entity target = Resolve(player, index);
                    if (target == null || amount <= 0) return;
                    if (style == 0) ShieldCombatText.ShowApplication(target, amount);
                    else if (style == 1) ShieldCombatText.ShowAbsorption(target, amount);
                    else if (style == 2) ShieldCombatText.QueueDoTAbsorption(target, amount);
                    break;
                }
            }
        }

        internal static void Clear()
        {
            published.Clear(); observed.Clear(); scratch.Clear();
            Array.Clear(grantRevision, 0, grantRevision.Length);
            Array.Clear(ownerCeiling, 0, ownerCeiling.Length);
            ResetOwner();
        }
    }

    public class ShieldNetworkSystem : ModSystem
    {
        public override void PostUpdateEverything() => ShieldPackets.UpdateServer();
        public override void OnWorldUnload() => ShieldPackets.Clear();
        public override void Unload() => ShieldPackets.Clear();
    }
}
