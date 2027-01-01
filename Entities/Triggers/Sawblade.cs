using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class Sawblade : Entity
    {
        public float Radius;
        private Sprite sprite;
        public Sawblade(Vector2 position, float radius) : base(position)
        {
            Radius = radius;
            AddComponent(new HurtBox(new CircleCollider(new Vector2(radius), Radius - 2))); //Before the sprite, for its debug circle to be drawn over it
            AddComponent(sprite = new Sprite(DataManager.Objects["sawblade/sawblade"]));
            sprite.Origin = new Vector2(sprite.Width, sprite.Height) / 2;
            sprite.Offset = new Vector2(radius);
            sprite.Scale = new Vector2(2 * radius / sprite.Width); //Drawn at the size of the sawblade, 1 for the 16 px one of the texture
        }

        public Sawblade(Vector2 position, float radius, Vector2[] positions, float[] timesBetweenPositions, bool goingForwards)
            : this(position, radius)
        {
            if (positions.Length <= 0)
                return;

            AddComponent(new CycleMover(position, goingForwards, positions, timesBetweenPositions, Ease.CubeInAndOut, out Vector2 initPos));
        }

        public override void Update()
        {
            base.Update();

            sprite.Rotation += 0.1f;
        }

        public override void Render()
        {
            base.Render();
        }
    }
}
