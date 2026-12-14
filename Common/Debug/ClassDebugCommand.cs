
using System;
using Terraria;
using Terraria.ModLoader;
using MoreSupportClasses.Common.Players;
using MoreSupportClasses.Common.Damage;

namespace MoreSupportClasses.Common.Debug
{
    public class ClassDebugCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;

        public override string Command => "classdebug";

        public override string Usage => "/classdebug";

        public override string Description =>
            "Displays active support classes and bonuses.";

        public override void Action(
            CommandCaller caller,
            string input,
            string[] args)
        {
            Player player = caller.Player;

            SupportPlayer supportPlayer =
                player.GetModPlayer<SupportPlayer>();

            bool isPriest =
                supportPlayer.HasClass(SupportClass.Priest);

            float healingBonus =
                supportPlayer.HealingPowerBonus * 100f;

            float holyBonus =
                supportPlayer.GetDamageBonus(
                    SupportDamageType.Holy
                ) * 100f;

            caller.Reply(
                $"Priest Active: {isPriest}"
            );

            caller.Reply(
                $"Healing Bonus: +{healingBonus:0.##}%"
            );

            caller.Reply(
                $"Holy Damage Bonus: +{holyBonus:0.##}%"
            );

            caller.Reply(
                $"Test Healing (100): " +
                $"{supportPlayer.CalculateHealing(100)}"
            );

            caller.Reply(
                $"Test Holy Damage (100): " +
                $"{supportPlayer.CalculateDamage(
                    100,
                    SupportDamageType.Holy
                )}"
            );
        }
    }
}
