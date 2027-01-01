using Fiourp;
using Microsoft.Xna.Framework.Input;
using System.Text.RegularExpressions;

namespace Unnamed
{
    public static class ControlNames
    {
        private const string noControl = "___";

        //Replaces {Jump}, {Jetpack}, {Swing} and {Move} by the controls of the player
        public static string Fill(string text)
        {
            if (!text.Contains('{'))
                return text;

            return text
                .Replace("{Jump}", GetName(Player.JumpControls))
                .Replace("{Jetpack}", GetName(Player.JetpackControls))
                .Replace("{Swing}", GetName(Player.SwingControls))
                .Replace("{Move}", GetMoveNames());
        }

        private static string GetMoveNames()
        {
            if (Input.GamePadConnected && MoveWith(Buttons.LeftThumbstickUp, Buttons.LeftThumbstickLeft, Buttons.LeftThumbstickDown, Buttons.LeftThumbstickRight))
                return "the Left Stick";

            if (!Input.GamePadConnected && MoveWith(Keys.Up, Keys.Left, Keys.Down, Keys.Right))
                return "the Arrow Keys";

            return $"{GetName(Player.UpControls)} {GetName(Player.LeftControls)} {GetName(Player.DownControls)} {GetName(Player.RightControls)}";
        }

        private static bool MoveWith(Keys up, Keys left, Keys down, Keys right)
            => MoveWith(new Control(up), new Control(left), new Control(down), new Control(right));

        private static bool MoveWith(Buttons up, Buttons left, Buttons down, Buttons right)
            => MoveWith(new Control(up), new Control(left), new Control(down), new Control(right));

        private static bool MoveWith(Control up, Control left, Control down, Control right)
            => Player.UpControls.Controls.Contains(up) && Player.LeftControls.Controls.Contains(left)
                && Player.DownControls.Controls.Contains(down) && Player.RightControls.Controls.Contains(right);

        //Only the first one, as the texts have to stay short
        private static string GetName(ControlList controls)
        {
            int index = controls.Controls.FindIndex((control) => control.ControllerButton != null == Input.GamePadConnected);
            if (index == -1)
                return noControl;

            Control control = controls.Controls[index];
            if (control.ControllerButton is Buttons button)
                return ButtonNames.Get(button, Input.GamePadLayout);

            return Regex.Replace(control.ToString(), "(?<=[a-z])(?=[A-Z])", " "); //LeftShift to Left Shift
        }
    }
}
