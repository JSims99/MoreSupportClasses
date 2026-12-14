using System;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
namespace MoreSupportClasses.Common.UI
{
    public class UIOptions : ModSystem
    {
        public class Settings
        {
            public int SettingsWidth {get;set;}
            public int SettingsHeight {get;set;}
            public int SettingsX {get;set;}=-1;
            public int SettingsY {get;set;}=-1;
            public int Width {get;set;}=230;
            public int RowHeight {get;set;}=72;
            public int Opacity {get;set;}=85;
            public int HealthColor {get;set;}=0;
            public int ManaColor {get;set;}=1;
            public uint? CustomHealth {get;set;}
            public uint? CustomMana {get;set;}
            public uint? CustomShield {get;set;}
            public int VisionMode {get;set;}
            public int MaxRows {get;set;}=8;
            public int Sort {get;set;}
            public int Theme {get;set;}
            public bool ClickThrough {get;set;}
            public bool ColorBlind {get;set;}
            public bool AutoPlace {get;set;}
            public int HotbarSize {get;set;}=48;
            public int HotbarGap {get;set;}=6;
            public bool HotbarAutoPlace {get;set;}
            public bool HotbarClickThrough {get;set;}
            public bool HotbarKeyLabels {get;set;}=true;
            public int HotbarTheme {get;set;}
            public int HotbarOpacity {get;set;}=100;
            public bool HotbarLocked {get;set;}=true;
            public int HotbarX {get;set;}=-1;
            public int HotbarY {get;set;}=-1;
        }
        internal static Settings Data=new();
        private static string PathName=>Path.Combine(Main.SavePath,"ModConfigs","MSC_UI.json");
        internal static void ApplyConfig(UIConfig c)
        {
            if(Main.dedServ)return;
            Data.SettingsWidth=Math.Max(0,c.SettingsWidth);Data.SettingsHeight=Math.Max(0,c.SettingsHeight);
            Data.SettingsX=c.SettingsX;Data.SettingsY=c.SettingsY;
            SetSize(c.PartyWidth);Data.MaxRows=Math.Clamp(c.VisibleSlots,1,12);Data.Opacity=Math.Clamp(c.Opacity,40,100);
            Data.ClickThrough=c.ClickThrough;Data.AutoPlace=c.AutoPlace;UIWindowState.IsLocked=c.PartyLocked;
            Data.Theme=Math.Clamp(c.Theme,0,2);Data.Sort=Math.Clamp(c.Sort,0,4);Data.VisionMode=Math.Clamp(c.VisionMode,0,3);
            SetColor(0,c.Health);SetColor(1,c.Mana);SetColor(2,c.Shield);
            Data.HotbarSize=Math.Clamp(c.HotbarSize,32,80);Data.HotbarGap=Math.Clamp(c.HotbarGap,2,16);Data.HotbarOpacity=Math.Clamp(c.HotbarOpacity,40,100);
            Data.HotbarLocked=c.HotbarLocked;Data.HotbarAutoPlace=c.HotbarAutoPlace;Data.HotbarClickThrough=c.HotbarClickThrough;Data.HotbarKeyLabels=c.HotbarKeyLabels;
            Data.HotbarTheme=Math.Clamp(c.HotbarTheme,0,2);Data.HotbarX=c.HotbarX;Data.HotbarY=c.HotbarY;
        }
        private static void CopyToConfig(UIConfig c)
        {
            c.SettingsWidth=Data.SettingsWidth;c.SettingsHeight=Data.SettingsHeight;
            c.SettingsX=Data.SettingsX;c.SettingsY=Data.SettingsY;
            c.PartyWidth=Data.Width;c.VisibleSlots=Data.MaxRows;c.Opacity=Data.Opacity;c.ClickThrough=Data.ClickThrough;c.AutoPlace=Data.AutoPlace;c.PartyLocked=UIWindowState.IsLocked;
            c.Theme=Data.Theme;c.Sort=Data.Sort;c.VisionMode=Data.VisionMode;c.Health=CustomColor(0);c.Mana=CustomColor(1);c.Shield=CustomColor(2);
            c.HotbarSize=Data.HotbarSize;c.HotbarGap=Data.HotbarGap;c.HotbarOpacity=Data.HotbarOpacity;c.HotbarLocked=Data.HotbarLocked;c.HotbarAutoPlace=Data.HotbarAutoPlace;
            c.HotbarClickThrough=Data.HotbarClickThrough;c.HotbarKeyLabels=Data.HotbarKeyLabels;c.HotbarTheme=Data.HotbarTheme;c.HotbarX=Data.HotbarX;c.HotbarY=Data.HotbarY;c.Migrated=true;
        }
        internal static void Save(){if(Main.dedServ)return;try{var c=ModContent.GetInstance<UIConfig>();CopyToConfig(c);c.SaveChanges();}catch(Exception e){ModContent.GetInstance<UIOptions>().Mod.Logger.Warn(e.Message);}}
        public override void PostSetupContent(){if(Main.dedServ)return;var c=ModContent.GetInstance<UIConfig>();if(c.Migrated){ApplyConfig(c);return;}
            try{if(File.Exists(PathName)){Data=JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathName))??new();Data.HealthColor=Math.Clamp(Data.HealthColor,0,4);Data.ManaColor=Math.Clamp(Data.ManaColor,0,4);if(Data.ColorBlind&&Data.VisionMode==0)Data.VisionMode=2;SetSize(Data.Width);CopyToConfig(c);ApplyConfig(c);Save();}else {c.PartyLocked=UIWindowState.IsLocked;ApplyConfig(c);Save();}}catch(Exception e){Mod.Logger.Warn(e.Message);ApplyConfig(c);}}
        private static readonly Color[] Colors={new(65,190,100),new(65,125,220),new(230,155,60),new(190,105,210),new(90,200,210)};
        internal static readonly int[] PresetWidths={190,210,230,270,330,390};
        internal static readonly int[] PresetHeights={58,64,72,84,102,122};
        internal static void SetSize(int width)
        {
            Data.Width=Math.Clamp(width,190,390);
            int i=0; while(i<4 && Data.Width>PresetWidths[i+1]) i++;
            float t=(Data.Width-PresetWidths[i])/(float)(PresetWidths[i+1]-PresetWidths[i]);
            Data.RowHeight=(int)Math.Round(MathHelper.Lerp(PresetHeights[i],PresetHeights[i+1],t));
        }
        internal static Color CustomColor(int bar)
        {
            uint? packed=bar==0?Data.CustomHealth:bar==1?Data.CustomMana:Data.CustomShield;
            if(packed.HasValue) return new Color { PackedValue=packed.Value };
            return bar==0?Colors[Data.HealthColor]:bar==1?Colors[Data.ManaColor]:new Color(225,195,105);
        }
        internal static void SetColor(int bar,Color c)
        { if(bar==0)Data.CustomHealth=c.PackedValue;else if(bar==1)Data.CustomMana=c.PackedValue;else Data.CustomShield=c.PackedValue; }
        internal static void ResetColor(int bar)
        { if(bar==0){Data.CustomHealth=null;Data.HealthColor=0;}else if(bar==1){Data.CustomMana=null;Data.ManaColor=1;}else Data.CustomShield=null; }
        // Accessibility presets intentionally override custom RGB, but retain individual alpha.
        internal static Color BarColor(int bar)
        {
            Color c=CustomColor(bar); byte alpha=c.A;
            if(Data.VisionMode==1) c=bar==0?new Color(0,158,115):bar==1?new Color(86,180,233):new Color(240,228,66);
            if(Data.VisionMode==2) c=bar==0?new Color(0,114,178):bar==1?new Color(204,121,167):new Color(230,159,0);
            if(Data.VisionMode==3) c=bar==0?new Color(0,158,115):bar==1?new Color(204,121,167):new Color(230,159,0);
            c.A=alpha; return c;
        }
        internal static Color Premultiply(Color c)=>Color.FromNonPremultiplied(c.R,c.G,c.B,c.A);
        internal static Color Health=>Premultiply(BarColor(0));
        internal static Color Mana=>Premultiply(BarColor(1));
        internal static Color Shield=>Premultiply(BarColor(2));
        internal static Color Prediction { get { Color c=BarColor(0); byte a=c.A; c=Color.Lerp(c,Color.White,.55f);c.A=a;return Premultiply(c); } }
        internal static Color Panel=>Data.Theme switch {1=>new Color(38,29,49,235),2=>new Color(48,52,58,245),_=>new Color(25,35,50,235)};
        internal static Color Edge=>Data.Theme==1?new Color(175,135,85):new Color(85,103,130);
        internal static void Fill(Rectangle r,Color c)=>Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value,r,c);
    }
}
