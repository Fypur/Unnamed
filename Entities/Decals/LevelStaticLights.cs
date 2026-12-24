using Fiourp;
using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Unnamed
{
    public class LevelStaticLights : Entity
    {
        private List<(Light light, float? blinkTime)> lights = new();

        public LevelStaticLights() : base(Vector2.Zero) { }

        public void Add(Light light, float? blinkTime = null)
            => lights.Add((light, blinkTime));

        public override void Awake()
        {
            base.Awake();

            foreach ((Light light, float? blinkTime) in lights)
            {
                AddComponent(light);

                if (blinkTime is float time)
                    light.StartBlink(time);
            }
        }
    }
}
