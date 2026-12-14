using System;
using System.IO;
using MoreSupportClasses.Common.Abilities;
using MoreSupportClasses.Common.Entities;
using MoreSupportClasses.Common.Healing;
using MoreSupportClasses.Common.Players;
using MoreSupportClasses.Common.UI;
using MoreSupportClasses.Content.Priest.Abilities;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.Networking
{
    internal static class AbilityPackets
    {
        internal enum PacketKind : byte { CastRequest = 1, CastResult = 2, PlayerHeal = 3, HealingPrediction = 4, PredictionRequest = 5, ShieldGrant = 6, ShieldReport = 7, ShieldTotals = 8, ShieldVisual = 9, SnapshotBegin = 10, SnapshotEnd = 11, ShieldOwnerState = 12, PartyMana = 13, PlayerLife = 14, PartyRequest = 15, PartyRoster = 16, PartyNotice = 17, PartyInvitation = 18, PartyRole = 19, BossTargets = 20 }
        private enum TargetKind : byte { Player = 1, NPC = 2 }

        internal static ModPacket Create(PacketKind kind)
        {
            ModPacket packet = ModContent.GetInstance<global::MoreSupportClasses.MoreSupportClasses>().GetPacket();
            packet.Write((byte)kind);
            return packet;
        }

        internal static void RequestCast(AbilitySlot slot, Entity target)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                return;
            if (target is not Player && target is not NPC)
            {
                AbilityFeedback.Show(Main.LocalPlayer, AbilityResult.InvalidTarget);
                return;
            }
            ulong life = ConnectionState.LocalLife;
            ulong targetLife = target is Player recipient ? ConnectionState.GetTargetLife(recipient) : 0;
            if (!ConnectionState.IsReady || (target is Player && targetLife == 0))
            {
                AbilityFeedback.Show(Main.LocalPlayer, AbilityResult.MultiplayerUnavailable);
                return;
            }
            ModPacket packet = Create(PacketKind.CastRequest);
            packet.Write(life);
            packet.Write((byte)slot);
            packet.Write((byte)(target is Player ? TargetKind.Player : TargetKind.NPC));
            packet.Write((short)target.whoAmI);
            packet.Write(targetLife);
            packet.Send();
        }

        internal static void SendPlayerHeal(Player target, int amount)
        {
            if (Main.netMode != NetmodeID.Server || amount <= 0)
                return;
            ModPacket packet = Create(PacketKind.PlayerHeal);
            ulong life = ConnectionState.GetLife(target.whoAmI);
            if (life == 0) return;
            packet.Write(life);
            packet.Write(amount);
            packet.Send(toClient: target.whoAmI);
        }

        internal static void SendHealingPrediction(Entity target, int remaining, int toClient = -1)
        {
            if (Main.netMode != NetmodeID.Server || target is not Player && target is not NPC)
                return;
            ModPacket packet = Create(PacketKind.HealingPrediction);
            packet.Write((byte)(target is Player ? TargetKind.Player : TargetKind.NPC));
            packet.Write((short)target.whoAmI);
            packet.Write(remaining);
            packet.Send(toClient: toClient);
        }

        internal static void RequestPredictions()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                var packet = Create(PacketKind.PredictionRequest);
                packet.Write(ConnectionState.LocalLife);
                packet.Send();
            }
        }

        internal static void Handle(BinaryReader reader, int sender)
        {
            try
            {
                PacketKind kind = (PacketKind)reader.ReadByte();
                switch (kind)
                {
                    case PacketKind.BossTargets:
                        BossTargets.Handle(reader);
                        break;
                    case PacketKind.PartyRequest:
                    case PacketKind.PartyRoster:
                    case PacketKind.PartyNotice:
                    case PacketKind.PartyInvitation:
                    case PacketKind.PartyRole:
                        PartyPackets.Handle(kind, reader, sender);
                        break;
                    case PacketKind.ShieldGrant:
                    case PacketKind.ShieldReport:
                    case PacketKind.ShieldTotals:
                    case PacketKind.ShieldVisual:
                    case PacketKind.ShieldOwnerState:
                        ShieldPackets.Handle(kind, reader, sender);
                        break;
                    case PacketKind.CastRequest when Main.netMode == NetmodeID.Server:
                        ulong casterLife = reader.ReadUInt64();
                        AbilitySlot slot = (AbilitySlot)reader.ReadByte();
                        TargetKind targetKind = (TargetKind)reader.ReadByte();
                        int index = reader.ReadInt16();
                        ulong targetLife = reader.ReadUInt64();
                        HandleCast(sender, casterLife, slot, targetKind, index, targetLife);
                        break;
                    case PacketKind.CastResult when Main.netMode == NetmodeID.MultiplayerClient:
                        AbilityResult result = (AbilityResult)reader.ReadByte();
                        if (Enum.IsDefined(typeof(AbilityResult), result))
                            AbilityFeedback.Show(Main.LocalPlayer, result);
                        break;
                    case PacketKind.PlayerHeal when Main.netMode == NetmodeID.MultiplayerClient:
                        ulong life = reader.ReadUInt64();
                        int amount = reader.ReadInt32();
                        if (ConnectionState.AcceptLocalLife(life)) ReceivePlayerHeal(amount);
                        break;
                    case PacketKind.HealingPrediction when Main.netMode == NetmodeID.MultiplayerClient:
                        TargetKind predictionKind = (TargetKind)reader.ReadByte();
                        int predictionIndex = reader.ReadInt16();
                        int remaining = reader.ReadInt32();
                        if (predictionKind == TargetKind.Player || predictionKind == TargetKind.NPC)
                            HealOverTime.ReceivePrediction(predictionKind == TargetKind.Player, predictionIndex, remaining);
                        break;
                    case PacketKind.PredictionRequest when Main.netMode == NetmodeID.Server:
                        ConnectionState.HandleRequest(sender, reader.ReadUInt64());
                        break;
                    case PacketKind.SnapshotBegin when Main.netMode == NetmodeID.MultiplayerClient:
                        ConnectionState.BeginSnapshot(reader.ReadUInt64());
                        break;
                    case PacketKind.SnapshotEnd when Main.netMode == NetmodeID.MultiplayerClient:
                        ConnectionState.EndSnapshot(reader.ReadUInt64());
                        break;
                    case PacketKind.PlayerLife when Main.netMode == NetmodeID.MultiplayerClient:
                        ConnectionState.ReceiveLife(reader.ReadInt16(), reader.ReadUInt64());
                        break;
                    case PacketKind.PartyMana:
                        ConnectionState.HandleMana(reader, sender);
                        break;
                }
            }
            catch (EndOfStreamException)
            {
                // Ignore truncated packets; never apply incomplete requests.
            }
        }

        private static void HandleCast(int sender, ulong casterLife, AbilitySlot slot, TargetKind kind, int index, ulong targetLife)
        {
            Player caster = EntityInfo.GetPlayer(sender);
            if (caster == null || casterLife == 0 || ConnectionState.GetLife(sender) != casterLife || !caster.GetModPlayer<SupportPlayer>().HasClass(SupportClass.Priest))
                return;
            if (!caster.GetModPlayer<AbilityRequestPlayer>().TryRequest())
                return;
            Entity target = kind switch
            {
                TargetKind.Player => EntityInfo.GetPlayer(index),
                TargetKind.NPC => EntityInfo.GetNPC(index),
                _ => null
            };
            if (target is Player recipient && (targetLife == 0 || ConnectionState.GetLife(recipient.whoAmI) != targetLife))
                target = null;
            AbilityResult result = slot switch
            {
                AbilitySlot.Slot1 => LesserHeal.Cast(caster, target),
                AbilitySlot.Slot2 => Benediction.Cast(caster, target),
                AbilitySlot.Slot3 => Sanctom.Cast(caster, target),
                _ => AbilityResult.MultiplayerUnavailable
            };
            if (result != AbilityResult.Success)
            {
                ModPacket packet = Create(PacketKind.CastResult);
                packet.Write((byte)result);
                packet.Send(toClient: sender);
            }
        }

        private static void ReceivePlayerHeal(int amount)
        {
            // Terraria's owning client applies the approved delta against its current HP.
            Player player = Main.LocalPlayer;
            if (!EntityInfo.CanReceiveSupport(player) || amount <= 0)
                return;
            int actual = Math.Min(amount, EntityInfo.GetMissingHealth(player));
            if (actual <= 0)
                return;
            player.statLife += actual;
            player.HealEffect(actual);
            NetMessage.SendData(MessageID.PlayerLifeMana, number: player.whoAmI);
        }
    }

    public class AbilityRequestPlayer : ModPlayer
    {
        private ulong lastRequest;
        private bool hasRequest;

        internal bool TryRequest()
        {
            ulong now = Main.GameUpdateCount;
            // Transport flood guard, not an ability cooldown.
            if (hasRequest && now - lastRequest < 6)
                return false;
            hasRequest = true;
            lastRequest = now;
            return true;
        }
        public override void PlayerDisconnect()
        {
            hasRequest = false;
        }
        public override void OnEnterWorld()
        {
            hasRequest = false;
        }
    }
}
