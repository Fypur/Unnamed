using Fiourp;
using System.Collections.Generic;

namespace Unnamed
{
    public class MainMenu : TitleMenu
    {
        protected override bool CanGoBack => false;

        protected override MenuNode Build()
        {
            List<MenuNode> rows = new();

            if (LevelManager.FindLevel(Platformer.Save.CurrentLevel).Iid != LevelIids.JetpackStart)
                rows.Add(CreateButton("Continue", TitleScreen.ContinueGame));

            rows.Add(CreateButton("New Game", () => TitleScreen.StartNewGame(LevelIids.JetpackStart)));
            rows.Add(CreateButton("Chapter Select", () => UI.Open(new ChapterMenu())));
            rows.Add(CreateButton("Options", () => UI.Open(new OptionsMenu())));
            rows.Add(CreateButton("Quit", Platformer.Instance.Exit));

            return new Column(rows.ToArray()) { Gap = RowGap };
        }
    }
}
