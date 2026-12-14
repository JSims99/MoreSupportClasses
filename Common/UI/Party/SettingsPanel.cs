using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;

namespace MoreSupportClasses.Common.UI
{
    // Client-only settings view. No gameplay state or packet formats are changed.
    internal sealed class PartySettingsPanel : IDisposable
    {
        private int page, bar, scroll;
        private string captured;
        private bool dirty;
        private Texture2D wheel;
        private Rectangle content;
        private Rectangle scrollViewport;
        private bool pinWheel;
        private Point mouse;
        private bool click, held;
        private int y;
        private float hue, saturation, value=1;
        private bool colorLoaded;
        private static readonly Color Surface=new(28,39,57), ButtonColor=new(48,64,85), Accent=new(115,164,220);
        private static readonly string[] Tabs={"Layout","Colors","Style"};
        private static readonly int[] HotbarSizes={32,40,48,56,64,80};
        private static readonly string[] VisionNames={"Off","Protanopia","Deuteranopia","Tritanopia"};
        private static readonly string[] BarNames={"Health","Mana","Shield"};
        private static readonly string[] ThemeNames={"Classic","Trimmed","Slate"};
        private static readonly string[] Names={"Tiny","Small","Default","Medium","Large","Huge"};
        private const int ResizeMargin = 7;
        private Rectangle bounds, resizeStart;
        private Point resizeMouse;
        private int resizeScreenW,resizeScreenH;
        private int resizeEdges; // left=1, right=2, top=4, bottom=8
        internal Rectangle GetBounds(int sw,int sh)
        {
            int maxW=Math.Max(1,sw), maxH=Math.Max(1,sh);
            int minW=Math.Min(420,maxW), minH=Math.Min(380,maxH);
            if(bounds.Width==0){
                var d=UIOptions.Data;
                int w=Math.Clamp(d.SettingsWidth>0?d.SettingsWidth:(int)(sw*.85f),minW,maxW);
                int h=Math.Clamp(d.SettingsHeight>0?d.SettingsHeight:(int)(sh*.88f),minH,maxH);
                bounds=new Rectangle(d.SettingsX>=0?d.SettingsX:(sw-w)/2,
                    d.SettingsY>=0?d.SettingsY:(sh-h)/2,w,h);
            }
            int width=Math.Clamp(bounds.Width,minW,maxW),height=Math.Clamp(bounds.Height,minH,maxH);
            bounds=new Rectangle(Math.Clamp(bounds.X,0,Math.Max(0,sw-width)),
                Math.Clamp(bounds.Y,0,Math.Max(0,sh-height)),width,height);
            return bounds;
        }
        private int HitEdges(Rectangle r,Point p)
        {
            if(!r.Contains(p))return 0;
            int e=0;
            if(p.X>=r.Right-16&&p.Y>=r.Bottom-16)return 10;
            if(p.X<r.Left+ResizeMargin)e|=1; else if(p.X>=r.Right-ResizeMargin)e|=2;
            if(p.Y<r.Top+ResizeMargin)e|=4; else if(p.Y>=r.Bottom-ResizeMargin)e|=8;
            return e;
        }
        private Rectangle Resize(Rectangle r,int sw,int sh)
        {
            int edges=HitEdges(r,mouse);
            // Edges take priority over the draggable title, which excludes Close.
            var title=new Rectangle(r.X+ResizeMargin,r.Y+ResizeMargin,Math.Max(0,r.Width-80-ResizeMargin),Math.Max(0,35-ResizeMargin));
            if(click&&held&&captured==null&&(edges!=0||title.Contains(mouse))){
                resizeEdges=edges;resizeStart=r;resizeMouse=mouse;resizeScreenW=sw;resizeScreenH=sh;captured=edges!=0?"resize":"move";
                Main.mouseLeftRelease=false;
            }
            if((captured!="resize"&&captured!="move")||!held)return r;
            if(sw!=resizeScreenW||sh!=resizeScreenH||sw<48||sh<48){Release();return r;}
            int dx=mouse.X-resizeMouse.X,dy=mouse.Y-resizeMouse.Y;
            int left=resizeStart.Left,right=resizeStart.Right,top=resizeStart.Top,bottom=resizeStart.Bottom;
            int minW=Math.Min(420,Math.Max(1,sw)),minH=Math.Min(380,Math.Max(1,sh));
            if(captured=="move"){
                bounds=new Rectangle(Math.Clamp(left+dx,0,Math.Max(0,sw-r.Width)),
                    Math.Clamp(top+dy,0,Math.Max(0,sh-r.Height)),r.Width,r.Height);
                RememberBounds(r);click=false;return bounds;
            }
            // Keep opposite edge fixed, including when shrinking at the minimum size.
            if((resizeEdges&1)!=0)left=Math.Clamp(left+dx,0,Math.Max(0,right-minW));
            if((resizeEdges&2)!=0)right=Math.Clamp(right+dx,Math.Min(sw,left+minW),sw);
            if((resizeEdges&4)!=0)top=Math.Clamp(top+dy,0,Math.Max(0,bottom-minH));
            if((resizeEdges&8)!=0)bottom=Math.Clamp(bottom+dy,Math.Min(sh,top+minH),sh);
            bounds=new Rectangle(left,top,Math.Max(1,right-left),Math.Max(1,bottom-top));
            bounds=GetBounds(sw,sh);
            RememberBounds(r);
            click=false;
            return bounds;
        }
        private void RememberBounds(Rectangle previous)
        {
            if(bounds==previous)return;
            var d=UIOptions.Data;
            d.SettingsX=bounds.X;d.SettingsY=bounds.Y;
            d.SettingsWidth=bounds.Width;d.SettingsHeight=bounds.Height;
            Changed();
        }
        private void DrawResizeBorder(Rectangle r)
        {
            int e=captured=="resize"?resizeEdges:HitEdges(r,mouse);
            Color edge=new(74,92,117);
            Fill(new Rectangle(r.Left,r.Top,r.Width,2),(e&4)!=0?Accent:edge);
            Fill(new Rectangle(r.Left,r.Bottom-2,r.Width,2),(e&8)!=0?Accent:edge);
            Fill(new Rectangle(r.Left,r.Top,2,r.Height),(e&1)!=0?Accent:edge);
            Fill(new Rectangle(r.Right-2,r.Top,2,r.Height),(e&2)!=0?Accent:edge);
            // Compact diagonal grip, inside the bottom-right resize target.
            for(int i=0;i<3;i++){
                int length=3+i*4;
                for(int j=0;j<length;j++)Fill(new Rectangle(r.Right-4-j,r.Bottom-4-(length-1-j),2,2),(e&10)!=0?Accent:edge);
            }
        }
        private static void Text(string t,int x,int y,Color? color=null,float scale=.8f)
            =>Utils.DrawBorderString(Main.spriteBatch,t,new Vector2(x,y),color??Color.White,scale);
        private static void Fill(Rectangle r,Color c) { if(r.Width>0&&r.Height>0)UIOptions.Fill(r,c); }
        private bool Visible(Rectangle r)=>r.Top>=content.Top&&r.Bottom<=content.Bottom;
        private Rectangle Row(int h=34) { var r=new Rectangle(content.X,y,content.Width,h-4); y+=h;return r; }
        private bool Button(Rectangle r,string label,bool selected=false,bool clip=true)
        {
            if(clip&&!Visible(r))return false;
            bool over=r.Contains(mouse); Fill(r,selected?new Color(66,101,145):over?new Color(64,80,103):ButtonColor);
            Text(label,r.X+6,r.Y+5,Color.White,.72f);
            if(over&&click&&captured==null){Main.mouseLeftRelease=false;return true;}return false;
        }
        private void Changed(){dirty=true;}
        private void Section(string label, bool first=false)
        {
            // Keep section headers visually separate from the preceding controls.
            y += first ? 12 : 40;
            var r=Row(38);
            if(Visible(r)){Fill(r,new Color(37,53,75));Text(label,r.X+8,r.Y+6,Color.White,.9f);}
            y += 18;
        }
        private void Slider(string id,string label,int current,int min,int max,Action<int> set)
        {
            var r=Row(48); if(!Visible(r))return;
            Text(label+": "+current,r.X,r.Y);
            var track=new Rectangle(r.X+8,r.Y+27,Math.Max(1,r.Width-16),6);
            var hit=new Rectangle(r.X,r.Y+19,r.Width,25);
            if(click&&hit.Contains(mouse)&&captured==null){captured=id;Main.mouseLeftRelease=false;}
            if(captured==id&&held){int n=(int)Math.Round(min+(max-min)*MathHelper.Clamp((mouse.X-track.X)/(float)track.Width,0,1));if(n!=current){set(n);current=n;Changed();}}
            Fill(track,new Color(17,24,36)); int pos=(int)(track.Width*(current-min)/(float)(max-min));Fill(new Rectangle(track.X,track.Y,pos,track.Height),Accent);Fill(new Rectangle(track.X+pos-5,track.Y-5,10,16),Color.White);
        }
        private void Choices(string label,string[] names,int active,Action<int> set)
        {
            var title=Row(26);if(Visible(title))Text(label,title.X,title.Y);
            int cols=Math.Min(names.Length,Math.Max(1,content.Width/102));
            for(int start=0;start<names.Length;start+=cols){var r=Row(34);int w=Math.Max(1,r.Width/cols);for(int j=0;j<cols&&start+j<names.Length;j++){int i=start+j;if(Button(new Rectangle(r.X+j*w,r.Y,w-3,r.Height),names[i],active==i)){set(i);Changed();}}}
        }
        private void Toggle(string label,bool active,Action<bool> set)
        { var r=Row(); if(Button(r,(active?"[x] ":"[ ] ")+label,active)){set(!active);Changed();} }
        internal void Draw(Rectangle r,Point m,bool pressed,Action close)
        {
            mouse=m;click=pressed;held=Mouse.GetState().LeftButton==ButtonState.Pressed;
            if(!held)Release();
            Main.LocalPlayer.mouseInterface=true;
            PlayerInput.LockVanillaMouseScroll("MoreSupportClasses/PartySettings");
            int sw=(int)(UILayout.ScreenW),sh=(int)(UILayout.ScreenH);
            r=Resize(GetBounds(sw,sh),sw,sh);
            Fill(new Rectangle(0,0,sw,sh),Color.Black*.55f);Fill(r,Surface);
            Text("Support UI settings",r.X+12,r.Y+9,Color.White,1f);
            if(Button(new Rectangle(r.Right-72,r.Y+5,64,30),"Close",false,false)){Release();close();return;}
            int tw=Math.Max(1,(r.Width-24)/3);
            var tabs=Tabs;
            for(int i=0;i<3;i++)if(Button(new Rectangle(r.X+12+i*tw,r.Y+42,tw-3,30),tabs[i],page==i,false)){page=i;scroll=0;captured=null;}
            content=new Rectangle(r.X+14,r.Y+84,Math.Max(1,r.Width-28),Math.Max(1,r.Height-116));
            scrollViewport=content;
            if(captured==null&&content.Contains(mouse))scroll=Math.Max(0,scroll-Math.Sign(PlayerInput.ScrollWheelDeltaForUI)*34);
            y=content.Y-scroll;
            var d=UIOptions.Data;
            if(page==0){
                Section("Party window", first:true);
                Choices("Size preset",Names,Array.IndexOf(UIOptions.PresetWidths,d.Width),i=>UIOptions.SetSize(UIOptions.PresetWidths[i]));
                Slider("size","Custom size (width px)",d.Width,190,390,UIOptions.SetSize);
                var size=Row(26);if(Visible(size))Text($"Frame: {d.Width} x {d.RowHeight}",size.X,size.Y,Color.LightGray,.72f);
                Slider("rows","Visible party slots",d.MaxRows,1,12,n=>d.MaxRows=n);
                Slider("opacity","Party opacity (%)",d.Opacity,40,100,n=>d.Opacity=n);
                Toggle("Lock party position",UIWindowState.IsLocked,b=>{UIWindowState.IsLocked=b;UIWindowState.SaveSettings();});
                Toggle("Party click-through",d.ClickThrough,b=>d.ClickThrough=b);
                Toggle("Party automatic positioning",d.AutoPlace,b=>d.AutoPlace=b);
                if(Button(Row(),"Reset window position"))UIWindowState.ResetPosition();
                Section("Ability bar");
                Choices("Icon size preset",Names,Array.IndexOf(HotbarSizes,d.HotbarSize),i=>d.HotbarSize=HotbarSizes[i]);
                Slider("hotSize","Custom icon size",d.HotbarSize,32,80,n=>d.HotbarSize=n);
                Slider("hotGap","Icon spacing",d.HotbarGap,2,16,n=>d.HotbarGap=n);
                Slider("hotOpacity","Ability bar opacity (%)",d.HotbarOpacity,40,100,n=>d.HotbarOpacity=n);
                Toggle("Lock ability bar position",d.HotbarLocked,b=>d.HotbarLocked=b);
                Toggle("Ability bar automatic positioning",d.HotbarAutoPlace,b=>d.HotbarAutoPlace=b);
                Toggle("Ability click-through (outside inventory)",d.HotbarClickThrough,b=>d.HotbarClickThrough=b);
                Toggle("Show key labels",d.HotbarKeyLabels,b=>d.HotbarKeyLabels=b);
                if(Button(Row(),"Reset ability bar position")){d.HotbarX=d.HotbarY=-1;Changed();}
                if(Button(Row(),"Restore ability bar defaults")){d.HotbarX=d.HotbarY=-1;d.HotbarSize=48;d.HotbarGap=6;d.HotbarOpacity=100;d.HotbarLocked=true;d.HotbarAutoPlace=false;d.HotbarClickThrough=false;d.HotbarKeyLabels=true;d.HotbarTheme=0;Changed();}
            }else if(page==1){
                pinWheel=content.Height>=400;
                if(pinWheel)y=content.Top; // Keep color selection and wheel above the scrolling channel controls.
                Section("Party bar colors", first:true);
                Choices("Color vision preset",VisionNames,d.VisionMode,i=>d.VisionMode=i);
                Choices("Edit bar",BarNames,bar,i=>{bar=i;colorLoaded=false;});
                DrawColorEditor();
            }else if(page==2){
                Section("Party window", first:true);
                Choices("Window theme",ThemeNames,d.Theme,i=>d.Theme=i);

                if(Button(Row(),"Restore party visual defaults")){
                    UIOptions.SetSize(230);d.MaxRows=8;d.Opacity=85;d.ClickThrough=false;d.AutoPlace=false;d.Theme=0;d.VisionMode=0;
                    for(int i=0;i<3;i++)UIOptions.ResetColor(i);colorLoaded=false;Changed();
                }
                Section("Ability bar");
                Choices("Ability bar theme",ThemeNames,d.HotbarTheme,i=>d.HotbarTheme=i);
            }
            scroll=Math.Clamp(scroll,0,Math.Max(0,y+scroll-content.Bottom));
            Text("Drag title to move  |  Drag edges to resize",r.X+12,r.Bottom-24,Color.LightGray,.65f);
            DrawResizeBorder(r);
        }
        private void DrawColorEditor()
        {
            Color c=UIOptions.CustomColor(bar);
            if(!colorLoaded){ToHSV(c,out hue,out saturation,out value);colorLoaded=true;}
            if(UIOptions.Data.VisionMode!=0){var note=Row(26);if(Visible(note))Text("Preset overrides RGB; alpha still applies.",note.X,note.Y,Color.LightGray,.68f);}
            int side=Math.Min(150,Math.Max(1,content.Width-16));
            if(pinWheel)side=Math.Min(side,Math.Max(1,content.Bottom-y-66)); var line=Row(side+8);
            if(Visible(line)){
                var rect=new Rectangle(line.X+4,line.Y,side,side);
                EnsureWheel();Main.spriteBatch.Draw(wheel,rect,Color.White);
                Vector2 center=new(rect.Center.X,rect.Center.Y);float rad=side/2f;
                Vector2 delta=new Vector2(mouse.X,mouse.Y)-center;
                if(click&&delta.Length()<=rad&&captured==null){captured="wheel";Main.mouseLeftRelease=false;}
                if(captured=="wheel"&&held){if(delta.LengthSquared()>1f) hue=(float)((Math.Atan2(delta.Y,delta.X)/(2*Math.PI)+1)%1);saturation=MathHelper.Clamp(delta.Length()/rad,0,1);ApplyHSV();c=UIOptions.CustomColor(bar);}
                double angle=hue*Math.PI*2; int mx=(int)(center.X+Math.Cos(angle)*saturation*rad),my=(int)(center.Y+Math.Sin(angle)*saturation*rad);
                Fill(new Rectangle(mx-5,my-5,10,10),Color.Black);Fill(new Rectangle(mx-3,my-3,6,6),Color.White);
                if(line.Width>side+115){var preview=new Rectangle(rect.Right+14,rect.Y+12,line.Width-side-22,42);Fill(preview,new Color(70,70,70));Fill(preview,UIOptions.Premultiply(UIOptions.BarColor(bar)));Text("Active color",preview.X,preview.Bottom+6,Color.White,.72f);}
            }
            // Only channel sliders scroll; the wheel and selectors remain stationary.
            if(pinWheel){
                y += 8;
                content=new Rectangle(content.X,y,content.Width,Math.Max(0,scrollViewport.Bottom-y));
                y=content.Top-scroll;
            }
            var noteWheel=Row(26);if(Visible(noteWheel))Text("Wheel: hue + saturation only; brightness and alpha stay fixed.",noteWheel.X,noteWheel.Y,Color.LightGray,.65f);
            Slider("h","Hue (degrees)",Math.Min(359,(int)Math.Round(hue*360)),0,359,n=>{hue=n/360f;ApplyHSV();});
            Slider("s","Saturation (%)",(int)Math.Round(saturation*100),0,100,n=>{saturation=n/100f;ApplyHSV();});
            Slider("v","Brightness (%)",(int)Math.Round(value*100),0,100,n=>{value=n/100f;ApplyHSV();});
            c=UIOptions.CustomColor(bar);
            Slider("r","Red",c.R,0,255,n=>SetRGB(0,n));Slider("g","Green",c.G,0,255,n=>SetRGB(1,n));Slider("b","Blue",c.B,0,255,n=>SetRGB(2,n));
            Slider("a","Alpha (0-255)",c.A,0,255,n=>{var col=UIOptions.CustomColor(bar);col.A=(byte)n;UIOptions.SetColor(bar,col);});
            if(Button(Row(),"Reset this bar color")){UIOptions.ResetColor(bar);colorLoaded=false;Changed();}
        }
        private void SetRGB(int channel,int n){var c=UIOptions.CustomColor(bar);if(channel==0)c.R=(byte)n;else if(channel==1)c.G=(byte)n;else c.B=(byte)n;UIOptions.SetColor(bar,c);float oldHue=hue,oldSat=saturation;ToHSV(c,out hue,out saturation,out value);if(value==0){hue=oldHue;saturation=oldSat;}else if(saturation==0)hue=oldHue;}
        private void ApplyHSV(){UIOptions.SetColor(bar,HSV(hue,saturation,value,UIOptions.CustomColor(bar).A));Changed();}
        private static Color HSV(float h,float s,float v,byte a){float k=h*6;int i=(int)Math.Floor(k);float f=k-i,p=v*(1-s),q=v*(1-f*s),t=v*(1-(1-f)*s);Vector3 rgb=(i%6) switch{0=>new Vector3(v,t,p),1=>new Vector3(q,v,p),2=>new Vector3(p,v,t),3=>new Vector3(p,q,v),4=>new Vector3(t,p,v),_=>new Vector3(v,p,q)};return new Color((byte)Math.Round(rgb.X*255),(byte)Math.Round(rgb.Y*255),(byte)Math.Round(rgb.Z*255),a);}
        private static void ToHSV(Color c,out float h,out float s,out float v){float r=c.R/255f,g=c.G/255f,b=c.B/255f;v=Math.Max(r,Math.Max(g,b));float d=v-Math.Min(r,Math.Min(g,b));s=v==0?0:d/v;h=d==0?0:v==r?(g-b)/d:v==g?2+(b-r)/d:4+(r-g)/d;h=(h/6+1)%1;}
        private void EnsureWheel(){if(wheel!=null)return;const int n=128;var data=new Color[n*n];for(int j=0;j<n;j++)for(int i=0;i<n;i++){float x=(i+.5f-n/2f)/(n/2f),y=(j+.5f-n/2f)/(n/2f),s=(float)Math.Sqrt(x*x+y*y);data[j*n+i]=s>1?Color.Transparent:HSV((float)((Math.Atan2(y,x)/(2*Math.PI)+1)%1),s,1,255);}wheel=new Texture2D(Main.graphics.GraphicsDevice,n,n);wheel.SetData(data);}
        internal void Open(){colorLoaded=false;captured=null;bounds=default;resizeEdges=0;}
        internal void Release(){captured=null;resizeEdges=0;if(dirty){UIOptions.Save();dirty=false;}}
        public void Dispose()
        {
            // Detach before queuing so repeated unloads cannot dispose the same texture.
            Texture2D texture = wheel;
            wheel = null;
            try
            {
                // World unload saves pending settings; do not call ModConfig APIs during mod teardown.
                captured=null;resizeEdges=0;dirty=false;
            }
            finally
            {
                // Mod unloading can run off the graphics thread.
                if (texture != null)
                {
                    Main.QueueMainThreadAction(() =>
                    {
                        if (!texture.IsDisposed)
                            texture.Dispose();
                    });
                }
            }
        }
    }
}
