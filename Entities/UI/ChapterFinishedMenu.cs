using Fiourp;

namespace Unnamed
{
    public class ChapterFinishedMenu : SlidingMenu
    {
        protected override bool CanGoBack => false;

        protected override MenuNode Build()
            => new Column(
                new Label("Chapter Finished!", GameTheme.TitleSize),
                new Button("Next Chapter", TitleScreen.ContinueGame))
            { Gap = 80 };
    }
}
