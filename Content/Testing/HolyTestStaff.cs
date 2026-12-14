
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MoreSupportClasses.Common.Damage;

namespace MoreSupportClasses.Content.Testing
{
    public class HolyTestStaff : ModItem
    {
        // Temporary vanilla texture.
        public override string Texture =>
            "Terraria/Images/Item_" + ItemID.DiamondStaff;

        public override void SetDefaults()
        {
            Item.width = 40;
            Item.height = 40;

            Item.damage = 100;
            Item.DamageType = ModContent.GetInstance<HolyDamageClass>();

            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Swing;

            Item.knockBack = 2f;
            Item.autoReuse = true;

            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(silver: 50);

            // Melee-style contact attack for testing.
            Item.noMelee = false;
        }
    }
}
