using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;

namespace Unnamed
{
    public class JumpThru : Solid
    {
        private const int tileSize = 8;
        private Texture2D texture;

        public JumpThru(Vector2 position, int width, int height, string textureId = "industrial2") : base(position, new AABBCollider(Vector2.Zero, width, height), new Sprite())
        {
            texture = DataManager.Objects["jumpthrus/" + textureId];
            Layer = 2;

            Collider = new AABBCollider(Vector2.Zero, width, height);
            AddComponent(Collider);
        }

        public override void Awake()
        {
            base.Awake();

            GridCollider grid = GameState.CurrentGrid.GridCollider;
            bool onWallLeft = grid.Contains(Pos - Vector2.UnitX);
            bool onWallRight = grid.Contains(Pos + new Vector2(AABBCollider.Width, 0) + Vector2.UnitX);

            Sprite.NineSliceSettings = new NineSliceRandom((int)(Pos.X + Pos.Y))
            {
                TopLeft = new List<Sprite>() { GetTile(0, onWallLeft ? 0 : tileSize) },
                Top = GetMiddleTiles(),
                TopRight = new List<Sprite>() { GetTile(texture.Width - tileSize, onWallRight ? 0 : tileSize) },
                Repeat = true,
            };
        }

        private List<Sprite> GetMiddleTiles()
        {
            List<Sprite> tiles = new();

            for (int x = tileSize; x < texture.Width - tileSize; x += tileSize)
                for (int y = 0; y < texture.Height; y += tileSize)
                    tiles.Add(GetTile(x, y));

            return tiles;
        }

        private Sprite GetTile(int x, int y)
            => new Sprite(texture) { SourceRectangle = new Rectangle(x, y, tileSize, tileSize) };

        public override bool CollidingConditions(Collider other)
        {
            if (other.ParentEntity is JumpThru && other.Bounds.Y != Collider.WorldPos.Y + ((AABBCollider)Collider).Height - 1)
                return false;

            /*Debug.PointUpdate(new Vector2(Collider.AbsolutePosition.X, Collider.AbsoluteTop), new Vector2(other.AbsolutePosition.X, other.AbsoluteBottom));

            Debug.LogUpdate("jumpthru: " + new Vector2(Collider.AbsolutePosition.X, Collider.AbsoluteTop), "other: " + new Vector2(other.AbsolutePosition.X, other.AbsoluteBottom));*/

            if (other.ParentEntity is Actor actor)
            {
                if (actor.Velocity.Y < 0)
                    return false;
            }

            if (other.ParentEntity is Solid solid && solid.Velocity.Y < 0)
                return false;

            if (Collider.WorldPos.Y != other.Bounds.Bottom - 1)
                return false;



            return true;
        }
    }
}
