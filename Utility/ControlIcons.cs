using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;

namespace Unnamed
{
    //The icons of Kenney's Input Prompts (CC0, Content/Other/InputPrompts). The face buttons show their position,
    //the same on every controller, and the other buttons are drawn like on the connected controller
    public static class ControlIcons
    {
        private static readonly Dictionary<string, Dictionary<string, Rectangle>> atlases = new();

        public static bool TryGet(Control control, out Texture2D texture, out Rectangle source)
        {
            (string sheet, string name) = GetIcon(control, Input.GamePadLayout);

            texture = null;
            source = Rectangle.Empty;
            if (name == null || !GetAtlas(sheet).TryGetValue(name, out source))
                return false;

            texture = DataManager.Textures["UI/InputPrompts/" + sheet];
            return true;
        }

        private static Dictionary<string, Rectangle> GetAtlas(string sheet)
        {
            if (atlases.TryGetValue(sheet, out Dictionary<string, Rectangle> atlas))
                return atlas;

            //The y of Kenney's atlases starts from the bottom of the sheet
            int sheetHeight = DataManager.Textures["UI/InputPrompts/" + sheet].Height;

            atlas = new();
            foreach (XElement icon in XDocument.Load(Path.Combine("Content", "Other", "InputPrompts", sheet + ".xml")).Root.Elements("SubTexture"))
            {
                int height = (int)icon.Attribute("height");
                int y = sheetHeight - (int)icon.Attribute("y") - height;
                atlas[(string)icon.Attribute("name")] = new Rectangle((int)icon.Attribute("x"), y, (int)icon.Attribute("width"), height);
            }

            return atlases[sheet] = atlas;
        }

        private static (string Sheet, string Name) GetIcon(Control control, GamePadLayout layout)
        {
            if (control.Key is Keys key)
                return ("keyboard", GetKeyIcon(key));
            if (control.MouseButton is MouseButton mouseButton)
                return ("keyboard", GetMouseIcon(mouseButton));
            if (control.ControllerButton is Buttons button)
                return GetButtonIcon(button, layout);

            return (null, null);
        }

        private static (string Sheet, string Name) GetButtonIcon(Buttons button, GamePadLayout layout)
        {
            switch (button)
            {
                case FaceButtons.Bottom: return ("switch", "switch_buttons_down");
                case FaceButtons.Right: return ("switch", "switch_buttons_right");
                case FaceButtons.Left: return ("switch", "switch_buttons_left");
                case FaceButtons.Top: return ("switch", "switch_buttons_up");
            }

            (string sheet, string prefix) = layout switch
            {
                GamePadLayout.PlayStation => ("playstation", "playstation"),
                GamePadLayout.Nintendo => ("switch", "switch"),
                _ => ("xbox", "xbox"),
            };

            string name = button switch
            {
                Buttons.DPadUp => "_dpad_up",
                Buttons.DPadDown => "_dpad_down",
                Buttons.DPadLeft => "_dpad_left",
                Buttons.DPadRight => "_dpad_right",
                Buttons.LeftThumbstickUp => "_stick_l_up",
                Buttons.LeftThumbstickDown => "_stick_l_down",
                Buttons.LeftThumbstickLeft => "_stick_l_left",
                Buttons.LeftThumbstickRight => "_stick_l_right",
                Buttons.RightThumbstickUp => "_stick_r_up",
                Buttons.RightThumbstickDown => "_stick_r_down",
                Buttons.RightThumbstickLeft => "_stick_r_left",
                Buttons.RightThumbstickRight => "_stick_r_right",
                Buttons.LeftStick => "_stick_l_press",
                Buttons.RightStick => "_stick_r_press",
                _ => null
            };

            if (name != null)
                return (sheet, prefix + name);

            name = layout switch
            {
                GamePadLayout.PlayStation => button switch
                {
                    Buttons.LeftShoulder => "playstation_trigger_l1",
                    Buttons.RightShoulder => "playstation_trigger_r1",
                    Buttons.LeftTrigger => "playstation_trigger_l2",
                    Buttons.RightTrigger => "playstation_trigger_r2",
                    Buttons.Back => "playstation4_button_share",
                    Buttons.Start => "playstation4_button_options",
                    _ => null
                },
                GamePadLayout.Nintendo => button switch
                {
                    Buttons.LeftShoulder => "switch_button_l",
                    Buttons.RightShoulder => "switch_button_r",
                    Buttons.LeftTrigger => "switch_button_zl",
                    Buttons.RightTrigger => "switch_button_zr",
                    Buttons.Back => "switch_button_minus",
                    Buttons.Start => "switch_button_plus",
                    Buttons.BigButton => "switch_button_home",
                    _ => null
                },
                _ => button switch
                {
                    Buttons.LeftShoulder => "xbox_lb",
                    Buttons.RightShoulder => "xbox_rb",
                    Buttons.LeftTrigger => "xbox_lt",
                    Buttons.RightTrigger => "xbox_rt",
                    Buttons.Back => "xbox_button_view",
                    Buttons.Start => "xbox_button_menu",
                    Buttons.BigButton => "xbox_guide",
                    _ => null
                },
            };

            return (sheet, name);
        }

        private static string GetMouseIcon(MouseButton button) => button switch
        {
            MouseButton.Left => "mouse_left",
            MouseButton.Right => "mouse_right",
            MouseButton.Middle => "mouse_scroll",
            MouseButton.Macro1 => "mouse_side_back",
            MouseButton.Macro2 => "mouse_side_forward",
            _ => null
        };

        private static string GetKeyIcon(Keys key) => key switch
        {
            >= Keys.A and <= Keys.Z => "keyboard_" + key.ToString().ToLowerInvariant(),
            >= Keys.D0 and <= Keys.D9 => "keyboard_" + (key - Keys.D0),
            >= Keys.NumPad0 and <= Keys.NumPad9 => "keyboard_" + (key - Keys.NumPad0),
            >= Keys.F1 and <= Keys.F12 => "keyboard_f" + (key - Keys.F1 + 1),
            Keys.Up => "keyboard_arrow_up",
            Keys.Down => "keyboard_arrow_down",
            Keys.Left => "keyboard_arrow_left",
            Keys.Right => "keyboard_arrow_right",
            Keys.Space => "keyboard_space",
            Keys.Enter => "keyboard_enter",
            Keys.Escape => "keyboard_escape",
            Keys.Tab => "keyboard_tab",
            Keys.Back => "keyboard_backspace",
            Keys.LeftShift or Keys.RightShift => "keyboard_shift",
            Keys.LeftControl or Keys.RightControl => "keyboard_ctrl",
            Keys.LeftAlt or Keys.RightAlt => "keyboard_alt",
            Keys.LeftWindows or Keys.RightWindows => "keyboard_win",
            Keys.CapsLock => "keyboard_capslock",
            Keys.Delete => "keyboard_delete",
            Keys.Insert => "keyboard_insert",
            Keys.Home => "keyboard_home",
            Keys.End => "keyboard_end",
            Keys.PageUp => "keyboard_page_up",
            Keys.PageDown => "keyboard_page_down",
            Keys.NumLock => "keyboard_numlock",
            Keys.Pause => "keyboard_pause",
            Keys.PrintScreen => "keyboard_printscreen",
            Keys.Scroll => "keyboard_scroll_lock",
            Keys.OemComma => "keyboard_comma",
            Keys.OemPeriod or Keys.Decimal => "keyboard_period",
            Keys.OemMinus or Keys.Subtract => "keyboard_minus",
            Keys.OemPlus => "keyboard_equals",
            Keys.Add => "keyboard_numpad_plus",
            Keys.Multiply => "keyboard_asterisk",
            Keys.OemQuestion or Keys.Divide => "keyboard_slash_forward",
            Keys.OemPipe or Keys.OemBackslash => "keyboard_slash_back",
            Keys.OemSemicolon => "keyboard_semicolon",
            Keys.OemQuotes => "keyboard_apostrophe",
            Keys.OemOpenBrackets => "keyboard_bracket_open",
            Keys.OemCloseBrackets => "keyboard_bracket_close",
            Keys.OemTilde => "keyboard_tilde",
            _ => null
        };
    }
}
