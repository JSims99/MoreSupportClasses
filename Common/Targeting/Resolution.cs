using MoreSupportClasses.Common.Entities;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Microsoft.Xna.Framework;

namespace MoreSupportClasses.Common.Targeting
{
    public static class TargetResolver
    {
        public static Entity GetAbilityTarget(Player caster)
        {
            // Alt overrides all other targeting.
            bool selfCast =
                Main.keyState.IsKeyDown(Keys.LeftAlt) ||
                Main.keyState.IsKeyDown(Keys.RightAlt);

            if (selfCast)
                return caster;

            // Persistent party selection takes priority.
            if (PartyTargeting.HasSelection)
            {
                Entity selected = PartyTargeting.SelectedType switch
                {
                    PartyTargeting.MemberType.Player => EntityInfo.GetPlayer(PartyTargeting.SelectedIndex),
                    PartyTargeting.MemberType.NPC => EntityInfo.GetNPC(PartyTargeting.SelectedIndex),
                    _ => null
                };

                if (selected != null)
                    return selected;

                // The selected entity is no longer valid.
                PartyTargeting.ClearSelection();
                return null;
            }

            // Fall back to mouse-hover targeting.
            switch (TargetingSystem.CurrentTargetType)
            {
                case TargetingSystem.TargetType.Player:
                    return GetTargetPlayer();

                case TargetingSystem.TargetType.NPC:
                    return GetTargetNPC();

                default:
                    return caster;
            }
        }

        public static Player GetTargetPlayer()
        {
            if (TargetingSystem.CurrentTargetType !=
                TargetingSystem.TargetType.Player)
                return null;

            return EntityInfo.GetPlayer(TargetingSystem.CurrentTargetIndex);
        }

        public static NPC GetTargetNPC()
        {
            if (TargetingSystem.CurrentTargetType !=
                TargetingSystem.TargetType.NPC)
                return null;

            return EntityInfo.GetNPC(TargetingSystem.CurrentTargetIndex);
        }
    }

    public static class TargetValidation
    {
        public static bool IsWithinRange(
            Entity source,
            Entity target,
            float maxRange)
        {
            if (source == null || target == null)
                return false;

            if (maxRange < 0f)
                return false;

            float distanceSquared =
                Vector2.DistanceSquared(
                    source.Center,
                    target.Center
                );

            return distanceSquared <= maxRange * maxRange;
        }

        public static bool IsValidFriendlyTarget(
            Player caster,
            Entity target)
        {
            if (!EntityInfo.IsAvailable(caster) || !EntityInfo.CanReceiveSupport(target))
                return false;

            return target is not Player player || !IsPvPEnemy(caster, player);
        }

        public static bool IsPvPEnemy(Player source, Player target)
        {
            if (source == null || target == null || !source.active ||
                source.whoAmI == target.whoAmI || !source.hostile || !target.hostile)
                return false;

            bool sameTeam = source.team != 0 && source.team == target.team;
            return !sameTeam;
        }
    }
}
