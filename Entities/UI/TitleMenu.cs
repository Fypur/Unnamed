using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public abstract class TitleMenu : SlidingMenu
    {
        protected const int RowGap = 16;

        protected override Point GetPosition(Point size)
            => new Point(48, 272);

        protected override Vector2 SlideFrom(int index)
            => new Vector2(-450, 0);

        protected static Button CreateButton(string text, Action onPressed)
            => new Button(text, onPressed) { Size = new Point(384, 64), Centered = false };
    }
}
