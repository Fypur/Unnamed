using Fiourp;
using System;
using System.IO;
using System.Text.Json;

namespace Unnamed
{
    public class SaveData
    {
        public int? WorldUnlocked { get; set; }
        public string CurrentLevel { get; set; } //Iid or identifier of the level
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

        //The save as it is on disk
        public static SaveData Current { get; private set; }
        public static int WorldsUnlocked;

        public static void Initialize()
        {
            LoadProgress(Load());
            ApplyOptions(Current);
        }

        //Only what isn't null is saved, the rest stays as it was
        public static void SaveAndLoad(SaveData save)
        {
            Save(save);
            LoadProgress(save);
        }

        public static void SaveOptions()
        {
            Save(new SaveData()
            {
                ScreenSize = Options.Size,
                FullScreen = Options.IsFullScreen,
                MasterVolume = (int)Math.Round(Audio.GetMasterVolume() * 10),
                MusicVolume = (int)Math.Round(Audio.GetGroupVolume("Musics") * 10),
                SFXVolume = (int)Math.Round(Audio.GetGroupVolume("Sound effects") * 10),
                jumpControls = Player.JumpControls.Controls.ToArray(),
                jetpackControls = Player.JetpackControls.Controls.ToArray(),
                swingControls = Player.SwingControls.Controls.ToArray(),
                upControls = Player.UpControls.Controls.ToArray(),
                downControls = Player.DownControls.Controls.ToArray(),
                leftControls = Player.LeftControls.Controls.ToArray(),
                rightControls = Player.RightControls.Controls.ToArray(),
            });
        }

        private static void LoadProgress(SaveData save)
        {
            Current = save;
            WorldsUnlocked = save.WorldUnlocked.Value;
        }

        private static void ApplyOptions(SaveData save)
        {
            Options.SetSize(save.ScreenSize.Value);
            Options.SetFullScreen(save.FullScreen ?? false);
            Audio.SetMasterVolume(save.MasterVolume.Value / 10f);
            Audio.SetGroupVolume("Musics", save.MusicVolume.Value / 10f);
            Audio.SetGroupVolume("Sound effects", save.SFXVolume.Value / 10f);
            Audio.SetGroupVolume("Ambience", save.SFXVolume.Value / 10f);

            Player.JumpControls = new(save.jumpControls);
            Player.JetpackControls = new(save.jetpackControls);
            Player.SwingControls = new(save.swingControls);
            Player.UpControls = new(save.upControls);
            Player.DownControls = new(save.downControls);
            Player.LeftControls = new(save.leftControls);
            Player.RightControls = new(save.rightControls);
        }

        private static void Save(SaveData save)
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

        private static SaveData Load()
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path));

            return new SaveData()
            {
                WorldUnlocked = 0,
                CurrentLevel = LevelIids.JetpackStart.ToString(),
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
    }
}
