using Fiourp;
using System;
using System.IO;
using System.Text.Json;

namespace Unnamed
{
    public class SaveData
    {
        public int? WorldUnlocked { get; set; }
        public string CurrentLevel { get; set; }
        public int? CurrentWorld { get; set; }
        public bool? CanJetpack { get; set; }
        public Guid[] CollectedEntities { get; set; }
        public int? ScreenSize { get; set; }
        public bool? FullScreen { get; set; }
        public int? MasterVolume { get; set; }
        public int? MusicVolume { get; set; }
        public int? SFXVolume { get; set; }
        public Control[] jumpControls { get; set; }
        public Control[] jetpackControls { get; set; }
        public Control[] swingControls { get; set; }
        public Control[] upControls { get; set; }
        public Control[] downControls { get; set; }
        public Control[] leftControls { get; set; }
        public Control[] rightControls { get; set; }

        public SaveData()
        {

        }
    }

    public static class Saving
    {
#if DEBUG
        private static readonly string folder = "Saves"; //Where the developer's save is copied
#else
        private static readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create), "Unnamed");
#endif
        private static readonly string path = Path.Combine(folder, "save.json");

        public static Type SaveType = typeof(SaveData);

        public static void Save(SaveData save)
        {
            SaveData l = Load();

            if (l != null && save != null)
            {
                foreach (System.Reflection.PropertyInfo property in SaveType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    object toValue = SaveType.GetProperty(property.Name).GetValue(save, null);
                    if (toValue == null)
                    {
                        object selfValue = SaveType.GetProperty(property.Name).GetValue(l, null);

                        if (selfValue != null)
                        {
                            //var val = Convert.ChangeType(selfValue, property.PropertyType);
                            property.SetValue(save, selfValue, null);
                        }
                    }
                }
            }

            JsonSerializerOptions options = new JsonSerializerOptions();
            options.WriteIndented = true;
            string s = JsonSerializer.Serialize<SaveData>(save, options);
            Directory.CreateDirectory(folder);

            //The previous save is kept if the game closes while writing
            File.WriteAllText(path + ".tmp", s);
            File.Move(path + ".tmp", path, true);
        }

        public static SaveData Load()
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path));

            return new SaveData()
            {
                WorldUnlocked = 0,
                CurrentLevel = GameState.FirstLevel,
                CurrentWorld = 0,
                CanJetpack = false,
                CollectedEntities = Array.Empty<Guid>(),
                ScreenSize = 4,
                FullScreen = false,
                MasterVolume = 7,
                MusicVolume = 10,
                SFXVolume = 10,
                jumpControls = Player.JumpControls.Controls.ToArray(),
                jetpackControls = Player.JetpackControls.Controls.ToArray(),
                swingControls = Player.SwingControls.Controls.ToArray(),
                upControls = Player.UpControls.Controls.ToArray(),
                downControls = Player.DownControls.Controls.ToArray(),
                leftControls = Player.LeftControls.Controls.ToArray(),
                rightControls = Player.RightControls.Controls.ToArray(),
            };
        }

        public static void SaveAndLoad(SaveData s)
        {
            Save(s);
            Platformer.LoadWorldSave(s);
        }
    }
}
