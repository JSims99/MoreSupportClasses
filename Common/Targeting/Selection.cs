using MoreSupportClasses.Common.Entities;

using Terraria;

namespace MoreSupportClasses.Common.Targeting
{
    public static class PartyTargeting
    {
        public enum MemberType
        {
            None,
            Player,
            NPC
        }

        public static bool IsSelectedPlayer(int index)
        {
            return SelectedType == MemberType.Player &&
                   SelectedIndex == index;
        }

        public static bool IsSelectedNPC(int index)
        {
            return SelectedType == MemberType.NPC &&
                   SelectedIndex == index;
        }

        public static MemberType SelectedType { get; private set; }
            = MemberType.None;

        public static int SelectedIndex { get; private set; } = -1;

        public static bool HasSelection =>
            SelectedType != MemberType.None;

        public static void SelectPlayer(int index)
        {
            if (EntityInfo.GetPlayer(index) == null)
                return;

            SelectedType = MemberType.Player;
            SelectedIndex = index;
        }

        public static void SelectNPC(int index)
        {
            if (EntityInfo.GetNPC(index) == null)
                return;

            SelectedType = MemberType.NPC;
            SelectedIndex = index;
        }

        public static void ClearSelection()
        {
            SelectedType = MemberType.None;
            SelectedIndex = -1;
        }
    }
}
