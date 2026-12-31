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
        public static SaveData LastSaveData = Load();
        public static Type SaveType = typeof(SaveData);

        public static void Save(SaveData save)
        {
            //LastSaveData = save;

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
            Directory.CreateDirectory("Saves");
            using StreamWriter f = File.CreateText("Saves/save.json");
            f.Write(s);
        }

        public static SaveData Load()
        {
            if (File.Exists("Saves/save.json"))
                return JsonSerializer.Deserialize<SaveData>(File.ReadAllText("Saves/save.json"));

            return new SaveData()
            {
                WorldUnlocked = 0,
                CurrentLevel = "Lvl0",
                CurrentWorld = 0,
                CanJetpack = false,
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
