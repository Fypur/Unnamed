using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class ScreenWipe : Entity
    {
        private float wipeTime;
        private Action onTransition;
        private Action onThreeFourths;
        private Action onEnd;

        private Sprite sprite;

        public ScreenWipe(float wipeTime, Color color, Action onTransition = null, Action onThreeFourths = null, Action onEnd = null) : base(new Vector2(1280, 0))
        {
            sprite = (Sprite)AddComponent(new Sprite(color));
            sprite.DestinationRectangle = new Rectangle((int)Pos.X, (int)Pos.Y, 1280, 720);

            this.wipeTime = wipeTime;
            this.onTransition = onTransition;
            this.onThreeFourths = onThreeFourths;
            this.onEnd = onEnd;
        }

        public override void Awake()
        {
            base.Awake();

            //Overlay = true;
            Vector2 initPos = Pos;
            Vector2 endPos = Pos - Engine.ScreenSize.OnlyX() * 2;

            AddComponent(new Timer(wipeTime / 2, (timer) =>
            {
                float reversed = Ease.Reverse(timer.Value / wipeTime, 0.5f);
                float eased = Ease.CubeInAndOut(reversed);
                Pos = Vector2.Lerp(initPos, endPos, eased);
                sprite.DestinationRectangle = new Rectangle((int)Pos.X, (int)Pos.Y, 1280, 720);
            },
            () =>
            {
                Pos = Vector2.Lerp(initPos, endPos, 0.5f);
                sprite.DestinationRectangle = new Rectangle((int)Pos.X, (int)Pos.Y, 1280, 720);

                AddComponent(new Coroutine(Coroutine.WaitFramesThen(1, () =>
                {
                    onTransition?.Invoke();

                    bool doOnce = false;
                    AddComponent(new Timer(wipeTime / 2, (timer) =>
                    {
                        float reversed = 0.5f + Ease.Reverse((timer.Value) / wipeTime, 0.5f);
                        float eased = Ease.CubeInAndOut(reversed);
                        Pos = Vector2.Lerp(initPos, endPos, eased);

                        if (!doOnce && reversed >= 0.75f)
                        {
                            onThreeFourths?.Invoke();
                            doOnce = true;
                        }
                    },
                    () =>
                    {
                        onEnd?.Invoke();
                        Engine.CurrentMap.Destroy(this);
                    }));
                })));
            }));
        }
    }
}
