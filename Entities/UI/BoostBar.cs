using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class BoostBar : Entity
    {
        public float Value;
        public int Width;
        public int Height;

        private Sprite background;
        private Sprite filled;

        public BoostBar(Vector2 position, int width, int height, float value) : base(position)
        {
            Width = width;
            Height = height;
            Value = value;

            AddComponent(filled = new Sprite(Color.Orange));
            AddComponent(background = new Sprite(Color.Gray));

            background.DestinationRectangle = new Rectangle((int)position.X, (int)position.Y, width, height);
            filled.DestinationRectangle = new Rectangle((int)position.X, (int)position.Y, (int)(value / 100f), height);
        }

        public override void Update()
        {
            base.Update();

            background.DestinationRectangle = new Rectangle((int)Pos.X, (int)Pos.Y, Width, Height);
            filled.DestinationRectangle = new Rectangle((int)Pos.X, (int)Pos.Y, (int)(Value / 100f), Height);
        }
    }
}
