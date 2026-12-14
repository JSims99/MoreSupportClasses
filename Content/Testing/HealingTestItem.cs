
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MoreSupportClasses.Common.UI;
using MoreSupportClasses.Common.Abilities;
using MoreSupportClasses.Common.Targeting;

namespace MoreSupportClasses.Content.Testing
{
    public class HealingTestItem : ModItem
    {
        // Temporary vanilla texture.
        public override string Texture =>
            "Terraria/Images/Item_" + ItemID.LesserHealingPotion;

        private static readonly HealingAbilityStats HealingStats =
            new HealingAbilityStats(
                baseHealing: 100,
                range: 400f
    );
        public override void SetDefaults()
        {
            Item.width = 20;
            Item.height = 20;

            Item.useStyle = ItemUseStyleID.DrinkLiquid;
            Item.useTime = 20;
            Item.useAnimation = 20;

            Item.consumable = false;
            Item.maxStack = 1;

            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(silver: 10);

            // Healing is handled by our custom system.
            Item.healLife = 0;
        }
        public override bool? UseItem(Player player)
        {
            if (Main.netMode == NetmodeID.SinglePlayer)
            {
                Entity target = TargetResolver.GetAbilityTarget(player);
                AbilityFeedback.Show(player, HealingAbilitySystem.Cast(player, target, HealingStats));
            }

            return true;
        }
    }
}
