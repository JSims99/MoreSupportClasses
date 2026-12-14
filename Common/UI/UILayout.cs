using System;
using Terraria.GameInput;
using Microsoft.Xna.Framework;
using Terraria;
namespace MoreSupportClasses.Common.UI
{
    internal static class UILayout
    {
        // Main.screenWidth/Height can already be adjusted by SetZoom_UI.
        // Use the original screen dimensions so UI scaling is applied exactly once.
        internal static int ScreenW => Math.Max(1, (int)(PlayerInput.RealScreenWidth / Main.UIScale));
        internal static int ScreenH => Math.Max(1, (int)(PlayerInput.RealScreenHeight / Main.UIScale));
        internal static Rectangle Clamp(Rectangle r) => new(Math.Clamp(r.X,0,Math.Max(0,ScreenW-r.Width)),Math.Clamp(r.Y,0,Math.Max(0,ScreenH-r.Height)),r.Width,r.Height);
        // Conservative reservations: vanilla does not expose a universal UI bounds registry.
        // A manual drop acknowledges only the vanilla reservations currently intersecting it.
        // Keep separate state for each window; never persist an automatic offset.
        internal sealed class ManualPlacement
        {
            private readonly Rectangle[] accepted = new Rectangle[7];
            private int count;
            private Rectangle anchor;
            internal void Clear() { count=0; anchor=default; }
            internal void Remember(Rectangle preferred)
            {
                Clear(); anchor=preferred;
                Span<Rectangle> current=stackalloc Rectangle[7];
                int n=GetVanillaReservations(current,ScreenW,ScreenH);
                for(int i=0;i<n;i++) if(preferred.Intersects(current[i])) accepted[count++]=current[i];
            }
            internal void Filter(Rectangle preferred, Span<Rectangle> blocked, ref int n)
            {
                if(preferred!=anchor){Clear();return;}
                // Forget reservations once they disappear, so reopening a menu triggers avoidance.
                for(int i=count-1;i>=0;i--){bool found=false;for(int j=0;j<n;j++)if(accepted[i]==blocked[j]){found=true;break;}if(!found)accepted[i]=accepted[--count];}
                int write=0;
                for(int i=0;i<n;i++){bool skip=false;for(int j=0;j<count;j++)if(accepted[j]==blocked[i]){skip=true;break;}if(!skip)blocked[write++]=blocked[i];}
                n=write;
            }
        }
        private static int GetVanillaReservations(Span<Rectangle> blocked,int sw,int sh)
        {
            int count=0;
            if(Main.playerInventory){
                blocked[count++]=new Rectangle(0,0,Math.Min(sw,590),Math.Min(sh,320));
                blocked[count++]=new Rectangle(0,300,Math.Min(sw,Main.recBigList?Math.Max(590,sw-320):570),Math.Max(0,sh-300));
                blocked[count++]=new Rectangle(Math.Max(0,sw-320),0,Math.Min(sw,320),sh);
                if(Main.LocalPlayer.chest!=-1||Main.npcShop>0)blocked[count++]=new Rectangle(0,270,Math.Min(sw,620),Math.Min(330,Math.Max(0,sh-270)));
            }else{
                blocked[count++]=new Rectangle(0,0,Math.Min(sw,590),Math.Min(sh,64));
                blocked[count++]=new Rectangle(Math.Max(0,sw-310),0,Math.Min(sw,310),Math.Min(sh,310));
            }
            return count;
        }
        internal static Rectangle Place(Rectangle preferred, Rectangle other, ManualPlacement manual=null)
        {
            int sw=ScreenW,sh=ScreenH; preferred=Clamp(preferred);
            Span<Rectangle> blocked=stackalloc Rectangle[7];
            int count=GetVanillaReservations(blocked,sw,sh);
            if(manual!=null)manual.Filter(preferred,blocked,ref count);
            if(other.Width>0&&other.Height>0){other.Inflate(6,6);blocked[count++]=other;}
            var obstacles=blocked[..count];
            if(Free(preferred,sw,sh,obstacles))return preferred;
            // At most three base coordinates plus two per obstacle, no per-frame heap allocations.
            Span<int> xs=stackalloc int[17]; Span<int> ys=stackalloc int[17];
            xs[0]=preferred.X;xs[1]=0;xs[2]=sw-preferred.Width;
            ys[0]=preferred.Y;ys[1]=0;ys[2]=sh-preferred.Height;
            int n=3;
            foreach(var b in obstacles){xs[n]=b.Left-preferred.Width-6;ys[n++]=b.Top-preferred.Height-6;xs[n]=b.Right+6;ys[n++]=b.Bottom+6;}
            Rectangle best=default;long score=long.MaxValue;
            for(int i=0;i<n;i++)for(int j=0;j<n;j++){
                int x=xs[i],y=ys[j];long dx=x-preferred.X,dy=y-preferred.Y,d=dx*dx+dy*dy;
                if(d>=score)continue;
                var r=new Rectangle(x,y,preferred.Width,preferred.Height);
                if(!Free(r,sw,sh,obstacles))continue;
                best=r;score=d;
            }
            return best;
        }
        private static bool Free(Rectangle r,int sw,int sh,ReadOnlySpan<Rectangle> blocked)
        {
            if(r.Left<0||r.Top<0||r.Right>sw||r.Bottom>sh)return false;
            foreach(var b in blocked)if(r.Intersects(b))return false;
            return true;
        }
    }
    internal static class UIHeaderIcons
    {
        // Fixed 20-pixel silhouettes. No allocated graphics resources or unload hooks.
        private static readonly string[] Gear =
        {
            "00000000000000000000",
            "00000001111110000000",
            "00000100111100100000",
            "00001101111110110000",
            "00011111111111111000",
            "00111111111111111100",
            "00001111000011110000",
            "01011110000001111010",
            "01111100000000111110",
            "01111100000000111110",
            "01111100000000111110",
            "01111100000000111110",
            "01011110000001111010",
            "00001111000011110000",
            "00111111111111111100",
            "00011111111111111000",
            "00001101111110110000",
            "00000100111100100000",
            "00000001111110000000",
            "00000000000000000000",
        };
        private static readonly string[] Group =
        {
            "00000000000000000000",
            "00000000000000000000",
            "00000000000000000000",
            "00011100000000111000",
            "00111100011000111100",
            "00111000111100011100",
            "00111001111110011100",
            "00011001111110011000",
            "00000000111100000000",
            "00111100011000111100",
            "01111100000000111110",
            "11111000000000011111",
            "11110001111110001111",
            "11100011111111000111",
            "01100111111111100110",
            "00100111111111100100",
            "00000011111111000000",
            "00000001111110000000",
            "00000000000000000000",
            "00000000000000000000",
        };
        private static readonly string[] Locked =
        {
            "00000000000000000000",
            "00000000000000000000",
            "00000001111110000000",
            "00000001111110000000",
            "00000111000011100000",
            "00000111000011100000",
            "00000110000001100000",
            "00000110000001100000",
            "00000110000001100000",
            "00000110000001100000",
            "00000110000001100000",
            "00001111111111110000",
            "00001111111111110000",
            "00001111100111110000",
            "00001111100111110000",
            "00001111100111110000",
            "00001111100111110000",
            "00001111111111110000",
            "00000111111111100000",
            "00000000000000000000",
        };
        private static readonly string[] Unlocked =
        {
            "00000000000000000000",
            "00000000000000000000",
            "00000001111110000000",
            "00000001111110000000",
            "00000111000011100000",
            "00000111000011100000",
            "00000110000001100000",
            "00000110000001100000",
            "00000110000000000000",
            "00000110000000000000",
            "00000110000000000000",
            "00001111111111110000",
            "00001111111111110000",
            "00001111100111110000",
            "00001111100111110000",
            "00001111100111110000",
            "00001111100111110000",
            "00001111111111110000",
            "00000111111111100000",
            "00000000000000000000",
        };
        private static readonly string[] Filter =
        {
            "00000000000000000000",
            "00000000000000000000",
            "00000000000000000000",
            "00111111111111111100",
            "00111111111111111100",
            "00011111111111111000",
            "00001111111111110000",
            "00000111111111100000",
            "00000011111111000000",
            "00000001111110000000",
            "00000000111100000000",
            "00000000111100000000",
            "00000000111100000000",
            "00000000111100000000",
            "00000000111100000000",
            "00000000111100000000",
            "00000000111100000000",
            "00000000110000000000",
            "00000000000000000000",
            "00000000000000000000",
        };
        internal static void Draw(Rectangle r, int kind, Color color)
        {
            var pixels = kind == 0 ? Gear : kind == 1 ? Group : kind == 2 ? Locked : kind == 3 ? Unlocked : Filter;
            const int size = 20;
            int side = Math.Min(size, Math.Min(r.Width, r.Height));
            if (side <= 0) return;
            int x = r.Center.X - side / 2, y = r.Center.Y - side / 2;
            // Merge consecutive filled pixels into horizontal runs.
            for (int j = 0; j < size; j++)
            {
                int top = y + j * side / size;
                int bottom = y + (j + 1) * side / size;
                if (bottom <= top) continue;
                for (int i = 0; i < size;)
                {
                    if (pixels[j][i] != '1') { i++; continue; }
                    int first = i++;
                    while (i < size && pixels[j][i] == '1') i++;
                    int left = x + first * side / size, right = x + i * side / size;
                    if (right > left) UIOptions.Fill(new Rectangle(left, top, right - left, bottom - top), color);
                }
            }
        }
    }
}
