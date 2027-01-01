using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class StreetLight : Entity
    {
        private Sprite Sprite;
        private CircleLight light;
        private Sound3D sound;

        private Rectangle? turnOffRect;

        public StreetLight(Vector2 position, Rectangle? turnOffRect = null) : base(position)
        {
            Sprite = new Sprite(Color.White);
            AddComponent(Sprite);

            Sprite.Add(AnimData.All["StreetLight"]);
            Sprite.Play("light");

            this.turnOffRect = turnOffRect;
        }

        public static CircleLight CreateLight(Vector2 streetLightPosition)
            => new CircleLight(streetLightPosition + AnimData.All["StreetLight"].Animations["light"].Slices[0].Rect.Location.ToVector2(), 60, new Color(Color.White, 50), new Color(Color.White, 0));

        public override void Awake()
        {
            base.Awake();

            light = (CircleLight)AddComponent(CreateLight(Vector2.Zero));

            if (turnOffRect is Rectangle r)
            {
                CallbackTrigger v = new CallbackTrigger(r.Location.ToVector2(), r.Size.ToVector2(), null);
                v.OnTriggerEnterAction = (entity) =>
                {
                    Sprite.Play("blink");
                    v.SelfDestroy();

                    Sprite.OnChange =
                    () =>
                    {
                        Engine.CurrentMap.MiddlegroundSystem.Emit(Particles.Spark, Pos + light.LocalPosition, 20);
                        Sprite.OnChange = null;
                    };
                };

                Engine.CurrentMap.Instantiate(v);
                GameState.CurrentLevel.DestroyOnUnload(v);
            }

            sound = (Sound3D)AddComponent(new Sound3D("Ambience/StreetLight"));
        }

        public override void Update()
        {
            base.Update();

            if (Sprite.CurrentFrameTag is string tag)
            {
                if (tag.StartsWith("on"))
                {
                    light.Visible = true;
                    sound.Sound.setVolume(1);
                }
                else if (tag.StartsWith("off"))
                {
                    light.Visible = false;
                    sound.Sound.setVolume(0);
                }
            }
        }
    }
}
