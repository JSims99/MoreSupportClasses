using MoreSupportClasses.Common.Entities;

using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;
using MoreSupportClasses.Common.Networking;

namespace MoreSupportClasses.Common.Healing
{
    public class HealOverTime : ModSystem
    {
        private class HealingEffect
        {
            public Entity Target;

            public int RemainingHealing;
            public int RemainingPulses;

            public int PulseInterval;
            public int TicksUntilPulse;
        }

        private static readonly List<HealingEffect> activeEffects =
            new();

        // Clients store display totals only; never execute healing pulses.
        private static readonly int[] playerPredictions = new int[Main.maxPlayers];
        private static readonly int[] npcPredictions = new int[Main.maxNPCs];
        private static readonly HashSet<Entity> dirtyRecipients = new();

        public static bool ApplyEffect(
            Player caster,
            Entity target,
            int baseHealing,
            int duration,
            int pulseInterval)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || !EntityInfo.CanReceiveSupport(target))
                return false;

            if (baseHealing <= 0 ||
                duration <= 0 ||
                pulseInterval <= 0)
                return false;

            // Require the duration to divide evenly into pulses.
            if (duration % pulseInterval != 0)
                return false;

            int totalHealing =
                HealingSystem.CalculateHealing(
                    caster,
                    baseHealing
                );

            if (totalHealing <= 0)
                return false;

            int totalPulses = duration / pulseInterval;

            activeEffects.Add(new HealingEffect
            {
                Target = target,

                RemainingHealing = totalHealing,
                RemainingPulses = totalPulses,

                PulseInterval = pulseInterval,
                TicksUntilPulse = pulseInterval
            });

            MarkDirty(target);
            return true;
        }

        public override void PostUpdateEverything()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            // Iterate backwards so completed effects can be removed.
            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                HealingEffect effect = activeEffects[i];

                if (!EntityInfo.CanReceiveSupport(effect.Target))
                {
                    RemoveEffect(i);
                    continue;
                }

                effect.TicksUntilPulse--;

                if (effect.TicksUntilPulse > 0)
                    continue;

                // Integer division rounded upward.
                int healing =
                    effect.RemainingHealing /
                    effect.RemainingPulses;

                if (effect.RemainingHealing %
                    effect.RemainingPulses != 0)
                {
                    healing++;
                }

                HealingSystem.ApplyHealing(effect.Target, healing);

                effect.RemainingHealing -= healing;
                effect.RemainingPulses--;
                MarkDirty(effect.Target);

                if (effect.RemainingPulses <= 0)
                {
                    RemoveEffect(i);
                    continue;
                }

                effect.TicksUntilPulse = effect.PulseInterval;
            }

            if (Main.netMode == NetmodeID.Server)
            {
                foreach (Entity target in dirtyRecipients)
                    AbilityPackets.SendHealingPrediction(target, GetRemainingHealing(target));
                dirtyRecipients.Clear();
            }
        }



        public static int GetRemainingHealing(Entity target)
        {
            if (!EntityInfo.CanReceiveSupport(target))
                return 0;

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                int[] totals = target is Player ? playerPredictions : npcPredictions;
                return (uint)target.whoAmI < (uint)totals.Length ? totals[target.whoAmI] : 0;
            }

            int remainingHealing = 0;

            foreach (HealingEffect effect in activeEffects)
            {
                if (effect.Target == target)
                {
                    remainingHealing += effect.RemainingHealing;
                }
            }

            return remainingHealing;
        }

        internal static void ReceivePrediction(bool player, int index, int remaining)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient || remaining < 0)
                return;
            int[] totals = player ? playerPredictions : npcPredictions;
            if ((uint)index < (uint)totals.Length)
                totals[index] = remaining;
        }

        internal static void ClearPredictions()
        {
            System.Array.Clear(playerPredictions, 0, playerPredictions.Length);
            System.Array.Clear(npcPredictions, 0, npcPredictions.Length);
        }

        internal static void SendPredictions(int client)
        {
            if (Main.netMode != NetmodeID.Server)
                return;
            // Only active recipients need initial state; the joining cache starts empty.
            HashSet<Entity> recipients = new();
            foreach (HealingEffect effect in activeEffects)
                if (EntityInfo.CanReceiveSupport(effect.Target))
                    recipients.Add(effect.Target);
            foreach (Entity target in recipients)
                AbilityPackets.SendHealingPrediction(target, GetRemainingHealing(target), client);
        }

        private static void MarkDirty(Entity target)
        {
            if (Main.netMode == NetmodeID.Server)
                dirtyRecipients.Add(target);
        }

        internal static void RemoveRecipient(Entity target)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                ReceivePrediction(target is Player, target.whoAmI, 0);
                return;
            }
            for (int i = activeEffects.Count - 1; i >= 0; i--)
                if (activeEffects[i].Target.whoAmI == target.whoAmI &&
                    (activeEffects[i].Target is Player && target is Player ||
                     activeEffects[i].Target is NPC && target is NPC))
                    RemoveEffect(i);
        }

        private static void RemoveEffect(int index)
        {
            MarkDirty(activeEffects[index].Target);
            int lastIndex = activeEffects.Count - 1;

            activeEffects[index] = activeEffects[lastIndex];
            activeEffects.RemoveAt(lastIndex);
        }

        public override void OnWorldUnload()
        {
            activeEffects.Clear();
            dirtyRecipients.Clear();
            System.Array.Clear(playerPredictions, 0, playerPredictions.Length);
            System.Array.Clear(npcPredictions, 0, npcPredictions.Length);
        }

        public override void Unload()
        {
            activeEffects.Clear();
            dirtyRecipients.Clear();
            System.Array.Clear(playerPredictions, 0, playerPredictions.Length);
            System.Array.Clear(npcPredictions, 0, npcPredictions.Length);
        }
    }
}
