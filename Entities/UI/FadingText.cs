using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class FadingText : UIElement
    {
        private readonly string text;
        private readonly float size;
        private readonly float fadeTime;
        private readonly float stayTime;
        private float time;

        public bool FadingOut => time >= fadeTime + stayTime;
        public bool Done => time >= fadeTime * 2 + stayTime;

        public FadingText(string text, float size, float fadeTime, float stayTime)
        {
            this.text = text;
            this.size = size;
            this.fadeTime = fadeTime;
            this.stayTime = stayTime;
        }

        public override void Update()
        {
            time += Engine.Deltatime;

            if (Done)
                UI.Remove(this);
        }

        public override void Render()
        {
            if (UI.TopMenu != null)
                return;

            float timeLeft = fadeTime * 2 + stayTime - time;
            float alpha = MathHelper.Clamp(Math.Min(time, timeLeft) / fadeTime, 0, 1);
            UI.DrawText(text, new Rectangle(Point.Zero, Screen.UISize.ToPoint()), new Vector2(0.5f), size, new Color(Color.White, alpha));
        }
    }
}
