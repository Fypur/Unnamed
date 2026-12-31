using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class Grid : Kinematic
    {
        public GridCollider GridCollider;

        public Sprite[,] Tiles;

        private new GridCollider Collider => base.Collider as GridCollider;

        public Grid(Vector2 position, GridCollider gridCollider, Sprite[,] tileSprites) : base(position, gridCollider, null)
        {
            GridCollider = gridCollider;
            Tiles = tileSprites;
        }
        public override void Render()
        {
            base.Render();

            if (Drawing.GetCurrentPixelShader() != null)
                Drawing.SwitchPixelShader(null);

            Rectangle view = Engine.Cam.ViewBounds;
            Vector2 tileSize = new Vector2(GridCollider.TileWidth, GridCollider.TileHeight);
            Vector2 start = (view.Location.ToVector2() - Pos) / tileSize;
            Vector2 end = (view.Location.ToVector2() + view.Size.ToVector2() - Pos) / tileSize;

            for (int x = Math.Max((int)start.X, 0); x < Math.Min(end.X, Tiles.GetLength(1)); x++)
            {
                for (int y = Math.Max((int)start.Y, 0); y < Math.Min(end.Y, Tiles.GetLength(0)); y++)
                {
                    Vector2 pos = new Vector2(x * GridCollider.TileWidth, y * GridCollider.TileHeight) + Collider.WorldPos;
                    if (Tiles[y, x] != Sprite.None && Tiles[y, x] != null)
                        Tiles[y, x].Draw(pos);
                    if (Debug.DebugMode && GridCollider.GridLayout[y, x])
                        Drawing.DrawEdge(new Rectangle(pos.ToPoint(), new Point(GridCollider.TileWidth, GridCollider.TileHeight)), 1, Color.Blue);
                }
            }
        }
    }
}