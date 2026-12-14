using MoreSupportClasses.Common.Targeting;
using MoreSupportClasses.Common.Abilities;
using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.Input
{
    public class AbilityKeybinds : ModSystem
    {
        public static ModKeybind Ability1 { get; private set; }
        public static ModKeybind Ability2 { get; private set; }
        public static ModKeybind Ability3 { get; private set; }
        public static ModKeybind Ability4 { get; private set; }

        public override void Load()
        {
            if (Main.dedServ)
                return;

            Ability1 = KeybindLoader.RegisterKeybind(
                Mod, "Ability Slot 1", "Q"
            );

            Ability2 = KeybindLoader.RegisterKeybind(
                Mod, "Ability Slot 2", "E"
            );

            Ability3 = KeybindLoader.RegisterKeybind(
                Mod, "Ability Slot 3", "R"
            );

            Ability4 = KeybindLoader.RegisterKeybind(
                Mod, "Ability Slot 4", "F"
            );
        }

        public override void Unload()
        {
            Ability1 = null;
            Ability2 = null;
            Ability3 = null;
            Ability4 = null;
        }
    }

    public class AbilityKeybindPlayer : ModPlayer
    {
        public override void ProcessTriggers(
            TriggersSet triggersSet)
        {
            if (Player.whoAmI != Main.myPlayer)
                return;

            if (Player.dead || Main.gameMenu)
                return;

            if (AbilityKeybinds.Ability1?.JustPressed == true)
            {
                Player.GetModPlayer<AbilityLoadoutPlayer>().Activate(AbilitySlot.Slot1);
            }

            if (AbilityKeybinds.Ability2?.JustPressed == true)
            {
                Player.GetModPlayer<AbilityLoadoutPlayer>().Activate(AbilitySlot.Slot2);
            }

            if (AbilityKeybinds.Ability3?.JustPressed == true)
            {
                Player.GetModPlayer<AbilityLoadoutPlayer>().Activate(AbilitySlot.Slot3);
            }

            if (AbilityKeybinds.Ability4?.JustPressed == true)
            {
                Player.GetModPlayer<AbilityLoadoutPlayer>().Activate(AbilitySlot.Slot4);
            }
        }
    }

    public class KeybindSystem : ModSystem
    {
        public static ModKeybind ClearTargetKeybind { get; private set; }

        public override void Load()
        {
            if (Main.dedServ)
                return;

            ClearTargetKeybind = KeybindLoader.RegisterKeybind(
                Mod,
                "Clear Target",
                "X"
            );
        }

        public override void Unload()
        {
            ClearTargetKeybind = null;
        }

        public override void OnWorldUnload()
        {
            PartyTargeting.ClearSelection();
        }
    }

    public class PartyKeybindPlayer : ModPlayer
    {
        public override void ProcessTriggers(
            Terraria.GameInput.TriggersSet triggersSet)
        {
            if (Player.whoAmI != Main.myPlayer)
                return;

            if (KeybindSystem.ClearTargetKeybind?.JustPressed == true)
            {
                PartyTargeting.ClearSelection();
            }
        }
    }
}
