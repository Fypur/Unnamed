using Fiourp;
using Microsoft.Xna.Framework;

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
    }
}
