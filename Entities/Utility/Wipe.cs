using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections;

namespace Unnamed
{
    public class Wipe : Entity
    {
        private readonly Rectangle area;
        private readonly Color color;
        private float progress;

        public Wipe(Rectangle area, float time, Color color, Func<bool> canUncover, Action onCovered) : base(area.Location.ToVector2())
        {
            this.area = area;
            this.color = color;
            Layer = 3;

            AddComponent(new Coroutine(Play(time, canUncover, onCovered)));
        }

        private IEnumerator Play(float time, Func<bool> canUncover, Action onCovered)
        {
            while (progress < 0.5f)
            {
                progress = Math.Min(progress + Engine.Deltatime / time, 0.5f);
                yield return null;
            }

            while (!canUncover())
                yield return null;

            onCovered();

            while (progress < 1)
            {
                progress = Math.Min(progress + Engine.Deltatime / time, 1);
                yield return null;
            }

            SelfDestroy();
        }

        public override void Render()
        {
            base.Render();

            //Grows from the left until halfway, then shrinks to the right
            float edges = Ease.CubeInAndOut(progress) * 2;
            int left = (int)Math.Round(area.Width * Math.Max(edges - 1, 0));
            int right = (int)Math.Ceiling(area.Width * Math.Min(edges, 1));

            Drawing.Draw(new Rectangle(area.X + left, area.Y, right - left, area.Height), color);
        }
    }
}
