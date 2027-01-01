#if DEBUG
using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Unnamed
{
    public static class GhostRecorder
    {
        private static readonly List<GhostFrame> frames = new();
        private static Ghost ghost;

        public static void Update()
        {
            Player player = Platformer.Player;

            if (player.Is(Player.States.Dead))
                ghost = null;
            else if (ghost != null)
                Record(player);

            if (Input.GetKeyDown(Keys.G))
            {
                if (ghost == null)
                    Start(player);
                else
                    Save();
            }
        }

        private static void Start(Player player)
        {
            ghost = Engine.CurrentMap.Data.GetEntity<Ghost>();
            if (ghost == null)
                return;

            frames.Clear();
            player.ExactPos = ghost.StartPos;
            player.Velocity = Vector2.Zero;
        }

        private static void Record(Player player)
        {
            Debug.LogUpdate("Recording ghost");

            string animation = AnimData.All["Player"].Animations.First((anim) => anim.Value == player.Sprite.CurrentAnimation).Key;
            frames.Add(new GhostFrame(player.Pos - ghost.StartPos, player.Sprite.Rotation, animation, player.Sprite.CurrentFrame, player.IsFlipped, player.Jetpacking));
        }

        private static void Save()
        {
            GhostReplay.Save(Path.Combine("Content", ghost.ReplayPath), frames);

            if (DebugTools.FindSourceContentDirectory() is string sourceContentDir)
                GhostReplay.Save(Path.Combine(sourceContentDir, ghost.ReplayPath), frames);

            ghost.LoadReplay();
            ghost = null;
        }
    }
}
#endif
