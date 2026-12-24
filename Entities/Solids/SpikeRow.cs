using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Unnamed
{
    public class SpikeRow : Entity
    {
        public const int DefaultSize = 8;

        public int Width;
        public int Height;

        private Direction pointingTowards;
        private Vector2 move;
        private int spikeNb;
        private float rotation;

        private static Rectangle sourceRectangle = new Rectangle(32, 56, DefaultSize, DefaultSize);

        public SpikeRow(Vector2 position, int width, int height, Direction pointingTowards)
            : base(position)
        {
            Width = width;
            Height = height;

            int length = width > height ? width : height;

            spikeNb = length / DefaultSize;
            this.pointingTowards = pointingTowards;

            move = width < height ? new Vector2(0, DefaultSize) : new Vector2(DefaultSize, 0);

            Vector2 hPos = Vector2.Zero;
            int hWidth = Width;
            int hHeight = Height;
            switch (pointingTowards)
            {
                case Direction.Left:
                    hPos = new Vector2(Width / 2, 0);
                    hWidth /= 2;
                    break;
                case Direction.Right:
                    hWidth /= 2;
                    break;
                case Direction.Up:
                    hPos = new Vector2(0, Height / 2);
                    hHeight /= 2;
                    break;
                case Direction.Down:
                    hHeight /= 2;
                    break;
            }

            HurtBox h = new HurtBox(new AABBCollider(hPos, hWidth, hHeight));
            h.DeathConditions = Conditions;
            AddComponent(h);

            rotation = MathHelper.ToRadians(DirectionToRotation(pointingTowards));
        }

        public override void Render()
        {
            base.Render();

            for (int i = 0; i < spikeNb; i++)
            {
                Drawing.Draw(DataManager.Textures["Objects/Decals"], Pos + move * i + new Vector2(DefaultSize) / 2, sourceRectangle, Color.White, rotation, new Vector2(DefaultSize) / 2, Vector2.One);
            }
        }

        private bool Conditions(Player player)
        {
            if (pointingTowards == Direction.Up)
                return player.Velocity.Y >= 0;
            else if (pointingTowards == Direction.Down)
                return player.Velocity.Y <= 0;
            else if (pointingTowards == Direction.Left)
                return player.Velocity.X >= 0;
            else
                return player.Velocity.X <= 0;
        }

        public static float DirectionToRotation(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up:
                    return 0;
                case Direction.Down:
                    return 180;
                case Direction.Left:
                    return 270;
                default:
                    return 90;
            }
        }
    }
}
