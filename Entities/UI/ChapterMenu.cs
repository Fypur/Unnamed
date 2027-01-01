using Fiourp;
using System;

namespace Unnamed
{
    public class ChapterMenu : TitleMenu
    {
        protected override MenuNode Build()
            => new Column(
                CreateChapterButton("Jetpack", LevelIids.JetpackStart, GameWorld.Jetpack),
                CreateChapterButton("Swing", LevelIids.SwingStart, GameWorld.Swing),
                CreateChapterButton("Boss", LevelIids.BossStart, GameWorld.Boss),
                CreateButton("Back", UI.Back))
            { Gap = RowGap };

        private static Button CreateChapterButton(string name, Guid level, GameWorld world)
        {
            bool unlocked = (int)world <= Platformer.WorldsUnlocked;

            Button button = CreateButton(unlocked ? name : "___", () => TitleScreen.StartNewGame(level));
            button.Enabled = () => unlocked;
            return button;
        }
    }
}
