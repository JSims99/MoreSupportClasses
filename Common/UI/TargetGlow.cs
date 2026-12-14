using MoreSupportClasses.Common.Entities;
using MoreSupportClasses.Common.Targeting;

using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.ID;

namespace MoreSupportClasses.Common.UI
{
    public static class TargetGlowDrawing
    {
        // Keep the existing texture for player rendering.
        public static Texture2D GlowTexture =>
            ModContent.Request<Texture2D>(
                "MoreSupportClasses/Assets/TargetGlow"
            ).Value;

        public static Color GlowColor =>
            new Color(70, 170, 255, 115);

        public static Color FriendlyNPCColor =>
            new Color(55, 230, 115, 255);

        public static Color EnemyNPCColor =>
            new Color(255, 65, 65, 255);

        public static Color PlayerColor =>
            new Color(70, 170, 255, 255);

        public static Color PvPEnemyColor =>
            new Color(255, 155, 45, 255);

        public static Color NeutralNPCColor =>
            new Color(255, 220, 55, 255);

        public static Color SelectedTargetColor =>
            new Color(100, 220, 255, 255);

        // Determines the color for an NPC.
        public static Color GetNPCGlowColor(NPC npc)
        {
            // Passive critters get yellow.
            if (NPCID.Sets.CountsAsCritter[npc.type])
                return NeutralNPCColor;

            // Friendly town NPCs and other friendly NPCs get green.
            if (npc.friendly)
                return FriendlyNPCColor;

            // Hostile NPCs get red.
            return EnemyNPCColor;
        }

        // Determines whether another player is a PvP threat.
        public static bool IsPvPEnemy(Player player)
        {
            return TargetValidation.IsPvPEnemy(Main.LocalPlayer, player);
        }

        // Determines the color for another player.
        public static Color GetPlayerGlowColor(Player player)
        {
            return IsPvPEnemy(player)
                ? PvPEnemyColor
                : PlayerColor;
        }

        // Cache generated outlines by NPC texture and animation frame.
        private static readonly Dictionary<Texture2D, Color[]>
            SourcePixelCache = new();

        private static readonly Dictionary<Texture2D,
            Dictionary<Rectangle, Texture2D>>
            OutlineTextureCache = new();

        // Controls outline thickness.
        private const int OutlinePadding = 5;

        private const float OutlineRadius = 4f;

        public static float GetGlowScale(int width, int height)
        {
            float largestDimension = System.Math.Max(width, height);

            return System.Math.Max(
                0.65f,
                largestDimension / 128f * 1.7f
            );
        }

        // Generates an outline using the sprite's transparency.
        private static Texture2D GetOutlineTexture(
            Texture2D texture,
            Rectangle sourceRectangle)
        {
            if (!SourcePixelCache.TryGetValue(
                texture, out Color[] sourcePixels))
            {
                sourcePixels = new Color[
                    texture.Width * texture.Height
                ];

                texture.GetData(
                    0,
                    null,
                    sourcePixels,
                    0,
                    sourcePixels.Length
                );

                SourcePixelCache[texture] = sourcePixels;
            }

            if (!OutlineTextureCache.TryGetValue(
                texture,
                out Dictionary<Rectangle, Texture2D> frameCache))
            {
                frameCache = new Dictionary<Rectangle, Texture2D>();

                OutlineTextureCache[texture] = frameCache;
            }

            if (frameCache.TryGetValue(
                sourceRectangle,
                out Texture2D cachedOutline))
            {
                return cachedOutline;
            }

            int width = sourceRectangle.Width;
            int height = sourceRectangle.Height;

            int outputWidth = width + OutlinePadding * 2;
            int outputHeight = height + OutlinePadding * 2;

            Color[] outputPixels =
                new Color[outputWidth * outputHeight];

            float radiusSquared =
                OutlineRadius * OutlineRadius;

            // Examine every pixel surrounding the sprite.
            for (int y = 0; y < outputHeight; y++)
            {
                for (int x = 0; x < outputWidth; x++)
                {
                    int sourceX = x - OutlinePadding;
                    int sourceY = y - OutlinePadding;

                    // Don't draw over the original sprite.
                    if (sourceX >= 0 && sourceX < width &&
                        sourceY >= 0 && sourceY < height)
                    {
                        int index =
                            (sourceRectangle.Y + sourceY) *
                            texture.Width +
                            sourceRectangle.X + sourceX;

                        if (sourcePixels[index].A > 0)
                            continue;
                    }

                    float strongestAlpha = 0f;

                    // Look for nearby opaque sprite pixels.
                    for (int offsetY = -4; offsetY <= 4; offsetY++)
                    {
                        for (int offsetX = -4; offsetX <= 4; offsetX++)
                        {
                            float distanceSquared =
                                offsetX * offsetX +
                                offsetY * offsetY;

                            if (distanceSquared == 0 ||
                                distanceSquared > radiusSquared)
                                continue;

                            int neighborX = sourceX + offsetX;
                            int neighborY = sourceY + offsetY;

                            if (neighborX < 0 || neighborX >= width ||
                                neighborY < 0 || neighborY >= height)
                                continue;

                            int neighborIndex =
                                (sourceRectangle.Y + neighborY) *
                                texture.Width +
                                sourceRectangle.X + neighborX;

                            float alpha =
                                sourcePixels[neighborIndex].A / 255f;

                            float distance =
                                (float)System.Math.Sqrt(distanceSquared);

                            // Stronger near the sprite, softer farther away.
                            float strength = distance <= 1.5f
                                ? 0.85f
                                : 0.85f * (
                                    1f - (distance - 1.5f) /
                                    (OutlineRadius - 1.5f)
                                );

                            strongestAlpha = System.Math.Max(
                                strongestAlpha,
                                alpha * strength
                            );
                        }
                    }

                    if (strongestAlpha <= 0f)
                        continue;

                    outputPixels[y * outputWidth + x] =
                        new Color(
                            255,
                            255,
                            255,
                            (byte)(strongestAlpha * 255f)
                        );
                }
            }

            Texture2D outlineTexture = new Texture2D(
                Main.graphics.GraphicsDevice,
                outputWidth,
                outputHeight
            );

            outlineTexture.SetData(outputPixels);

            frameCache[sourceRectangle] = outlineTexture;

            return outlineTexture;
        }

        // Draws the generated alpha-mask outline.
        public static void DrawSpriteOutline(
            SpriteBatch spriteBatch,
            Texture2D texture,
            Rectangle sourceRectangle,
            Vector2 position,
            Vector2 origin,
            float rotation,
            float scale,
            SpriteEffects effects,
            Color outlineColor)
        {
            Texture2D outline = GetOutlineTexture(
                texture,
                sourceRectangle
            );

            Vector2 outlineOrigin = origin +
                new Vector2(OutlinePadding, OutlinePadding);

            spriteBatch.Draw(
                outline,
                position + new Vector2(0f, 4f),
                null,
                outlineColor,
                rotation,
                outlineOrigin,
                scale,
                effects,
                0f
            );
        }

        // Dispose generated textures when the mod unloads.
        public static void ClearCache()
        {
            // Collect all generated outline textures before clearing the cache.
            List<Texture2D> texturesToDispose = new List<Texture2D>();

            foreach (var frameCache in OutlineTextureCache.Values)
            {
                foreach (Texture2D texture in frameCache.Values)
                {
                    if (texture != null)
                        texturesToDispose.Add(texture);
                }
            }

            // Clear the CPU-side caches immediately.
            OutlineTextureCache.Clear();
            SourcePixelCache.Clear();

            // Dispose of graphics resources on the main thread.
            if (texturesToDispose.Count > 0)
            {
                Main.QueueMainThreadAction(() =>
                {
                    foreach (Texture2D texture in texturesToDispose)
                    {
                        texture.Dispose();
                    }
                });
            }
        }

        // Handles cleanup when the mod unloads.
        public class TargetGlowCacheSystem : ModSystem
        {
            public override void Unload()
            {
                TargetGlowDrawing.ClearCache();
            }
        }

        // Draws the outline behind selected NPCs.
        public class TargetGlowNPC : GlobalNPC
        {
            public override bool PreDraw(
                NPC npc,
                SpriteBatch spriteBatch,
                Vector2 screenPos,
                Color drawColor)
            {

                bool isHovered =
                    TargetingSystem.CurrentTargetType ==
                        TargetingSystem.TargetType.NPC &&
                    TargetingSystem.CurrentTargetIndex == npc.whoAmI;

                bool isSelected =
                    PartyTargeting.IsSelectedNPC(npc.whoAmI);

                // Only draw an outline if the NPC is hovered or selected.
                if (!isHovered && !isSelected)
                    return true;

                if (!npc.active || npc.dontTakeDamage)
                    return true;

                Texture2D texture = TextureAssets.Npc[npc.type].Value;

                Rectangle sourceRectangle = npc.frame;

                Vector2 position = npc.position - screenPos +
                    new Vector2(
                        npc.width / 2f,
                        npc.height - sourceRectangle.Height / 2f
                    ) +
                    new Vector2(0f, npc.gfxOffY);

                Vector2 origin = sourceRectangle.Size() / 2f;


                SpriteEffects effects;

                if (npc.type == NPCID.TargetDummy)
                {
                    // Test whether the Target Dummy requires
                    // the opposite horizontal orientation.
                    effects = npc.spriteDirection == 1
                        ? SpriteEffects.None
                        : SpriteEffects.FlipHorizontally;
                }
                else
                {
                    effects = npc.spriteDirection == 1
                        ? SpriteEffects.FlipHorizontally
                        : SpriteEffects.None;
                }


                TargetGlowDrawing.DrawSpriteOutline(
                    spriteBatch,
                    texture,
                    sourceRectangle,
                    position,
                    origin,
                    npc.rotation,
                    npc.scale,
                    effects,
                    isSelected
                        ? TargetGlowDrawing.SelectedTargetColor
                        : TargetGlowDrawing.GetNPCGlowColor(npc)
                );
                return true;
            }
        }

        // Player rendering remains unchanged for now.
        public class TargetGlowPlayerLayer : PlayerDrawLayer
        {
            public override Position GetDefaultPosition()
            {
                return PlayerDrawLayers.BeforeFirstVanillaLayer;
            }

            protected override void Draw(ref PlayerDrawSet drawInfo)
            {
                Player player = drawInfo.drawPlayer;

                bool isHovered =
                    TargetingSystem.CurrentTargetType ==
                        TargetingSystem.TargetType.Player &&
                    TargetingSystem.CurrentTargetIndex == player.whoAmI;

                bool isSelected =
                    PartyTargeting.IsSelectedPlayer(player.whoAmI);

                // Only draw a glow if the player is hovered or selected.
                if (!isHovered && !isSelected)
                    return;

                if (drawInfo.shadow != 0f)
                    return;

                if (!EntityInfo.IsAvailable(player))
                    return;

                Texture2D texture = TargetGlowDrawing.GlowTexture;

                Vector2 origin = texture.Size() / 2f;

                float scale = TargetGlowDrawing.GetGlowScale(
                    player.width,
                    player.height
                );

                DrawData glow = new DrawData(
                    texture,
                    drawInfo.Center - Main.screenPosition,
                    null,
                    isSelected
                        ? TargetGlowDrawing.SelectedTargetColor
                        : TargetGlowDrawing.GetPlayerGlowColor(player),
                    0f,
                    origin,
                    scale,
                    SpriteEffects.None,
                    0f
                );

                drawInfo.DrawDataCache.Add(glow);
            }
        }
    }
}