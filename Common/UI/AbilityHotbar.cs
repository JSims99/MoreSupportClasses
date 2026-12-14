using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MoreSupportClasses.Common.Abilities;
using MoreSupportClasses.Common.Input;
using MoreSupportClasses.Common.Players;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace MoreSupportClasses.Common.UI
{
    public class AbilityHotbar : ModSystem
    {
        private Asset<Texture2D>[] icons;
        private int editingSlot = -1;
        private bool previousLeft;
        private static int SlotSize => UIOptions.Data.HotbarSize; private static int Gap => UIOptions.Data.HotbarGap;
        private bool dragging;
        private readonly UILayout.ManualPlacement manualPlacement=new();
        private Rectangle menuBounds;
        internal bool Captures(Point mouse) => !PartyUISystem.SettingsVisible && (dragging || (menuBounds.Width>0 && Main.playerInventory && menuBounds.Contains(mouse)) || (Bounds.Width>0 && Bounds.Contains(mouse) && (Main.playerInventory || !UIOptions.Data.HotbarClickThrough || (!UIOptions.Data.HotbarLocked && mouse.Y<Bounds.Y+17))));
        internal static Rectangle Bounds {get;private set;}
        private Point dragOffset;
        private static Color Panel => UIOptions.Data.HotbarTheme switch {1=>new Color(38,29,49,235),2=>new Color(48,52,58,245),_=>new Color(25,35,50,235)};
        private static Color Edge => UIOptions.Data.HotbarTheme==1?new Color(175,135,85):new Color(85,103,130);
        private static readonly Color Gold = new(225, 195, 105);

        public override void Load()
        {
            if (Main.dedServ) return;
            icons = new Asset<Texture2D>[4];
            const string root = "MoreSupportClasses/Assets/Priest/Abilities/";
            icons[1] = ModContent.Request<Texture2D>(root + "LesserHeal");
            icons[2] = ModContent.Request<Texture2D>(root + "Benediction");
            icons[3] = ModContent.Request<Texture2D>(root + "Sanctom");
        }

        public override void Unload() { icons = null; OnWorldUnload(); }
        public override void OnWorldUnload() { editingSlot = -1; previousLeft = false; dragging=false; Bounds=default; menuBounds=default; manualPlacement.Clear(); }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            if (Main.dedServ) return;
            int index = layers.FindIndex(layer => layer.Name == "MoreSupportClasses: Party menus");
            if(index<0)index=layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
            if (index >= 0) layers.Insert(index, new LegacyGameInterfaceLayer(
                "MoreSupportClasses: Ability Hotbar", Draw, InterfaceScaleType.UI));
        }

        private static ModKeybind Keybind(int index) => index switch
        {
            0 => AbilityKeybinds.Ability1, 1 => AbilityKeybinds.Ability2,
            2 => AbilityKeybinds.Ability3, _ => AbilityKeybinds.Ability4
        };

        private static string KeyLabel(int index)
        {
            var keys = Keybind(index)?.GetAssignedKeys();
            return keys != null && keys.Count > 0 ? keys[0] : "—";
        }

        private static void Fill(Rectangle rect, Color color) =>
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, rect, color * (UIOptions.Data.HotbarOpacity/100f));

        private static void Frame(Rectangle rect, Color color)
        {
            Fill(rect, color);
            Fill(new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4), Panel);
        }

        private void DrawIcon(SupportAbilityId id, Rectangle rect, bool available)
        {
            if (id == SupportAbilityId.None || icons == null || (uint)id >= (uint)icons.Length) return;
            var asset = icons[(int)id];
            if (asset == null || !asset.IsLoaded) return;
            Main.spriteBatch.Draw(asset.Value, rect, (available ? Color.White : Color.Gray) * (UIOptions.Data.HotbarOpacity/100f));
        }

        internal static Rectangle GetLayout(bool moving=false)
        {
            if(Main.gameMenu||Main.dedServ||!Main.LocalPlayer.active||!Main.LocalPlayer.GetModPlayer<SupportPlayer>().HasClass(SupportClass.Priest))return default;
            int w=SlotSize*4+Gap*3,h=SlotSize+(UIOptions.Data.HotbarLocked?0:17);
            var r=UILayout.Clamp(new Rectangle(UIOptions.Data.HotbarX>=0?UIOptions.Data.HotbarX:(UILayout.ScreenW-w)/2,UIOptions.Data.HotbarY>=0?UIOptions.Data.HotbarY:UILayout.ScreenH-h-27,w,h));
            // Other windows query this method too; honor an active drag in those queries.
            bool activeDrag=moving||ModContent.GetInstance<AbilityHotbar>().dragging;
            if(UIOptions.Data.HotbarAutoPlace&&!activeDrag)
                return UILayout.Place(r,(!UIOptions.Data.AutoPlace||PartyUISystem.IsMoving)?PartyUISystem.PreferredBounds:default,ModContent.GetInstance<AbilityHotbar>().manualPlacement);
            return r;
        }
        private bool Draw()
        {
            menuBounds=default;
            bool held=Microsoft.Xna.Framework.Input.Mouse.GetState().LeftButton==Microsoft.Xna.Framework.Input.ButtonState.Pressed;
            bool click=held&&!previousLeft;previousLeft=held;
            if (Main.gameMenu || Main.dedServ || !Main.LocalPlayer.active) { Bounds=default; dragging=false; return true; }
            Player player = Main.LocalPlayer;
            if (!player.GetModPlayer<SupportPlayer>().HasClass(SupportClass.Priest))
            { editingSlot = -1; Bounds=default; dragging=false; return true; }
            var loadout = player.GetModPlayer<AbilityLoadoutPlayer>();
            bool edit = Main.playerInventory && !player.dead;
            if (!edit) editingSlot = -1;
            int width = SlotSize * 4 + Gap * 3;
            if(UIOptions.Data.HotbarLocked)dragging=false;
            Rectangle layout=GetLayout(dragging);Bounds=layout;
            if(layout.Width==0){editingSlot=-1;dragging=false;return true;}
            int x=layout.X,y=layout.Y+(UIOptions.Data.HotbarLocked?0:17);
            Point mouse = Main.MouseScreen.ToPoint();
            if(PartyUISystem.SettingsVisible){editingSlot=-1;if(dragging){dragging=false;UIOptions.Save();}Bounds=default;return true;}
            bool covered=PartyUISystem.MenuCaptures(mouse);
            if(covered && !dragging){editingSlot=-1;click=false;}
            var handle=new Rectangle(x,y-17,width,15);
            if(!UIOptions.Data.HotbarLocked){if(!covered&&handle.Contains(mouse)){player.mouseInterface=true;if(click){dragging=true;UIOptions.Data.HotbarX=layout.X;UIOptions.Data.HotbarY=layout.Y;dragOffset=new Point(mouse.X-layout.X,mouse.Y-layout.Y);Main.mouseLeftRelease=false;}}}
            if(dragging)
            {
                player.mouseInterface=true;
                if(held)
                {
                    layout=UILayout.Clamp(new Rectangle(mouse.X-dragOffset.X,mouse.Y-dragOffset.Y,layout.Width,layout.Height));
                    UIOptions.Data.HotbarX=layout.X;
                    UIOptions.Data.HotbarY=layout.Y;
                    Bounds=layout;
                    x=layout.X; y=layout.Y+17;
                    handle=new Rectangle(x,y-17,width,15);
                }
                else { dragging=false; manualPlacement.Remember(layout); UIOptions.Save(); }
            }
            if(!UIOptions.Data.HotbarLocked)
            {
                Fill(handle,Edge);
                Fill(new Rectangle(handle.Center.X-12,handle.Center.Y-2,24,2),Color.LightGray);
                Fill(new Rectangle(handle.Center.X-12,handle.Center.Y+3,24,2),Color.LightGray);
            }
            SupportAbilityId hovered = SupportAbilityId.None;
            bool hovering = false, consumed = false;
            for (int i = 0; i < 4; i++)
            {
                Rectangle rect = new(x + i * (SlotSize + Gap), y, SlotSize, SlotSize);
                var id = loadout.GetAssignment(i);
                bool over = !dragging && !covered && rect.Contains(mouse) && (edit || !UIOptions.Data.HotbarClickThrough);
                Frame(rect, editingSlot == i || over ? Gold : Edge);
                int iconSize=System.Math.Max(16,SlotSize-16);
                DrawIcon(id, new Rectangle(rect.Center.X-iconSize/2, rect.Y + 3, iconSize, iconSize), !player.dead && AbilityCatalog.IsAvailable(player, id));
                if(UIOptions.Data.HotbarKeyLabels) Utils.DrawBorderString(Main.spriteBatch, KeyLabel(i), new Vector2(rect.X + 4, rect.Bottom - 16), Color.White*(UIOptions.Data.HotbarOpacity/100f), .65f);
                if (!over) continue;
                hovering = true; hovered = id; player.mouseInterface = true;
                if (edit && click && !dragging) { editingSlot = editingSlot == i ? -1 : i; consumed = true; }
            }
            if (editingSlot >= 0)
            {
                Rectangle menu = UILayout.Clamp(new Rectangle(x, layout.Y>=122?layout.Y-122:y+SlotSize+4, System.Math.Max(width,175), 118));
                menuBounds=menu;
                Frame(menu, Edge);
                for (int i = 0; i < AbilityCatalog.Choices.Length; i++)
                {
                    var id = AbilityCatalog.Choices[i];
                    Rectangle option = new(menu.X + 4, menu.Y + 4 + i * 27, menu.Width - 8, 25);
                    bool over = option.Contains(mouse);
                    if (over) Fill(option, new Color(55, 80, 115));
                    DrawIcon(id, new Rectangle(option.X + 2, option.Y + 2, 21, 21), true);
                    Utils.DrawBorderString(Main.spriteBatch, AbilityCatalog.Name(id), new Vector2(option.X + 28, option.Y + 4), Color.White, .8f);
                    if (over && click) { loadout.Assign(editingSlot, id); editingSlot = -1; consumed = true; break; }
                }
                if (menu.Contains(mouse)) { player.mouseInterface = true; hovering = false; }
                else if (click && !consumed) editingSlot = -1;
            }
            if (consumed||dragging) Main.mouseLeftRelease = false;
            if (hovering && editingSlot < 0)
            {
                string text = AbilityCatalog.Name(hovered) + " — " + AbilityCatalog.Description(hovered);
                Vector2 size = FontAssets.MouseText.Value.MeasureString(text) * .75f;
                int tooltipX = (int)MathHelper.Clamp(x + width / 2f - size.X / 2, 4, System.Math.Max(4, UILayout.ScreenW - size.X - 12));
                Rectangle tip = UILayout.Clamp(new Rectangle(tooltipX, layout.Y>=27?layout.Y-27:y+SlotSize+4, (int)size.X + 10, 24));
                Fill(tip, Panel);
                Utils.DrawBorderString(Main.spriteBatch, text, new Vector2(tip.X + 5, tip.Y + 3), Color.White, .75f);
            }
            // Inventory hint is a transient label, not part of the draggable bounds.
            if(edit && !hovering && editingSlot<0 && !dragging)
            {
                int hintY=layout.Bottom+18<=UILayout.ScreenH?layout.Bottom+2:layout.Y-18;
                if(hintY>=0) Utils.DrawBorderString(Main.spriteBatch,"Click a slot to assign",new Vector2(x,hintY),Color.White,.65f);
            }
            return true;
        }
    }
}
