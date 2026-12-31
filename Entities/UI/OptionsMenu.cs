using Fiourp;
using System;

namespace Unnamed
{
    public class OptionsMenu : SlidingMenu
    {
        protected override MenuNode Build()
            => new Column(
                new Label("Options", GameTheme.TitleSize),
                new Slider("Window Size", 3, Options.MaxSize, () => Options.Size, Options.SetSize)
                {
                    Format = (size) => $"{size * 320}x{size * 180}",
                    Enabled = () => !Options.IsFullScreen
                },
                new Toggle("Full Screen", () => Options.IsFullScreen, Options.SetFullScreen),
                new Button("Controls", () => UI.Open(new ControlsMenu())) { Centered = false },
                new Slider("Master Volume", 0, 10, () => To10Scale(Audio.GetMasterVolume()), (volume) => Audio.SetMasterVolume(volume / 10f)),
                new Slider("Music Volume", 0, 10, () => To10Scale(Audio.GetGroupVolume("Musics")), (volume) => Audio.SetGroupVolume("Musics", volume / 10f)),
                new Slider("Sound Effects Volume", 0, 10, () => To10Scale(Audio.GetGroupVolume("Sound effects")), SetSoundEffectsVolume),
                new Button("Back", UI.Back) { Centered = false });

        public override void OnClose()
            => Platformer.SaveOptions();

        private static void SetSoundEffectsVolume(int volume)
        {
            Audio.SetGroupVolume("Sound effects", volume / 10f);
            Audio.SetGroupVolume("Ambience", volume / 10f);
        }

        private static int To10Scale(float volume)
            => (int)Math.Round(volume * 10);
    }
}
