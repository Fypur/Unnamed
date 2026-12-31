using Fiourp;

namespace Unnamed
{
    public class ChapterMenu : TitleMenu
    {
        protected override MenuNode Build()
            => new Column(
                CreateChapterButton("Jetpack", "Lvl0", GameWorld.Jetpack),
                CreateChapterButton("Swing", "Lvl20", GameWorld.Swing),
                CreateChapterButton("Boss", "Lvl69", GameWorld.Boss),
                CreateButton("Back", UI.Back))
            { Gap = RowGap };

        private static Button CreateChapterButton(string name, string level, GameWorld world)
        {
            bool unlocked = (int)world <= Platformer.WorldsUnlocked;

            Button button = CreateButton(unlocked ? name : "___", () => TitleScreen.StartNewGame(level, world));
            button.Enabled = () => unlocked;
            return button;
        }
    }
}
