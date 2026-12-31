using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public abstract class SlidingMenu : Menu
    {
        protected virtual float SlideTime => 1;

        protected virtual Vector2 SlideFrom(int index)
        {
            if (index == 0)
                return new Vector2(0, -200);

            return new Vector2(index % 2 == 1 ? -1200 : 1200, 0);
        }

        //One after the other
        protected override Vector2 GetOffset(int index, int count)
        {
            float progress = MathHelper.Clamp(ShownTime / SlideTime * count - index, 0, 1);
            return SlideFrom(index) * (1 - Ease.CubeInAndOut(progress));
        }
    }
}
