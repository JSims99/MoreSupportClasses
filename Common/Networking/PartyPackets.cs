using System;
using System.IO;
using MoreSupportClasses.Common.Targeting;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Kind = MoreSupportClasses.Common.Networking.AbilityPackets.PacketKind;

namespace MoreSupportClasses.Common.Networking
{
    // Membership is server-owned and session-scoped, not tied to each respawn.
    internal static class PartyPackets
    {
        private enum ActionKind : byte { Invite = 1, Accept = 2, Decline = 3, Leave = 4 }
        private struct Invitation
        {
            internal int From;
            internal int Party;
            internal ulong SenderLife, RecipientLife, Expires;
        }
        private static readonly int[] groups = new int[Main.maxPlayers];
        private static readonly Invitation[] invitations = new Invitation[Main.maxPlayers];
        private static readonly ulong[] nextAction = new ulong[Main.maxPlayers];
        private static readonly bool[] roster = new bool[Main.maxPlayers];
        private static int nextGroup;
        private static ulong nextReview;

        private static bool Valid(int i) => (uint)i < (uint)Main.maxPlayers && Main.player[i].active;
        private static bool Friendly(int a, int b) => Valid(a) && Valid(b) && !TargetValidation.IsPvPEnemy(Main.player[a], Main.player[b]);
        internal static bool IsMember(int index) => (uint)index < (uint)roster.Length && roster[index];

        private static int inviter = -1;
        private static ulong inviteUntil;
        private static readonly byte[] roles = new byte[Main.maxPlayers];
        internal static bool HasInvitation => Main.netMode == NetmodeID.MultiplayerClient && Valid(inviter) && Main.GameUpdateCount < inviteUntil;
        internal static string InviterName => HasInvitation ? Main.player[inviter].name : "";
        internal static byte LocalRole => GetRole(Main.myPlayer);
        internal static byte GetRole(int i) => (uint)i < (uint)roles.Length ? roles[i] : (byte)0;
        internal static string RoleName(byte role) => role switch {1=>"Tank",2=>"Healer",3=>"Damage",_=>"Unassigned"};
        internal static void SetRole(byte role) {
            if(Main.netMode == NetmodeID.SinglePlayer) { roles[Main.myPlayer]=role; return; }
            if(!ConnectionState.IsReady)return;
            var packet=AbilityPackets.Create(Kind.PartyRole);packet.Write(ConnectionState.LocalLife);packet.Write(role);packet.Send();
        }
        private static void SendRole(int i,int client=-1) { var p=AbilityPackets.Create(Kind.PartyRole);p.Write((short)i);p.Write(roles[i]);p.Send(toClient:client); }
        private static void SendInvitation(int recipient,int from) { var p=AbilityPackets.Create(Kind.PartyInvitation);p.Write(ConnectionState.GetLife(recipient));p.Write((short)from);p.Send(toClient:recipient); }
        private static void Notice(int index, string message)
        {
            if (!Valid(index)) return;
            var packet = AbilityPackets.Create(Kind.PartyNotice);
            packet.Write(message); packet.Send(toClient: index);
        }
        internal static void SendRoster(int index)
        {
            if (Main.netMode != NetmodeID.Server || !Valid(index)) return;
            ulong life = ConnectionState.GetLife(index);
            if (life == 0) return;
            int group = groups[index];
            short count = 0;
            for (int i = 0; i < groups.Length; i++)
                if (Valid(i) && (i == index || group != 0 && groups[i] == group)) count++;
            var packet = AbilityPackets.Create(Kind.PartyRoster);
            packet.Write(life); packet.Write(count);
            for (int i = 0; i < groups.Length; i++)
                if (Valid(i) && (i == index || group != 0 && groups[i] == group)) packet.Write((short)i);
            packet.Send(toClient: index);
            for(int i=0;i<roles.Length;i++) if(Valid(i)) SendRole(i,index);
        }
        private static void RefreshGroup(int group)
        {
            if (group == 0) return;
            int count = 0, last = -1;
            for (int i = 0; i < groups.Length; i++)
                if (groups[i] == group && Valid(i)) { count++; last = i; }
            if (count == 1) { groups[last] = 0; SendRoster(last); return; }
            for (int i = 0; i < groups.Length; i++)
                if (groups[i] == group && Valid(i)) SendRoster(i);
        }
        private static void Leave(int index, bool notify)
        {
            int old = groups[index]; groups[index] = 0;
            invitations[index] = default;
            for (int i = 0; i < invitations.Length; i++)
                if (invitations[i].Expires != 0 && invitations[i].From == index) { invitations[i] = default; if(Valid(i)) SendInvitation(i,-1); }
            RefreshGroup(old);
            if (notify && Valid(index)) { SendRoster(index); Notice(index, "You left the party."); }
        }
        internal static void Disconnect(int index)
        {
            if (Main.netMode == NetmodeID.Server && (uint)index < (uint)groups.Length)
            { Leave(index, false); nextAction[index] = 0; roles[index]=0; SendRole(index); }
            else if (Main.netMode == NetmodeID.MultiplayerClient && index == Main.myPlayer) Clear();
        }
        private static bool Eligible(int sender, int recipient)
        {
            if (sender == recipient || !Friendly(sender, recipient) || groups[recipient] != 0) return false;
            int group = groups[sender];
            if (group != 0)
                for (int i = 0; i < groups.Length; i++)
                    if (groups[i] == group && Valid(i) && !Friendly(i, recipient)) return false;
            return true;
        }
        private static bool IsLive(Invitation invite, int recipient) => invite.Expires > Main.GameUpdateCount &&
            Valid(invite.From) && Valid(recipient) && invite.SenderLife != 0 && invite.RecipientLife != 0 &&
            ConnectionState.GetLife(invite.From) == invite.SenderLife && ConnectionState.GetLife(recipient) == invite.RecipientLife &&
            groups[invite.From] == invite.Party;

        private static void Process(int sender, ActionKind action, int recipient, ulong recipientLife)
        {
            if (action == ActionKind.Leave) { Leave(sender, true); return; }
            if (action == ActionKind.Invite)
            {
                if (!Eligible(sender, recipient) || recipientLife == 0 || ConnectionState.GetLife(recipient) != recipientLife)
                { Notice(sender, "That player cannot join your party right now."); return; }
                if (IsLive(invitations[recipient], recipient)) { Notice(sender, "That player already has a pending invitation."); return; }
                invitations[recipient] = new Invitation { From = sender, Party = groups[sender],
                    SenderLife = ConnectionState.GetLife(sender), RecipientLife = recipientLife, Expires = Main.GameUpdateCount + 1800UL };
                SendInvitation(recipient,sender);
                Notice(recipient, $"{Main.player[sender].name} invited you to a party. /mscparty accept or /mscparty decline (30 seconds).");
                Notice(sender, $"Party invitation sent to {Main.player[recipient].name}."); return;
            }
            if (action != ActionKind.Accept && action != ActionKind.Decline) return;
            var invite = invitations[sender]; invitations[sender] = default; SendInvitation(sender,-1);
            if (!IsLive(invite, sender)) { Notice(sender, "No current party invitation."); return; }
            if (action == ActionKind.Decline) { Notice(invite.From, $"{Main.player[sender].name} declined your invitation."); return; }
            if (!Eligible(invite.From, sender)) { Notice(sender, "That party is no longer available."); return; }
            int groupId = groups[invite.From];
            if (groupId == 0) groups[invite.From] = groupId = ++nextGroup;
            groups[sender] = groupId;
            RefreshGroup(groupId);
            Notice(sender, "You joined the party."); Notice(invite.From, $"{Main.player[sender].name} joined your party.");
        }
        internal static void Handle(Kind kind, BinaryReader reader, int sender)
        {
            if(kind == Kind.PartyInvitation && Main.netMode == NetmodeID.MultiplayerClient) { ulong life=reader.ReadUInt64(); int from=reader.ReadInt16(); if(ConnectionState.AcceptLocalLife(life)){inviter=from; inviteUntil=Main.GameUpdateCount+1800UL;} return; }
            if(kind == Kind.PartyRole) { if(Main.netMode==NetmodeID.Server) { ulong life=reader.ReadUInt64(); byte role=reader.ReadByte(); if(Valid(sender)&&life!=0&&ConnectionState.GetLife(sender)==life&&role<=3&&Main.GameUpdateCount>=nextAction[sender]){nextAction[sender]=Main.GameUpdateCount+15UL;roles[sender]=role;SendRole(sender);} } else if(Main.netMode==NetmodeID.MultiplayerClient){int i=reader.ReadInt16();byte role=reader.ReadByte();if((uint)i<(uint)roles.Length&&role<=3)roles[i]=role;} return; }
            if (kind == Kind.PartyRequest && Main.netMode == NetmodeID.Server)
            {
                ulong life = reader.ReadUInt64();
                ActionKind action = (ActionKind)reader.ReadByte();
                int recipient = reader.ReadInt16(); ulong recipientLife = reader.ReadUInt64();
                if (!Valid(sender) || life == 0 || ConnectionState.GetLife(sender) != life || Main.GameUpdateCount < nextAction[sender]) return;
                nextAction[sender] = Main.GameUpdateCount + 15UL;
                Process(sender, action, recipient, recipientLife);
            }
            else if (kind == Kind.PartyRoster && Main.netMode == NetmodeID.MultiplayerClient)
            {
                ulong life = reader.ReadUInt64(); int count = reader.ReadInt16();
                if (!ConnectionState.AcceptLocalLife(life) || count < 1 || count > Main.maxPlayers) return;
                // Parse all fields before changing the local roster.
                var incoming = new bool[Main.maxPlayers];
                for (int i = 0; i < count; i++) { int member = reader.ReadInt16(); if ((uint)member >= (uint)incoming.Length) return; incoming[member] = true; }
                if (!incoming[Main.myPlayer]) return;
                for (int i = 0; i < roster.Length; i++)
                    if (roster[i] && !incoming[i] && PartyTargeting.IsSelectedPlayer(i)) PartyTargeting.ClearSelection();
                Array.Copy(incoming, roster, roster.Length);
            }
            else if (kind == Kind.PartyNotice && Main.netMode == NetmodeID.MultiplayerClient)
                Main.NewText(reader.ReadString());
        }
        internal static void Request(string verb, int recipient = -1)
        {
            if (!ConnectionState.IsReady) { Main.NewText("Party synchronization is not ready yet."); return; }
            ActionKind action = verb switch { "invite" => ActionKind.Invite, "accept" => ActionKind.Accept, "decline" => ActionKind.Decline, _ => ActionKind.Leave };
            ulong targetLife = recipient >= 0 && Valid(recipient) ? ConnectionState.GetTargetLife(Main.player[recipient]) : 0;
            var packet = AbilityPackets.Create(Kind.PartyRequest);
            packet.Write(ConnectionState.LocalLife); packet.Write((byte)action); packet.Write((short)recipient); packet.Write(targetLife); packet.Send();
        }
        internal static void Review()
        {
            if (Main.netMode != NetmodeID.Server || Main.GameUpdateCount < nextReview) return;
            nextReview = Main.GameUpdateCount + 30UL;
            for (int i = 0; i < groups.Length; i++)
            {
                if (!Valid(i)) { if (groups[i] != 0) Disconnect(i); continue; }
                if (invitations[i].Expires != 0 && !IsLive(invitations[i], i)) { invitations[i] = default; SendInvitation(i,-1); }
                if (groups[i] == 0) continue;
                // Keep the earlier slot when a pair becomes PvP enemies. Recheck all pairs.
                for (int j = i + 1; j < groups.Length; j++)
                    if (groups[i] != 0 && groups[j] == groups[i] && Valid(j) && !Friendly(i, j)) Leave(j, true);
            }
        }
        internal static void Clear()
        {
            Array.Clear(groups, 0, groups.Length); Array.Clear(invitations, 0, invitations.Length);
            Array.Clear(nextAction, 0, nextAction.Length); Array.Clear(roster, 0, roster.Length);
            nextGroup = 0; nextReview = 0; inviter=-1; inviteUntil=0; Array.Clear(roles,0,roles.Length);
        }
    }

    public class PartyNetworkSystem : ModSystem
    {
        public override void PostUpdateEverything() => PartyPackets.Review();
        public override void OnWorldUnload() => PartyPackets.Clear();
        public override void Unload() => PartyPackets.Clear();
    }
    public class PartyNetworkPlayer : ModPlayer
    {
        public override void PlayerDisconnect() => PartyPackets.Disconnect(Player.whoAmI);
    }
    public class SupportPartyCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "mscparty";
        public override string Usage => "/mscparty invite <name> | accept | decline | leave | list";
        public override string Description => "Manage your More Support Classes party.";
        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) { caller.Reply("Party invitations are available in multiplayer."); return; }
            if (args.Length == 0) { caller.Reply(Usage); return; }
            string verb = args[0].ToLowerInvariant();
            if (verb == "list")
            {
                caller.Reply("Party members:");
                for (int i = 0; i < Main.maxPlayers; i++)
                    if (Main.player[i].active && (i == Main.myPlayer || PartyPackets.IsMember(i))) caller.Reply(Main.player[i].name);
                return;
            }
            if (verb == "invite" && args.Length >= 2)
            {
                string name = string.Join(" ", args, 1, args.Length - 1).Trim('"'); int match = -1;
                for (int i = 0; i < Main.maxPlayers; i++)
                    if (Main.player[i].active && string.Equals(Main.player[i].name, name, StringComparison.OrdinalIgnoreCase))
                    { if (match != -1) { caller.Reply("More than one player matches that name."); return; } match = i; }
                if (match == -1) { caller.Reply("Player not found. Use their exact character name."); return; }
                PartyPackets.Request(verb, match); return;
            }
            if (verb == "accept" || verb == "decline" || verb == "leave") { PartyPackets.Request(verb); return; }
            caller.Reply(Usage);
        }
    }
}
