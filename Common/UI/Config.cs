using System.ComponentModel;
using Microsoft.Xna.Framework;
using Terraria.ModLoader.Config;
namespace MoreSupportClasses.Common.UI
{
    public class UIConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ClientSide;
        [Header("PartyWindow")]
        [DefaultValue(230), Range(190,390), Slider] public int PartyWidth {get;set;}=230;
        [DefaultValue(8), Range(1,12), Slider] public int VisibleSlots {get;set;}=8;
        [DefaultValue(85), Range(40,100), Slider] public int Opacity {get;set;}=85;
        [DefaultValue(false)] public bool ClickThrough {get;set;}
        [DefaultValue(false)] public bool AutoPlace {get;set;}
        [DefaultValue(false)] public bool PartyLocked {get;set;}
        [DefaultValue(false)] public bool ResetWindowPosition {get;set;}
        [DefaultValue(0), Range(0,2)] public int Theme {get;set;}
        [DefaultValue(0), Range(0,4)] public int Sort {get;set;}
        [DefaultValue(0), Range(0,3)] public int VisionMode {get;set;}
        [DefaultValue(typeof(Color), "65, 190, 100, 255")] public Color Health {get;set;}=new(65,190,100);
        [DefaultValue(typeof(Color), "65, 125, 220, 255")] public Color Mana {get;set;}=new(65,125,220);
        [DefaultValue(typeof(Color), "225, 195, 105, 255")] public Color Shield {get;set;}=new(225,195,105);
        [Header("AbilityBar")]
        [DefaultValue(48), Range(32,80), Slider] public int HotbarSize {get;set;}=48;
        [DefaultValue(6), Range(2,16), Slider] public int HotbarGap {get;set;}=6;
        [DefaultValue(100), Range(40,100), Slider] public int HotbarOpacity {get;set;}=100;
        [DefaultValue(true)] public bool HotbarLocked {get;set;}=true;
        [DefaultValue(false)] public bool HotbarAutoPlace {get;set;}
        [DefaultValue(false)] public bool HotbarClickThrough {get;set;}
        [DefaultValue(true)] public bool HotbarKeyLabels {get;set;}=true;
        [DefaultValue(0), Range(0,2)] public int HotbarTheme {get;set;}
        [DefaultValue(-1), Range(-1,4000), Slider] public int HotbarX {get;set;}=-1;
        [DefaultValue(-1), Range(-1,4000), Slider] public int HotbarY {get;set;}=-1;
        [Browsable(false), DefaultValue(0)] public int SettingsWidth {get;set;}
        [Browsable(false), DefaultValue(0)] public int SettingsHeight {get;set;}
        [Browsable(false), DefaultValue(-1)] public int SettingsX {get;set;}=-1;
        [Browsable(false), DefaultValue(-1)] public int SettingsY {get;set;}=-1;
        [Browsable(false), DefaultValue(false)] public bool Migrated {get;set;}
        public override void OnChanged() => UIOptions.ApplyConfig(this);
    }
}
