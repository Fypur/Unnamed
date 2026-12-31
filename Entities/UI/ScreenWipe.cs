using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public static class ScreenWipe
    {
        private static float time;
        private static Color color;
        private static Action onCovered;
        private static Action onThreeFourths;
        private static float progress = 1;

        public static void Start(float time, Color color, Action onCovered, Action onThreeFourths = null)
        {
            bool stillCovering = ScreenWipe.onCovered != null;
            if (stillCovering) //Dying while leaving a chapter doesn't cancel leaving it
                return;

            ScreenWipe.time = time;
            ScreenWipe.color = color;
            ScreenWipe.onCovered = onCovered;
            ScreenWipe.onThreeFourths = onThreeFourths;
            progress = 0;
        }

        public static void Update()
        {
            if (progress >= 1)
                return;

            if (progress == 0.5f)
                InvokeOnce(ref onCovered);

            //We lock progress at 0.5f so that we have a fully covered frame
            progress = Math.Min(progress + Engine.Deltatime / time, progress < 0.5f ? 0.5f : 1);

            if (progress >= 0.75f)
                InvokeOnce(ref onThreeFourths);
        }

        public static void Render()
        {
            if (progress >= 1)
                return;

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
