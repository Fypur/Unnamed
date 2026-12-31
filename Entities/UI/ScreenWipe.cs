using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class ScreenWipe : UIElement
    {
        private readonly float time;
        private readonly Color color;
        private Action onCovered;
        private Action onThreeFourths;
        private float progress;

        private ScreenWipe(float time, Color color, Action onCovered, Action onThreeFourths)
        {
            this.time = time;
            this.color = color;
            this.onCovered = onCovered;
            this.onThreeFourths = onThreeFourths;
        }

        public static void Start(float time, Color color, Action onCovered, Action onThreeFourths = null)
        {
            ScreenWipe current = UI.Get<ScreenWipe>();

            bool stillCovering = current?.onCovered != null;
            if (stillCovering) //Dying while leaving a chapter doesn't cancel leaving it
                return;

            UI.Remove(current);
            UI.Add(new ScreenWipe(time, color, onCovered, onThreeFourths));
        }

        public override void Update()
        {
            if (progress == 0.5f)
                InvokeOnce(ref onCovered);

            //We lock progress at 0.5f so that we have a fully covered frame
            progress = Math.Min(progress + Engine.Deltatime / time, progress < 0.5f ? 0.5f : 1);

            if (progress >= 0.75f)
                InvokeOnce(ref onThreeFourths);

            if (progress >= 1)
                UI.Remove(this);
        }

        public override void Render()
        {
            int x = (int)MathHelper.Lerp(Screen.UIWidth, -Screen.UIWidth, Ease.CubeInAndOut(progress));
            UI.Draw(new Rectangle(x, 0, Screen.UIWidth, Screen.UIHeight), color);
        }

        private static void InvokeOnce(ref Action action)
        {
            Action invoked = action;
            action = null;
            invoked?.Invoke();
        }
    }
}
