using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class PauseMenu : Menu
    {
        protected override MenuNode Build()
            => new Column(
                new Button("Resume", UI.Back),
                new Button("Options", () => UI.Open(new OptionsMenu())),
                new Button("Save & Exit to Menu", () => ScreenWipe.StartOverMenus(1, Color.Black, GameState.SaveAndExitToMenu)))
            { Gap = 50 };

        protected override void RenderBackground()
            => UI.Draw(new Rectangle(0, 0, Screen.UIWidth, Screen.UIHeight), new Color(Color.Black, 100));

        public override void OnClose()
            => Platformer.Unpause();
    }
}
