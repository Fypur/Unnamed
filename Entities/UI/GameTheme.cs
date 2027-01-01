using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using System.Linq;

namespace Unnamed
{
    public class GameTheme : UITheme
    {
        public const float TitleSize = 80;
        public const float SmallTextSize = 24;

        public GameTheme()
        {
            Font = "LexendDeca";
            TextSize = 40;
            RowSize = new Point(750, 50);
            SelectedColor = new Color(255, 255, 120);
        }

        public override Color GetColor(SelectableNode node, bool selected)
            => node is ControlPicker { Recording: true } ? Color.Red : base.GetColor(node, selected);

        public override string GetValueText(OptionNode option)
            => option is Slider ? $"< {option.Value} >" : option.Value;

        private const int controlIconSize = 44;
        private const int controlIconGap = 4;
        private const int controlDeviceGap = 24; //Between the keyboard and the controller

        //The controls are icons, keyboard first then controller, so that they all fit and show where the buttons are
        public override void RenderOption(OptionNode option, bool selected)
        {
            if (option is not ControlPicker picker || picker.Recording || picker.Controls.Count == 0)
            {
                base.RenderOption(option, selected);
                return;
            }

            Color color = GetColor(option, selected);
            UI.DrawText(option.Name, option.Area, new Vector2(0, 0.5f), TextSize, color);

            int x = option.Area.Right - GetControlsWidth(picker);
            int y = option.Area.Center.Y - controlIconSize / 2;
            bool? previousGamePad = null;

            foreach (Control control in OrderControls(picker))
            {
                bool gamePad = control.ControllerButton != null;
                if (previousGamePad is bool previous && previous != gamePad)
                    x += controlDeviceGap - controlIconGap;
                previousGamePad = gamePad;

                int width = GetControlWidth(control);
                if (ControlIcons.TryGet(control, out Texture2D texture, out Rectangle source))
                    UI.Draw(texture, new Rectangle(x, y, controlIconSize, controlIconSize), source, color);
                else
                    UI.DrawText(control.ToString(), new Rectangle(x, option.Area.Y, width, option.Area.Height), new Vector2(0, 0.5f), SmallTextSize, color);

                x += width + controlIconGap;
            }
        }

        public override Rectangle GetValueArea(OptionNode option)
        {
            if (option is not ControlPicker picker || picker.Recording || picker.Controls.Count == 0)
                return base.GetValueArea(option);

            int width = GetControlsWidth(picker);
            return new Rectangle(option.Area.Right - width, option.Area.Y, width, option.Area.Height);
        }

        private static IEnumerable<Control> OrderControls(ControlPicker picker)
            => picker.Controls.OrderBy((control) => control.ControllerButton != null);

        private int GetControlsWidth(ControlPicker picker)
        {
            List<Control> controls = OrderControls(picker).ToList();
            int width = controls.Sum(GetControlWidth) + controlIconGap * (controls.Count - 1);
            if (controls.Any((control) => control.ControllerButton != null) && controls.Any((control) => control.ControllerButton == null))
                width += controlDeviceGap - controlIconGap;
            return width;
        }

        private int GetControlWidth(Control control)
            => ControlIcons.TryGet(control, out _, out _) ? controlIconSize : (int)UI.MeasureText(control.ToString(), SmallTextSize).X;
    }
}
