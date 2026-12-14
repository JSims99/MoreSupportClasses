using MoreSupportClasses.Common.Networking;
using Terraria.GameInput;
using MoreSupportClasses.Common.Entities;
using MoreSupportClasses.Common.Targeting;
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using MoreSupportClasses.Common.Healing;
using MoreSupportClasses.Common.Shielding;
namespace MoreSupportClasses.Common.UI
{
    public class PartyUISystem : ModSystem
    {
        // Layout constants
        private static float WindowWidth => UIOptions.Data.Width;
        private const float HeaderHeight = 26f;
        private const float HeaderButtonWidth = 26f;
        private static float MemberHeight => UIOptions.Data.RowHeight;
        private const float MemberSpacing = 6f;

        // Window state and input
        private static float WindowX => UIWindowState.X + autoOffset.X;
        private static float WindowY => UIWindowState.Y + autoOffset.Y;
        private static Vector2 autoOffset;
        internal static Rectangle PreferredBounds {get;private set;}
        internal static bool IsMoving => ModContent.GetInstance<PartyUISystem>().isDragging;
        internal static bool SettingsVisible {get;private set;}
        private static float windowOpacity = 1f;
        private bool isDragging;
        private readonly UILayout.ManualPlacement manualPlacement=new();
        private Vector2 dragOffset;
        private bool wasLeftMousePressed;
        private bool resetWasRequested;
        private readonly System.Collections.Generic.List<Entity> members = new();
        private int memberOffset;
        private int visibleMembers;

        public override void ModifyInterfaceLayers(
            System.Collections.Generic.List<GameInterfaceLayer> layers)
        {
            int index = layers.FindIndex(
                layer => layer.Name == "Vanilla: Mouse Text"
            );
            if (index == -1)
                return;
            layers.Insert(
                index,
                new LegacyGameInterfaceLayer(
                    "MoreSupportClasses: Party UI",
                    DrawPartyUI,
                    InterfaceScaleType.UI
                )
            );
            layers.Insert(index+1,new LegacyGameInterfaceLayer("MoreSupportClasses: Party menus",DrawPanel,InterfaceScaleType.UI));
        }

        private bool DrawPartyUI()
        {
            if (Main.gameMenu)
                return true;
            Player localPlayer = Main.LocalPlayer;
            if (!localPlayer.active)
                return true;
            SpriteBatch spriteBatch = Main.spriteBatch;
            UIConfig config =
                ModContent.GetInstance<UIConfig>();
            windowOpacity = MathHelper.Clamp(
                UIOptions.Data.Opacity / 100f,
                0.1f,
                1f
            );
            // Reset once when the configuration option is enabled.
            if (config.ResetWindowPosition && !resetWasRequested)
            {
                UIWindowState.ResetPosition();
            }
            resetWasRequested = config.ResetWindowPosition;
            MouseState mouseState = Mouse.GetState();
            bool leftMousePressed =
                mouseState.LeftButton == ButtonState.Pressed;
            bool justClicked =
                leftMousePressed && !wasLeftMousePressed;
            wasLeftMousePressed = leftMousePressed;
            Vector2 mousePosition = Main.MouseScreen;
            autoOffset=Vector2.Zero;
            // Keep single-player testing intact; multiplayer uses actual connected allies.
            members.Clear();
            members.Add(localPlayer);
            if (Main.netMode == NetmodeID.SinglePlayer)
            {
                NPC guide = FindGuide();
                if (guide != null) members.Add(guide);
            }
            else
            {
                for (int i = 0; i < Main.maxPlayers; i++)
                {
                    Player player = Main.player[i];
                    if (i != localPlayer.whoAmI && player.active &&
                        PartyPackets.IsMember(i) &&
                        !TargetValidation.IsPvPEnemy(localPlayer, player))
                        members.Add(player);
                }
            }
            if (UIOptions.Data.Sort != 0) members.Sort((a,b) => {
                int cmp = UIOptions.Data.Sort switch {
                    1 => Debuffs(b).CompareTo(Debuffs(a)),
                    2 => Role(a).CompareTo(Role(b)),
                    3 => Ratio(a).CompareTo(Ratio(b)),
                    4 => ManaRatio(a).CompareTo(ManaRatio(b)),
                    _ => 0 }; return cmp != 0 ? cmp : a.whoAmI.CompareTo(b.whoAmI); });
            else members.Sort((a,b) => { int c = Rank(a).CompareTo(Rank(b)); return c != 0 ? c : a.whoAmI.CompareTo(b.whoAmI); });
            int capacity = Math.Max(1, (int)((UILayout.ScreenH - HeaderHeight) /
                (MemberHeight + MemberSpacing)));
            visibleMembers = Math.Min(members.Count, Math.Min(capacity, UIOptions.Data.MaxRows));
            if(!UIOptions.Data.AutoPlace||isDragging)ClampWindowPosition(visibleMembers);
            int w=(int)WindowWidth;
            int HeightFor(int count)=> (int)(HeaderHeight+(UIWindowState.IsCollapsed?0:count*(MemberHeight+MemberSpacing)));
            PreferredBounds=new Rectangle((int)UIWindowState.X,(int)UIWindowState.Y,w,HeightFor(visibleMembers));
            if(UIOptions.Data.AutoPlace && !isDragging) {
                Rectangle hotbar=AbilityHotbar.GetLayout();
                var placed=UILayout.Place(PreferredBounds,hotbar,manualPlacement);
                // Reduce displayed rows only temporarily; scrolling still reaches all members.
                while(placed.Width==0&&visibleMembers>1&&!UIWindowState.IsCollapsed){visibleMembers--;placed=UILayout.Place(new Rectangle(PreferredBounds.X,PreferredBounds.Y,w,HeightFor(visibleMembers)),hotbar);}
                if(placed.Width==0){ // No safe area: keep a header accessible if it fits, otherwise hide until space returns.
                    placed=UILayout.Place(new Rectangle(PreferredBounds.X,PreferredBounds.Y,w,(int)HeaderHeight),hotbar);
                    visibleMembers=0;
                    if(placed.Width==0){inputBounds=default;if(settingsOpen||partyOpen||filterOpen||PartyPackets.HasInvitation)DrawControls(mousePosition.ToPoint(),false); if(settingsOpen||partyOpen||filterOpen||PartyPackets.HasInvitation){panelMouse=mousePosition.ToPoint();panelClick=justClicked;}return true;}
                }
                autoOffset=new Vector2(placed.X-PreferredBounds.X,placed.Y-PreferredBounds.Y);
            }
            inputBounds=new Rectangle((int)WindowX,(int)WindowY,w,HeightFor(visibleMembers));
            bool panelInput = DrawControls(mousePosition.ToPoint(), justClicked);
            if(!settingsOpen) HandleWindowInput(mousePosition, leftMousePressed, justClicked && !panelInput);
            else { isDragging=false; Main.LocalPlayer.mouseInterface=true; }
            if(!UIOptions.Data.AutoPlace||isDragging)ClampWindowPosition(visibleMembers);
            // Use current dragged bounds, not the pre-input frame, for input capture.
            PreferredBounds=new Rectangle((int)UIWindowState.X,(int)UIWindowState.Y,w,HeightFor(visibleMembers));
            inputBounds=new Rectangle((int)WindowX,(int)WindowY,w,HeightFor(visibleMembers));
            int scrollLimit = Math.Max(0, members.Count - visibleMembers);
            memberOffset = Math.Clamp(memberOffset, 0, scrollLimit);
            if (!UIWindowState.IsCollapsed && scrollLimit > 0)
            {
                var bounds = new Rectangle((int)WindowX, (int)WindowY, (int)WindowWidth,
                    (int)(HeaderHeight + visibleMembers * (MemberHeight + MemberSpacing)));
                if (visibleMembers>0 && !UIOptions.Data.ClickThrough && !panelInput && bounds.Contains(mousePosition.ToPoint()))
                {
                    PlayerInput.LockVanillaMouseScroll("MoreSupportClasses/Party");
                    int delta = PlayerInput.ScrollWheelDeltaForUI;
                    if (delta != 0) memberOffset = Math.Clamp(memberOffset - Math.Sign(delta), 0, scrollLimit);
                }
            }
            DrawHeader(spriteBatch);
            if (UIWindowState.IsCollapsed||visibleMembers==0) return true;
            Point mousePoint = mousePosition.ToPoint();
            for (int row = 0; row < visibleMembers; row++)
            {
                Entity target = members[memberOffset + row];
                bool isPlayer = target is Player;
                Player player = target as Player;
                bool selected = isPlayer ? PartyTargeting.IsSelectedPlayer(target.whoAmI) :
                    PartyTargeting.IsSelectedNPC(target.whoAmI);
                if (!UIOptions.Data.ClickThrough && !panelInput && GetMemberRectangle(row).Contains(mousePoint))
                {
                    localPlayer.mouseInterface = true;
                    if (justClicked && !isDragging && EntityInfo.CanReceiveSupport(target))
                    {
                        Main.mouseLeftRelease=false;
                        if (isPlayer) PartyTargeting.SelectPlayer(target.whoAmI);
                        else PartyTargeting.SelectNPC(target.whoAmI);
                    }
                }
                var mana = isPlayer ? ConnectionState.GetMana(player) : (0, 0);
                string name = isPlayer ? player.name : "Guide";
                if (isPlayer && player.dead) name += " (Dead)";
                if (isPlayer && BossTargets.Count(player.whoAmI) > 0) name = "[Boss x"+BossTargets.Count(player.whoAmI)+"] " + name;
                if (Debuffs(target) > 0) name += " [" + Debuffs(target) + "]";
                DrawMember(spriteBatch, name,
                    isPlayer && player.dead ? 0 : EntityInfo.GetHealth(target),
                    EntityInfo.GetMaxHealth(target), mana.Item1, mana.Item2, isPlayer, row,
                    selected, HealOverTime.GetRemainingHealing(target),
                    ShieldSystem.GetShield(target), ShieldSystem.GetCapacity(target),
                    ShieldPackets.GetWarningStage(target));
            }
            return true;
        }

        private bool settingsOpen, partyOpen, filterOpen;
        private Rectangle inputBounds;
        private bool capturedPress;
        internal static bool MenuCaptures(Point mouse) { var ui=ModContent.GetInstance<PartyUISystem>(); return ui.settingsOpen || ((ui.partyOpen||ui.filterOpen||PartyPackets.HasInvitation)&&ui.panelRect.Contains(mouse)); }
        public override void UpdateUI(GameTime gameTime)
        {
            if(Main.dedServ||Main.gameMenu||!Main.LocalPlayer.active)return;
            var state=Mouse.GetState();
            var mouse=new Point((int)(state.X/Main.UIScale),(int)(state.Y/Main.UIScale));
            // UpdateUI runs before world interaction; drawing alone is too late.
            bool header=inputBounds.Width>0 && new Rectangle(inputBounds.X,inputBounds.Y,inputBounds.Width,(int)HeaderHeight).Contains(mouse);
            bool capture=MenuCaptures(mouse)||isDragging||header||(!UIOptions.Data.ClickThrough&&inputBounds.Contains(mouse))||ModContent.GetInstance<AbilityHotbar>().Captures(mouse);
            bool held=state.LeftButton==ButtonState.Pressed || state.RightButton==ButtonState.Pressed;
            if(!held)capturedPress=false;
            else if(capture)capturedPress=true;
            if(capture||capturedPress){Main.LocalPlayer.mouseInterface=true;PlayerInput.LockVanillaMouseScroll("MoreSupportClasses/UI");if(state.LeftButton==ButtonState.Pressed)Main.mouseLeftRelease=false;if(state.RightButton==ButtonState.Pressed)Main.mouseRightRelease=false;}
        }
        private readonly PartySettingsPanel settingsPanel=new();
        private int inviteOffset;
        private readonly System.Collections.Generic.List<int> inviteCandidates = new();
        private readonly System.Collections.Generic.Dictionary<int,int> order = new();
        private int Rank(Entity e) => e == Main.LocalPlayer ? -1 : e is Player && order.TryGetValue(e.whoAmI, out int rank) ? rank : 1000 + e.whoAmI;
        private static float Ratio(Entity e) => EntityInfo.GetHealth(e) / (float)Math.Max(1, EntityInfo.GetMaxHealth(e));
        private static float ManaRatio(Entity e) { if (e is not Player p) return 2; var m = ConnectionState.GetMana(p); return m.Item1 / (float)Math.Max(1,m.Item2); }
        private static int Role(Entity e) => e is Player p ? PartyPackets.GetRole(p.whoAmI) : 4;
        private static int Debuffs(Entity e) { if (e is not Player p) return 0; int n=0; foreach(int id in p.buffType) if(id > 0 && id < Main.debuff.Length && Main.debuff[id]) n++; return n; }
        private bool DrawControls(Point mouse, bool click)
        {
            int x=(int)WindowX, y=(int)WindowY;
            var gear=new Rectangle(x+(int)WindowWidth-78,y,26,26);
            var party=new Rectangle(x+(int)WindowWidth-104,y,26,26);
            var filter=new Rectangle(x+(int)WindowWidth-130,y,26,26);
            bool used=false;
            if (!settingsOpen && (gear.Contains(mouse) || party.Contains(mouse) || filter.Contains(mouse))) {
                Main.LocalPlayer.mouseInterface=true; used=true;
                if(click) {
                    if(gear.Contains(mouse)){settingsOpen=true;settingsPanel.Open();partyOpen=filterOpen=false;}
                    else if(party.Contains(mouse)){partyOpen=!partyOpen;filterOpen=false;if(partyOpen)inviteOffset=0;}
                    else {filterOpen=!filterOpen;partyOpen=false;}
                    SettingsVisible=settingsOpen;Main.mouseLeftRelease=false;
                }
            }
            if (!settingsOpen && !partyOpen && !filterOpen && !PartyPackets.HasInvitation) return used;
            int sw=(int)(UILayout.ScreenW), sh=(int)(UILayout.ScreenH);
            int px=Math.Clamp(x+(int)WindowWidth+8,0,Math.Max(0,sw-250));
            if(px < x+(int)WindowWidth && x>=258) px=x-258;
            int py=Math.Clamp(y,0,Math.Max(0,sh-410));
            // Panels are drawn in a later interface layer so they stay above member rows.
            int panelHeight=filterOpen? (PartyPackets.HasInvitation?200:155):410;
            py=Math.Clamp(y,0,Math.Max(0,sh-panelHeight));
            panelRect=settingsOpen ? settingsPanel.GetBounds(sw,sh) : new Rectangle(px,py,Math.Min(250,sw),Math.Min(panelHeight,sh)); panelMouse=mouse; panelClick=click&&!used;
            return used || settingsOpen || panelRect.Contains(mouse);
        }
        private Rectangle panelRect;
        private Point panelMouse;
        private bool panelClick;
        private bool DrawPanel()
        {
            if(Main.gameMenu || !Main.LocalPlayer.active || (!settingsOpen&&!partyOpen&&!filterOpen&&!PartyPackets.HasInvitation)) return true;
            var r=panelRect; if(r.Width==0) return true;
            if(settingsOpen) { settingsPanel.Draw(r,panelMouse,panelClick,()=>{settingsOpen=false;SettingsVisible=false;}); return true; }
            settingsPanel.Release();
            UIOptions.Fill(r, UIOptions.Panel); int y=r.Y+5;
            bool Button(string text, Action action) { if(y+22>r.Bottom) return false; var b=new Rectangle(r.X+5,y,r.Width-10,21); y+=24; bool over=b.Contains(panelMouse); UIOptions.Fill(b,over?UIOptions.Edge:new Color(42,52,68)); Utils.DrawBorderString(Main.spriteBatch,text,new Vector2(b.X+4,b.Y+2),Color.White,.72f); if(over&&panelClick){action(); Main.mouseLeftRelease=false;} return over; }
            if(r.Contains(panelMouse)) Main.LocalPlayer.mouseInterface=true;
            if(PartyPackets.HasInvitation) { Button("Accept invitation: "+PartyPackets.InviterName,()=>PartyPackets.Request("accept")); Button("Decline invitation",()=>PartyPackets.Request("decline")); }
            if(filterOpen) {
                string[] modes={"Default / manual","Debuffs","Role","Health (lowest first)","Mana (lowest first)"};
                for(int i=0;i<modes.Length;i++){int mode=i;Button((UIOptions.Data.Sort==i?"[x] ":"[ ] ")+modes[i],()=>{UIOptions.Data.Sort=mode;memberOffset=0;UIOptions.Save();filterOpen=false;});}
                Button("Close filter menu",()=>filterOpen=false);
            }
            if(partyOpen) {
                Button("Your role: "+PartyPackets.RoleName(PartyPackets.LocalRole),()=>PartyPackets.SetRole((byte)((PartyPackets.LocalRole+1)%4)));
                Button("Leave party",()=>PartyPackets.Request("leave"));
                Button("Move selected member up",()=>MoveSelected(-1)); Button("Move selected member down",()=>MoveSelected(1));
                // Reserve the footer before choosing a page size, including when an invitation is pending.
                y+=10;
                void Label(string text)
                {
                    if(y+20>r.Bottom)return;
                    Utils.DrawBorderString(Main.spriteBatch,text,new Vector2(r.X+8,y+2),Color.LightGray,.72f);
                    y+=24;
                }
                Label("Invite players");
                inviteCandidates.Clear();
                if(Main.netMode==NetmodeID.MultiplayerClient)
                {
                    for(int pi=0;pi<Main.maxPlayers;pi++)
                    {
                        Player p=Main.player[pi];
                        if(!p.active || pi==Main.myPlayer || PartyPackets.IsMember(pi) || TargetValidation.IsPvPEnemy(Main.LocalPlayer,p))continue;
                        inviteCandidates.Add(pi);
                    }
                }
                if(Main.netMode!=NetmodeID.MultiplayerClient)
                    Label("Available in multiplayer");
                else if(inviteCandidates.Count==0)
                    Label("No available players");
                else
                {
                    int pageSize=Math.Max(1,Math.Min(5,(r.Bottom-y-77)/24));
                    int pages=(inviteCandidates.Count+pageSize-1)/pageSize;
                    int page=Math.Clamp(inviteOffset/pageSize,0,pages-1);
                    inviteOffset=page*pageSize;
                    for(int i=inviteOffset;i<Math.Min(inviteOffset+pageSize,inviteCandidates.Count);i++)
                    {
                        int id=inviteCandidates[i];
                        Button("Invite "+Main.player[id].name,()=>PartyPackets.Request("invite",id));
                    }
                    if(pages>1 && y+48<=r.Bottom)
                    {
                        Label($"Page {page+1} of {pages}");
                        int half=(r.Width-14)/2;
                        void Nav(string text,int x,bool enabled,Action action)
                        {
                            var b=new Rectangle(x,y,half,21);
                            bool over=enabled&&b.Contains(panelMouse);
                            UIOptions.Fill(b,over?UIOptions.Edge:new Color(42,52,68));
                            Utils.DrawBorderString(Main.spriteBatch,text,new Vector2(b.X+5,b.Y+2),enabled?Color.White:Color.Gray,.72f);
                            if(over&&panelClick){action();Main.mouseLeftRelease=false;}
                        }
                        Nav("< Previous",r.X+5,page>0,()=>inviteOffset=(page-1)*pageSize);
                        Nav("Next >",r.Right-5-half,page+1<pages,()=>inviteOffset=(page+1)*pageSize);
                        y+=24;
                    }
                }
                Button("Close party menu",()=>partyOpen=false);
            }
            return true;
        }
        private void MoveSelected(int direction) {
            var list=members.FindAll(e=>e is Player && e!=Main.LocalPlayer); list.Sort((a,b)=>Rank(a).CompareTo(Rank(b)));
            int i=list.FindIndex(e=>PartyTargeting.IsSelectedPlayer(e.whoAmI)), j=i+direction;
            if(i<0||j<0||j>=list.Count)return; (list[i],list[j])=(list[j],list[i]); for(int k=0;k<list.Count;k++)order[list[k].whoAmI]=k;
            UIOptions.Data.Sort=0; UIOptions.Save();
        }
        public override void OnWorldUnload()
        {
            settingsPanel.Release(); settingsOpen=partyOpen=filterOpen=false;inputBounds=default;capturedPress=false; SettingsVisible=false; PreferredBounds=default; panelRect=default; order.Clear(); members.Clear(); inviteCandidates.Clear(); inviteOffset=0; memberOffset = 0; visibleMembers = 0;
            isDragging = false; wasLeftMousePressed = false; manualPlacement.Clear();
        }

        public override void Unload()
        {
            SettingsVisible=false;PreferredBounds=default;inputBounds=default;panelRect=default;
            members.Clear();inviteCandidates.Clear();order.Clear();
            settingsPanel.Dispose();
        }

        private static NPC FindGuide()
        {
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.type == NPCID.Guide)
                    return npc;
            }
            return null;
        }

        private static Rectangle GetMemberRectangle(int memberIndex)
        {
            float y = WindowY + HeaderHeight + MemberSpacing +
                memberIndex * (MemberHeight + MemberSpacing);
            return new Rectangle(
                (int)WindowX,
                (int)y,
                (int)WindowWidth,
                (int)MemberHeight
            );
        }

        private static void DrawMember(
            SpriteBatch spriteBatch,
            string name,
            int health,
            int maxHealth,
            int mana,
            int maxMana,
            bool showMana,
            int memberIndex,
            bool isSelected,
            int incomingHealing,
            int shielding,
            int shieldCapacity,
            byte shieldWarning)
        {
            float y = WindowY + HeaderHeight + MemberSpacing +
                memberIndex * (MemberHeight + MemberSpacing);
            Rectangle background = new Rectangle(
                (int)WindowX,
                (int)y,
                (int)WindowWidth,
                (int)MemberHeight
            );
            DrawRectangle(
                spriteBatch,
                background,
                isSelected
                    ? new Color(55, 80, 115, 235)
                    : UIOptions.Panel
            );
            Utils.DrawBorderString(
                spriteBatch,
                name,
                new Vector2(WindowX + 10f, y + 3f),
                Color.White * windowOpacity,
                0.8f
            );
            if (UIOptions.Data.Theme == 1 || UIOptions.Data.Theme == 2) {
                DrawRectangle(spriteBatch, new Rectangle(background.X, background.Y, background.Width, 1), UIOptions.Edge);
                DrawRectangle(spriteBatch, new Rectangle(background.X, background.Y, 1, background.Height), UIOptions.Edge);
                DrawRectangle(spriteBatch, new Rectangle(background.Right-1, background.Y, 1, background.Height), UIOptions.Edge);
                DrawRectangle(spriteBatch, new Rectangle(background.X, background.Bottom - 1, background.Width, 1), UIOptions.Edge);
            }
            if(name.StartsWith("[Boss")) DrawRectangle(spriteBatch,new Rectangle(background.X,background.Y,background.Width,2),new Color(230,90,80));
            // Health bar
            float healthPercent = maxHealth > 0
                ? MathHelper.Clamp(
                    (float)health / maxHealth, 0f, 1f)
                : 0f;
            Rectangle healthBackground = new Rectangle(
                (int)WindowX + 10,
                (int)y + (int)Math.Round(MemberHeight * .37f),
                (int)WindowWidth - 20,
                Math.Max(12, (int)(MemberHeight * .25f))
            );
            DrawRectangle(
                spriteBatch,
                healthBackground,
                UIOptions.Data.VisionMode == 0 ? new Color(65,30,35) : new Color(47,49,57)
            );
            Rectangle healthBar = new Rectangle(
                healthBackground.X,
                healthBackground.Y,
                (int)(healthBackground.Width * healthPercent),
                healthBackground.Height
            );
            DrawRectangle(
                spriteBatch,
                healthBar,
                UIOptions.Health
            );
            // Predicted incoming healing.
            if (incomingHealing > 0 && maxHealth > 0)
            {
                int predictedHealth = Math.Min(
                    maxHealth,
                    Math.Max(0, health) + incomingHealing
                );
                float predictedPercent = MathHelper.Clamp(
                    (float)predictedHealth / maxHealth,
                    0f,
                    1f
                );
                int predictedWidth = (int)(
                    healthBackground.Width * predictedPercent
                );
                int incomingWidth =
                    predictedWidth - healthBar.Width;
                if (incomingWidth > 0)
                {
                    Rectangle incomingHealingBar = new Rectangle(
                        healthBar.Right,
                        healthBackground.Y,
                        incomingWidth,
                        healthBackground.Height
                    );
                    DrawRectangle(
                        spriteBatch,
                        incomingHealingBar,
                        UIOptions.Prediction
                    );
                }
            }

            DrawShieldBar(
                spriteBatch,
                healthBackground,
                shielding,
                shieldCapacity,
                shieldWarning
            );
            // Mana bar
            if (showMana)
            {
                float manaPercent = maxMana > 0
                    ? MathHelper.Clamp(
                        (float)mana / maxMana, 0f, 1f)
                    : 0f;
                Rectangle manaBackground = new Rectangle(
                    (int)WindowX + 10,
                    healthBackground.Bottom + 6,
                    (int)WindowWidth - 20,
                    9
                );
                DrawRectangle(
                    spriteBatch,
                    manaBackground,
                    new Color(25, 35, 70)
                );
                Rectangle manaBar = new Rectangle(
                    manaBackground.X,
                    manaBackground.Y,
                    (int)(manaBackground.Width * manaPercent),
                    manaBackground.Height
                );
                DrawRectangle(
                    spriteBatch,
                    manaBar,
                    UIOptions.Mana
                );
            }
            // Health numbers

            string healthText = $"{health}/{maxHealth}";

            string shieldText = shielding > 0
                ? $" +{shielding}"
                : string.Empty;

            const float textScale = 0.65f;

            var font = FontAssets.MouseText.Value;

            Vector2 healthTextSize =
                font.MeasureString(healthText) * textScale;

            Vector2 shieldTextSize =
                shielding > 0
                    ? font.MeasureString(shieldText) * textScale
                    : Vector2.Zero;

            float totalTextWidth =
                healthTextSize.X + shieldTextSize.X;

            const float verticalTextOffset = 2f;

            Vector2 healthTextPosition = new Vector2(
                healthBackground.Right - totalTextWidth - 4f,
                healthBackground.Center.Y - healthTextSize.Y / 2.5f
                    + verticalTextOffset
            );

            Utils.DrawBorderString(
                spriteBatch,
                healthText,
                healthTextPosition,
                Color.White * windowOpacity,
                textScale
            );

            if (shielding > 0)
            {
                Vector2 shieldTextPosition = new Vector2(
                    healthTextPosition.X + healthTextSize.X,
                    healthTextPosition.Y
                );

                Utils.DrawBorderString(
                    spriteBatch,
                    shieldText,
                    shieldTextPosition,
                    UIOptions.Shield * windowOpacity,
                    textScale
                );
            }
        }

        private void DrawHeader(SpriteBatch spriteBatch)
        {
            Rectangle header = new Rectangle(
                (int)WindowX,
                (int)WindowY,
                (int)WindowWidth,
                (int)HeaderHeight
            );
            Rectangle collapseButton = new Rectangle(
                header.Right - (int)HeaderButtonWidth,
                header.Y,
                (int)HeaderButtonWidth,
                header.Height
            );
            Rectangle lockButton = new Rectangle(
                collapseButton.X - (int)HeaderButtonWidth,
                header.Y,
                (int)HeaderButtonWidth,
                header.Height
            );
            DrawRectangle(
                spriteBatch,
                header,
                new Color(25, 35, 50, 240)
            );
            DrawRectangle(
                spriteBatch,
                lockButton,
                UIWindowState.IsLocked
                    ? new Color(110, 65, 65)
                    : new Color(45, 65, 85)
            );
            DrawRectangle(
                spriteBatch,
                collapseButton,
                new Color(45, 65, 85)
            );
            Utils.DrawBorderString(
                spriteBatch,
                WindowWidth>=260 && members.Count > visibleMembers && !UIWindowState.IsCollapsed
                    ? $"Party {memberOffset + 1}-{memberOffset + visibleMembers}/{members.Count}"
                    : "Party",
                new Vector2(header.X + 8, header.Y + 4),
                Color.White * windowOpacity,
                0.8f
            );
            UIOptions.Fill(new Rectangle(header.Right-78,header.Y,26,26),UIOptions.Edge);
            UIOptions.Fill(new Rectangle(header.Right-104,header.Y,26,26),UIOptions.Edge);
            UIHeaderIcons.Draw(new Rectangle(header.Right-78,header.Y,26,26),0,Color.White*windowOpacity);
            UIHeaderIcons.Draw(new Rectangle(header.Right-104,header.Y,26,26),1,Color.White*windowOpacity);
            UIOptions.Fill(new Rectangle(header.Right-130,header.Y,26,26),UIOptions.Edge);
            UIHeaderIcons.Draw(new Rectangle(header.Right-130,header.Y,26,26),4,Color.White*windowOpacity);
            UIHeaderIcons.Draw(lockButton,UIWindowState.IsLocked?2:3,Color.White*windowOpacity);
            Utils.DrawBorderString(
                spriteBatch,
                UIWindowState.IsCollapsed ? "+" : "-",
                new Vector2(
                    collapseButton.X + 8,
                    collapseButton.Y + 4
                ),
                Color.White * windowOpacity,
                0.8f
            );
        }

        private void HandleWindowInput(
            Vector2 mousePosition,
            bool leftMousePressed,
            bool justClicked)
        {
            Rectangle header = new Rectangle(
                (int)WindowX,
                (int)WindowY,
                (int)WindowWidth,
                (int)HeaderHeight
            );
            Rectangle collapseButton = new Rectangle(
                header.Right - (int)HeaderButtonWidth,
                header.Y,
                (int)HeaderButtonWidth,
                header.Height
            );
            Rectangle lockButton = new Rectangle(
                collapseButton.X - (int)HeaderButtonWidth,
                header.Y,
                (int)HeaderButtonWidth,
                header.Height
            );
            Point mousePoint = mousePosition.ToPoint();
            if (header.Contains(mousePoint) || isDragging)
            {
                Main.LocalPlayer.mouseInterface = true;
            }
            if (justClicked)
            {
                if(header.Contains(mousePoint))Main.mouseLeftRelease=false;
                if (collapseButton.Contains(mousePoint))
                {
                    UIWindowState.IsCollapsed =
                        !UIWindowState.IsCollapsed;
                    UIWindowState.SaveSettings();
                }
                else if (lockButton.Contains(mousePoint))
                {
                    UIWindowState.IsLocked =
                        !UIWindowState.IsLocked;
                    UIWindowState.SaveSettings();UIOptions.Save();
                }
                else if (
                    header.Contains(mousePoint) &&
                    !UIWindowState.IsLocked)
                {
                    UIWindowState.X=WindowX; UIWindowState.Y=WindowY; autoOffset=Vector2.Zero;
                    isDragging = true;
                    dragOffset = mousePosition -
                        new Vector2(WindowX, WindowY);
                }
            }
            if (isDragging)
            {
                if (leftMousePressed)
                {
                    UIWindowState.X =
                        mousePosition.X - dragOffset.X;
                    UIWindowState.Y =
                        mousePosition.Y - dragOffset.Y;
                }
                else
                {
                    ClampWindowPosition(visibleMembers);
                    manualPlacement.Remember(new Rectangle((int)UIWindowState.X,(int)UIWindowState.Y,(int)WindowWidth,
                        (int)(HeaderHeight+(UIWindowState.IsCollapsed?0:visibleMembers*(MemberHeight+MemberSpacing)))));
                    isDragging = false;
                    UIWindowState.SaveSettings();
                }
            }
        }

        private static void ClampWindowPosition(
            int memberCount)
        {
            float screenWidth =
                UILayout.ScreenW;
            float screenHeight =
                UILayout.ScreenH;
            float windowHeight = HeaderHeight;
            if (!UIWindowState.IsCollapsed)
            {
                windowHeight += memberCount *
                    (MemberHeight + MemberSpacing);
            }
            float maxX = Math.Max(
                0f,
                screenWidth - WindowWidth
            );
            float maxY = Math.Max(
                0f,
                screenHeight - windowHeight
            );
            UIWindowState.X = MathHelper.Clamp(
                UIWindowState.X,
                0f,
                maxX
            );
            UIWindowState.Y = MathHelper.Clamp(
                UIWindowState.Y,
                0f,
                maxY
            );
        }

        private static void DrawRectangle(
            SpriteBatch spriteBatch,
            Rectangle rectangle,
            Color color)
        {
            spriteBatch.Draw(
                TextureAssets.MagicPixel.Value,
                rectangle,
                color * windowOpacity
            );
        }

        private static void DrawShieldBar(
            SpriteBatch spriteBatch,
            Rectangle healthBackground,
            int shielding,
            int shieldCapacity,
            byte shieldWarning)
        {
            if (shielding <= 0 || shieldCapacity <= 0)
                return;
            const int thickness = 3;
            Rectangle outer = new Rectangle(
                healthBackground.X - thickness,
                healthBackground.Y - thickness,
                healthBackground.Width + thickness * 2,
                healthBackground.Height + thickness * 2
            );
            float shieldPercent = MathHelper.Clamp(
                (float)shielding / shieldCapacity,
                0f,
                1f
            );
            int filledWidth = (int)Math.Ceiling(
                outer.Width * shieldPercent
            );
            Color backgroundColor =
                UIOptions.Shield * .38f;
            // Fade only the gold casing, not the health or numeric text.
            // Render locally; no packets are sent for individual flashes.
            float brightness = 1f;
            if (shieldWarning != 0)
            {
                ulong period = shieldWarning == 2 ? 24UL : 60UL;
                double phase = (Main.GameUpdateCount % period) / (double)period;
                brightness = 0.30f + 0.70f * (float)(0.5 + 0.5 * Math.Cos(phase * Math.PI * 2));
            }
            Color shieldColor = UIOptions.Shield * brightness;
            // Draw the depleted portion of the casing.
            DrawRectangle(
                spriteBatch,
                new Rectangle(
                    outer.X,
                    outer.Y,
                    outer.Width,
                    thickness
                ),
                backgroundColor
            );
            DrawRectangle(
                spriteBatch,
                new Rectangle(
                    outer.X,
                    outer.Bottom - thickness,
                    outer.Width,
                    thickness
                ),
                backgroundColor
            );
            DrawRectangle(
                spriteBatch,
                new Rectangle(
                    outer.X,
                    outer.Y + thickness,
                    thickness,
                    healthBackground.Height
                ),
                backgroundColor
            );
            DrawRectangle(
                spriteBatch,
                new Rectangle(
                    outer.Right - thickness,
                    outer.Y + thickness,
                    thickness,
                    healthBackground.Height
                ),
                backgroundColor
            );
            // Draw remaining shielding from left to right.
            DrawRectangle(
                spriteBatch,
                new Rectangle(
                    outer.X,
                    outer.Y,
                    filledWidth,
                    thickness
                ),
                shieldColor
            );
            DrawRectangle(
                spriteBatch,
                new Rectangle(
                    outer.X,
                    outer.Bottom - thickness,
                    filledWidth,
                    thickness
                ),
                shieldColor
            );
            int leftWidth = Math.Min(
                thickness,
                filledWidth
            );
            DrawRectangle(
                spriteBatch,
                new Rectangle(
                    outer.X,
                    outer.Y + thickness,
                    leftWidth,
                    healthBackground.Height
                ),
                shieldColor
            );
            int rightWidth = (int)MathHelper.Clamp(
                filledWidth - outer.Width + thickness,
                0,
                thickness
            );
            if (rightWidth > 0)
            {
                DrawRectangle(
                    spriteBatch,
                    new Rectangle(
                        outer.Right - thickness,
                        outer.Y + thickness,
                        rightWidth,
                        healthBackground.Height
                    ),
                    shieldColor
                );
            }
        }
    }
}
