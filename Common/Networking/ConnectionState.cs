using System;
using System.IO;
using MoreSupportClasses.Common.Entities;
using MoreSupportClasses.Common.Healing;
using MoreSupportClasses.Common.Shielding;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Kind = MoreSupportClasses.Common.Networking.AbilityPackets.PacketKind;

namespace MoreSupportClasses.Common.Networking
{
    internal static class ConnectionState
    {
        private static readonly ulong[] lives = new ulong[Main.maxPlayers];
        private static readonly ulong[] lastRequest = new ulong[Main.maxPlayers];
        private static readonly bool[] requested = new bool[Main.maxPlayers];
        private static readonly int[] mana = new int[Main.maxPlayers];
        private static readonly int[] maxMana = new int[Main.maxPlayers];
        private static readonly ulong[] lastMana = new ulong[Main.maxPlayers];
        private static readonly bool[] hasMana = new bool[Main.maxPlayers];
        private static ulong nextRequest, nextMana, nextManaRefresh;
        private static bool snapshotReceived;
        private static int sentMana = -1, sentMaxMana = -1;
        internal static ulong LocalLife { get; private set; }
        internal static bool IsReady => snapshotReceived && LocalLife != 0;
        internal static ulong GetTargetLife(Player player) => player.whoAmI == Main.myPlayer ? LocalLife : GetLife(player.whoAmI);
        internal static ulong GetLife(int index) => (uint)index < (uint)lives.Length ? lives[index] : 0;
        internal static bool AcceptLocalLife(ulong life) => life != 0 && life == LocalLife && EntityInfo.CanReceiveSupport(Main.LocalPlayer);

        internal static void NewLocalLife()
        {
            // A fresh token for each local life, including reconnects to another world.
            LocalLife = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);
            if (LocalLife == 0) LocalLife = 1;
            snapshotReceived = false;
            nextRequest = nextMana = nextManaRefresh = 0;
            sentMana = sentMaxMana = -1;
            ShieldPackets.ResetOwner();
        }

        internal static void Invalidate(Player player)
        {
            int index = player.whoAmI;
            if ((uint)index >= (uint)lives.Length) return;
            bool hadLife = lives[index] != 0;
            lives[index] = 0;
            if (Main.netMode == NetmodeID.Server && hadLife) SendLife(index);
            requested[index] = false;
            lastRequest[index] = lastMana[index] = 0;
            hasMana[index] = false;
            mana[index] = maxMana[index] = 0;
            if (Main.netMode == NetmodeID.MultiplayerClient && index == Main.myPlayer)
            {
                LocalLife = 0;
                snapshotReceived = false;
                ShieldPackets.ResetOwner();
            }
        }

        internal static void UpdateClient()
        {
            if (Main.netMode != NetmodeID.MultiplayerClient || Main.gameMenu || !EntityInfo.CanReceiveSupport(Main.LocalPlayer)) return;
            if (LocalLife == 0) NewLocalLife();
            ulong now = Main.GameUpdateCount;
            if (now >= nextRequest)
            {
                nextRequest = now + (snapshotReceived ? 900UL : 120UL);
                AbilityPackets.RequestPredictions();
            }
            if (!snapshotReceived || now < nextMana) return;
            nextMana = now + 12;
            Player player = Main.LocalPlayer;
            int current = Math.Max(0, player.statMana), maximum = Math.Max(0, player.statManaMax2);
            current = Math.Min(current, maximum);
            if (current == sentMana && maximum == sentMaxMana && now < nextManaRefresh) return;
            nextManaRefresh = now + 120;
            sentMana = current; sentMaxMana = maximum;
            var packet = AbilityPackets.Create(Kind.PartyMana);
            packet.Write(LocalLife); packet.Write(current); packet.Write(maximum); packet.Send();
        }

        internal static void HandleRequest(int sender, ulong life)
        {
            Player player = EntityInfo.GetPlayer(sender);
            if (player == null || life == 0 || !EntityInfo.CanReceiveSupport(player)) return;
            ulong now = Main.GameUpdateCount;
            if (requested[sender] && now - lastRequest[sender] < 60) return;
            requested[sender] = true; lastRequest[sender] = now;
            if (lives[sender] != life)
            {
                // Clear old recipient effects before accepting a new life token.
                HealOverTime.RemoveRecipient(player);
                ShieldSystem.ClearShields(player);
                ShieldPackets.Invalidate(player);
                hasMana[sender] = false;
                lives[sender] = life;
                SendLife(sender);
            }
            var begin = AbilityPackets.Create(Kind.SnapshotBegin);
            begin.Write(life); begin.Send(toClient: sender);
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (!Main.player[i].active) continue;
                if (lives[i] != 0) SendLife(i, sender);
                if (hasMana[i]) SendMana(i, sender);
            }
            HealOverTime.SendPredictions(sender);
            ShieldPackets.SendInitial(sender);
            var end = AbilityPackets.Create(Kind.SnapshotEnd);
            end.Write(life); end.Send(toClient: sender);
            PartyPackets.SendRoster(sender);
        }

        internal static void BeginSnapshot(ulong life)
        {
            if (!AcceptLocalLife(life)) return;
            snapshotReceived = false;
            nextRequest = Main.GameUpdateCount + 120UL;
            HealOverTime.ClearPredictions();
            ShieldPackets.ClearObserved();
            Array.Clear(hasMana, 0, hasMana.Length);
            Array.Clear(lives, 0, lives.Length);
        }

        internal static void EndSnapshot(ulong life)
        {
            if (!AcceptLocalLife(life)) return;
            snapshotReceived = true;
            nextRequest = Main.GameUpdateCount + 900UL;
        }

        private static void SendLife(int index, int client = -1)
        {
            var packet = AbilityPackets.Create(Kind.PlayerLife);
            packet.Write((short)index); packet.Write(lives[index]); packet.Send(toClient: client);
        }

        internal static void ReceiveLife(int index, ulong life)
        {
            if ((uint)index >= (uint)lives.Length) return;
            ulong previous = lives[index];
            if (previous != life && (previous != 0 || life == 0))
            {
                Player player = Main.player[index];
                HealOverTime.RemoveRecipient(player);
                ShieldPackets.Invalidate(player);
                hasMana[index] = false;
                if (global::MoreSupportClasses.Common.Targeting.PartyTargeting.IsSelectedPlayer(index))
                    global::MoreSupportClasses.Common.Targeting.PartyTargeting.ClearSelection();
            }
            lives[index] = life;
        }

        private static void SendMana(int index, int client = -1)
        {
            var packet = AbilityPackets.Create(Kind.PartyMana);
            packet.Write((short)index); packet.Write(mana[index]); packet.Write(maxMana[index]);
            packet.Send(toClient: client);
        }

        internal static void HandleMana(BinaryReader reader, int sender)
        {
            if (Main.netMode == NetmodeID.Server)
            {
                ulong life = reader.ReadUInt64();
                int current = reader.ReadInt32(), maximum = reader.ReadInt32();
                if (EntityInfo.GetPlayer(sender) == null || life == 0 || GetLife(sender) != life || current < 0 || maximum < current) return;
                ulong now = Main.GameUpdateCount;
                if (hasMana[sender] && now - lastMana[sender] < 6) return;
                lastMana[sender] = now;
                hasMana[sender] = true; mana[sender] = current; maxMana[sender] = maximum;
                SendMana(sender);
            }
            else if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                int index = reader.ReadInt16(), current = reader.ReadInt32(), maximum = reader.ReadInt32();
                if ((uint)index >= (uint)mana.Length || current < 0 || maximum < current) return;
                hasMana[index] = true; mana[index] = current; maxMana[index] = maximum;
            }
        }

        internal static (int current, int maximum) GetMana(Player player)
        {
            int index = player.whoAmI;
            if (Main.netMode == NetmodeID.MultiplayerClient && index != Main.myPlayer && hasMana[index])
                return (mana[index], maxMana[index]);
            return (player.statMana, player.statManaMax2);
        }

        internal static void Clear()
        {
            Array.Clear(lives, 0, lives.Length); Array.Clear(requested, 0, requested.Length);
            Array.Clear(lastRequest, 0, lastRequest.Length); Array.Clear(lastMana, 0, lastMana.Length);
            Array.Clear(hasMana, 0, hasMana.Length);
            LocalLife = nextRequest = nextMana = nextManaRefresh = 0; snapshotReceived = false;
            sentMana = sentMaxMana = -1;
        }
    }

    public class SupportConnectionSystem : ModSystem
    {
        public override void PostUpdateEverything() => ConnectionState.UpdateClient();
        public override void OnWorldUnload() => ConnectionState.Clear();
        public override void Unload() => ConnectionState.Clear();
    }
}
