using System.Collections.Generic;
using MoreSupportClasses.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace MoreSupportClasses.Common.Abilities
{
    // Stable ability identities, independent of the four physical keybinds.
    public enum SupportAbilityId
    {
        None = 0, LesserHeal = 1, Benediction = 2, Sanctom = 3
    }

    internal static class AbilityCatalog
    {
        internal static readonly SupportAbilityId[] Choices = {
            SupportAbilityId.None, SupportAbilityId.LesserHeal,
            SupportAbilityId.Benediction, SupportAbilityId.Sanctom
        };

        internal static bool IsAvailable(Player player, SupportAbilityId id) =>
            id == SupportAbilityId.None ||
            ((int)id >= (int)SupportAbilityId.LesserHeal && (int)id <= (int)SupportAbilityId.Sanctom &&
             player.GetModPlayer<SupportPlayer>().HasClass(SupportClass.Priest));

        internal static string Name(SupportAbilityId id) => id switch
        {
            SupportAbilityId.LesserHeal => "Lesser Heal",
            SupportAbilityId.Benediction => "Benediction",
            SupportAbilityId.Sanctom => "Sanctom",
            _ => "Empty"
        };

        internal static string Description(SupportAbilityId id) => id switch
        {
            SupportAbilityId.LesserHeal => "Restore 50 base HP. Range: 400 px.",
            SupportAbilityId.Benediction => "Restore 10% max HP over 10 seconds. Range: 400 px.",
            SupportAbilityId.Sanctom => "Shield for 25% max HP for 15 seconds. Range: 400 px.",
            _ => "No ability assigned."
        };

        // Existing dispatch IDs are left unchanged for multiplayer compatibility.
        internal static AbilitySlot LegacySlot(SupportAbilityId id) => id switch
        {
            SupportAbilityId.LesserHeal => AbilitySlot.Slot1,
            SupportAbilityId.Benediction => AbilitySlot.Slot2,
            SupportAbilityId.Sanctom => AbilitySlot.Slot3,
            _ => AbilitySlot.Slot4
        };
    }

    public class AbilityLoadoutPlayer : ModPlayer
    {
        private SupportAbilityId[] slots;

        private static SupportAbilityId DefaultAt(int index) => index switch
        {
            0 => SupportAbilityId.LesserHeal,
            1 => SupportAbilityId.Benediction,
            2 => SupportAbilityId.Sanctom,
            _ => SupportAbilityId.None
        };

        public override void Initialize() => ResetLoadout();

        private void ResetLoadout()
        {
            slots = new SupportAbilityId[4];
            for (int i = 0; i < slots.Length; i++) slots[i] = DefaultAt(i);
        }

        internal SupportAbilityId GetAssignment(int index)
        {
            if (index < 0 || index >= 4) return SupportAbilityId.None;
            // Physical assignments are local; the server validates the mapped ability code.
            
            if (slots == null) ResetLoadout();
            return slots[index];
        }

        internal void Assign(int index, SupportAbilityId id)
        {
            if (index < 0 || index >= 4 ||
                !AbilityCatalog.IsAvailable(Player, id)) return;
            if (slots == null) ResetLoadout();
            if (id != SupportAbilityId.None)
            {
                for (int i = 0; i < slots.Length; i++)
                    if (i != index && slots[i] == id)
                    {
                        slots[i] = slots[index]; // swap rather than duplicate
                        break;
                    }
            }
            slots[index] = id;
        }

        internal void Activate(AbilitySlot slot)
        {
            SupportAbilityId id = GetAssignment((int)slot);
            if (id != SupportAbilityId.None && AbilityCatalog.IsAvailable(Player, id))
                AbilitySystem.ActivateSlot(Player, AbilityCatalog.LegacySlot(id));
        }

        public override void SaveData(TagCompound tag)
        {
            if (slots == null) ResetLoadout();
            var saved = new List<int>(4);
            foreach (var id in slots) saved.Add((int)id);
            tag["SupportLoadoutV1"] = saved;
        }

        public override void LoadData(TagCompound tag)
        {
            ResetLoadout();
            if (!tag.ContainsKey("SupportLoadoutV1")) return;
            var saved = tag.GetList<int>("SupportLoadoutV1");
            if (saved.Count != 4) return;
            var seen = new HashSet<int>();
            for (int i = 0; i < 4; i++)
            {
                int value = saved[i];
                slots[i] = value > 0 && value <= 3 && seen.Add(value)
                    ? (SupportAbilityId)value : SupportAbilityId.None;
            }
        }
    }
}
