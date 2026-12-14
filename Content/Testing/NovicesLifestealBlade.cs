using Terraria;
using MoreSupportClasses.Common.Healing;
using Terraria.ID;
using Terraria.ModLoader;

namespace MoreSupportClasses.Content.Testing
{
    public class NovicesLifestealBlade : ModItem
    {
        public override void SetStaticDefaults()
        {
            // DisplayName.SetDefault("Novice's Lifesteal Blade");
            // Tooltip.SetDefault("Steals a small amount of life from enemies");
        }

        public override void SetDefaults()
        {
            Item.damage = 12;
            Item.DamageType = DamageClass.Melee;

            Item.width = 40;
            Item.height = 40;

            Item.useTime = 20;
            Item.useAnimation = 20;

            Item.useStyle = ItemUseStyleID.Swing;

            Item.knockBack = 4;
            Item.value = Item.buyPrice(silver: 50);
            Item.rare = ItemRarityID.Blue;

            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
        }

        public override void AddRecipes()
        {
            Recipe recipe = CreateRecipe();
            recipe.AddIngredient(ItemID.DirtBlock, 1);
            recipe.Register();
        }

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Main.netMode == NetmodeID.SinglePlayer)
                HealingSystem.ApplyHealing(player, 2);
        }
    }
}