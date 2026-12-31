#if DEBUG
using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Unnamed
{
    public static class UITest
    {
        private static bool visible;

        public static void Update()
        {
            if (Input.GetKeyDown(Keys.F4))
                visible = !visible;

            if (!visible)
                return;

            if (Input.GetKeyDown(Keys.NumPad9) && Options.Size < 12)
                Options.SetSize(Options.Size + 1);

            if (Input.GetKeyDown(Keys.NumPad3) && Options.Size > 1)
                Options.SetSize(Options.Size - 1);
        }

        public static void Render()
        {
            if (!visible)
                return;

            UI.Draw(new Rectangle(0, 0, Screen.UIWidth, 4), Color.Red);
            UI.Draw(new Rectangle(0, Screen.UIHeight - 4, Screen.UIWidth, 4), Color.Red);
            UI.Draw(new Rectangle(0, 0, 4, Screen.UIHeight), Color.Red);
            UI.Draw(new Rectangle(Screen.UIWidth - 4, 0, 4, Screen.UIHeight), Color.Red);

            UI.Draw(new Rectangle(240, 160, 800, 330), new Color(Color.Black, 180));
            DrawCentered("Options", 180, 80);
            DrawCentered("The quick brown fox jumps over the lazy dog", 290, 32);
            DrawCentered("The quick brown fox jumps over the lazy dog", 340, 20);
            DrawCentered($"Window {Engine.ScreenSize.X}x{Engine.ScreenSize.Y}, scale {Screen.Scale:0.###}, full screen: {Options.IsFullScreen}", 390, 24);
            DrawCentered($"Mouse {Input.UIMousePos.ToPoint()}", 430, 24);

            if (Platformer.Player != null)
                UI.DrawText("Player", Screen.WorldToUI(Platformer.Player.Pos - new Vector2(0, 10)), 24, Color.Yellow);

            UI.Draw(new Rectangle(Input.UIMousePos.ToPoint(), new Point(8, 8)), Color.Cyan);
        }

        private static void DrawCentered(string text, float y, float size)
            => UI.DrawText(text, new Vector2((Screen.UIWidth - UI.MeasureText(text, size).X) / 2, y), size, Color.White);
    }
}
#endif
