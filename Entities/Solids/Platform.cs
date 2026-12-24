using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class Platform : Solid
    {
        private static NineSlice DefaultNineSlice = new NineSliceSimple(IndustrialTile(120, 0), IndustrialTile(136, 0), IndustrialTile(120, 16), IndustrialTile(136, 16),
            IndustrialTile(128, 0), IndustrialTile(120, 8), IndustrialTile(136, 8), IndustrialTile(128, 16), IndustrialTile(128, 8), true);

        private static Sprite IndustrialTile(int x, int y)
            => new Sprite(DataManager.Textures["Tilesets/industrialAll"]) { SourceRectangle = new Rectangle(x, y, 8, 8) };

        public Platform(Vector2 position, int width, int height)
            : base(position, new AABBCollider(Vector2.Zero, width, height), new Sprite())
        {
            Sprite.NineSliceSettings = DefaultNineSlice;
        }

        public Platform(Vector2 position, int width, int height, Vector2[] positions, float[] timesBetweenPositions, bool goingForwards)
            : this(position, width, height)
        {
            if (positions.Length <= 0)
                return;

            AddComponent(new CycleMover(position, width, height, goingForwards, positions, timesBetweenPositions, Ease.CubeInAndOut, out Vector2 initPos));
            ExactPos = initPos;
        }
    }
}
