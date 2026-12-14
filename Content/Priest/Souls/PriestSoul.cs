
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MoreSupportClasses.Common.Players;
using MoreSupportClasses.Common.Damage;

namespace MoreSupportClasses.Content.Priest.Souls
{
    public class PriestSoul : ModItem
    {
        public override string Texture =>
            "MoreSupportClasses/Assets/Priest/PriestSoul";

        public override void SetDefaults()
        {
            Item.width = 24;
            Item.height = 24;

            Item.accessory = true;
            Item.maxStack = 1;

            Item.rare = ItemRarityID.Blue;
            Item.value = Item.buyPrice(silver: 50);
        }

        public override void UpdateAccessory(
            Player player,
            bool hideVisual)
        {
            SupportPlayer supportPlayer =
                player.GetModPlayer<SupportPlayer>();

            // Activate the Priest class.
            supportPlayer.RegisterClass(SupportClass.Priest);

            // Apply Priest class bonuses.
            supportPlayer.AddHealingBonus(0.05f);
            supportPlayer.AddDamageBonus(
                SupportDamageType.Holy,
                0.10f
            );
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            int index = tooltips.FindIndex(line => line.Mod == "Terraria" && line.Name.StartsWith("Tooltip"));
            if (index < 0) index = tooltips.Count;
            tooltips.RemoveAll(line => line.Mod == "Terraria" && line.Name.StartsWith("Tooltip"));
            index = System.Math.Min(index, tooltips.Count);
            tooltips.InsertRange(index, new[]
            {
                new TooltipLine(Mod, "PriestClass", "Class: Priest") { OverrideColor = new Color(225, 195, 105) },
                new TooltipLine(Mod, "PriestHealing", "+5% healing power") { OverrideColor = new Color(145, 225, 165) },
                new TooltipLine(Mod, "PriestHoly", "+10% Holy damage") { OverrideColor = new Color(225, 195, 105) },
                new TooltipLine(Mod, "PriestAbilities", "Grants Lesser Heal, Benediction and Sanctom"),
                new TooltipLine(Mod, "PriestLoadout", "Equip to access Priest abilities")
            });
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.FallenStar, 5)
                .AddIngredient(ItemID.LifeCrystal, 1)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}
