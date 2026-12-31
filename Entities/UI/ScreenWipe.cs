using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class ScreenWipe : UIElement
    {
        public override UILayer Layer { get; }
        public override bool BlocksMenus => Layer == UILayer.OverMenus && onCovered != null;

        private readonly float time;
        private readonly Color color;
        private Action onCovered;
        private Action onThreeFourths;
        private float progress;

        private ScreenWipe(UILayer layer, float time, Color color, Action onCovered, Action onThreeFourths = null)
        {
            Layer = layer;
            this.time = time;
            this.color = color;
            this.onCovered = onCovered;
            this.onThreeFourths = onThreeFourths;
        }

        public static void Start(float time, Color color, Action onCovered, Action onThreeFourths = null)
        {
            UI.Remove(UI.Get<ScreenWipe>(UILayer.Game)); //The previous one can still be opening when dying right after a respawn
            UI.Add(new ScreenWipe(UILayer.Game, time, color, onCovered, onThreeFourths));
        }

        public static void StartOverMenus(float time, Color color, Action onCovered)
            => UI.Add(new ScreenWipe(UILayer.OverMenus, time, color, onCovered));

        public override void Update()
        {
            float deltatime = Layer == UILayer.Game ? Engine.Deltatime : UI.Deltatime;

            if (progress == 0.5f)
                InvokeOnce(ref onCovered);

            //We lock progress at 0.5f so that we have a fully covered frame
            progress = Math.Min(progress + deltatime / time, progress < 0.5f ? 0.5f : 1);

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
