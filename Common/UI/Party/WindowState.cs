
using System;
using System.IO;
using System.Text.Json;
using Terraria;
using Terraria.ModLoader;

namespace MoreSupportClasses.Common.UI
{
    public class UIWindowState : ModSystem
    {
        public const float DefaultX = 30f;
        public const float DefaultY = 220f;

        public static float X { get; set; } = DefaultX;
        public static float Y { get; set; } = DefaultY;

        public static bool IsLocked { get; set; }
        public static bool IsCollapsed { get; set; }

        private static string SavePath =>
            Path.Combine(
                Main.SavePath,
                "ModConfigs",
                "MoreSupportClasses_PartyWindow.json"
            );

        public class WindowData
        {
            public float X { get; set; } = DefaultX;
            public float Y { get; set; } = DefaultY;

            public bool IsLocked { get; set; }
            public bool IsCollapsed { get; set; }
        }

        public override void Load()
        {
            if (Main.dedServ)
                return;

            LoadSettings();
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(SavePath))
                    return;

                WindowData data =
                    JsonSerializer.Deserialize<WindowData>(
                        File.ReadAllText(SavePath)
                    );

                if (data == null)
                    return;

                X = float.IsFinite(data.X)
                    ? data.X : DefaultX;

                Y = float.IsFinite(data.Y)
                    ? data.Y : DefaultY;

                IsLocked = data.IsLocked;
                IsCollapsed = data.IsCollapsed;
            }
            catch (Exception exception)
            {
                Mod.Logger.Warn(
                    $"Could not load party window settings: " +
                    exception.Message
                );
            }
        }

        public static void SaveSettings()
        {
            if (Main.dedServ)
                return;

            try
            {
                Directory.CreateDirectory(
                    Path.GetDirectoryName(SavePath)
                );

                WindowData data = new WindowData
                {
                    X = X,
                    Y = Y,
                    IsLocked = IsLocked,
                    IsCollapsed = IsCollapsed
                };

                File.WriteAllText(
                    SavePath,
                    JsonSerializer.Serialize(data)
                );
            }
            catch (Exception exception)
            {
                ModContent.GetInstance<UIWindowState>()
                    .Mod.Logger.Warn(
                        $"Could not save party window settings: " +
                        exception.Message
                    );
            }
        }

        public static void ResetPosition()
        {
            X = DefaultX;
            Y = DefaultY;

            SaveSettings();
        }
    }
}
