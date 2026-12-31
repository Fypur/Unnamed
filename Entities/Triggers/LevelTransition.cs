using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class LevelTransition : PlayerTrigger
    {
        public Direction Direction;
        public string ToLevel;
        private const float transitionTime = 1f;

        public LevelTransition(Vector2 position, Vector2 size, string toLevel, Direction dir)
            : base(position, size, null)
        {
            ToLevel = toLevel;
            Direction = dir;
        }

        public override void OnTriggerEnter(Player player)
        {
            base.OnTriggerEnter(player);

            if (GameState.ChangingLevel)
                return;

            Platformer.GameCam.Pos = Platformer.GameCam.InBoundsPos(Platformer.GameCam.Pos);
            Platformer.GameCam.RemoveBoundaries();

            for (int i = Light.AllLights.Count - 1; i >= 0; i--)
                if (Light.AllLights[i].ParentEntity != player)
                    Light.AllLights[i].Visible = false;

            Level toLevel = GameState.BeginLevelChange(ToLevel, out Action finishLevelChange);

            player.CanMove = false;

            switch (Direction)
            {
                case Direction.Up:
                    player.Pos.Y = Pos.Y - player.AABBCollider.Height;
                    break;
                case Direction.Down:
                    player.Pos.Y = Pos.Y + player.AABBCollider.Height;
                    break;
                case Direction.Left:
                    player.Pos.X = Pos.X - player.AABBCollider.Width;
                    break;
                case Direction.Right:
                    player.Pos.X = Pos.X + player.AABBCollider.Width;
                    break;
            }

            //p.UpdateChildrenPos();
            player.CancelJump();

            //The target depends on the size the camera will have once zoomed back
            Vector2 startCamSize = Platformer.GameCam.Size;
            Platformer.GameCam.Size = Platformer.GameDefaultSize;
            Vector2 cameraTarget = Platformer.GameCam.InBoundsPos(player.MiddlePos, GameState.GetCameraBounds(toLevel));
            Platformer.GameCam.Size = startCamSize;

            Platformer.GameCam.Move(cameraTarget - Platformer.GameCam.Pos, transitionTime, Ease.CubeInAndOut, () => player.Is(Player.States.Dead));

            AddComponent(new Timer(transitionTime - Engine.Deltatime,
                (timer) => Platformer.GameCam.Size = Vector2.Lerp(startCamSize, Platformer.GameDefaultSize, Ease.CubeInAndOut(timer.AmountCompleted())),
                () =>
            {
                Platformer.GameCam.Size = Platformer.GameDefaultSize;
                player.CanMove = true;
                player.RefillJetpack();
                player.ResetSwing();

                if (Direction == Direction.Up)
                {
                    player.Velocity.Y = Math.Min(player.Velocity.Y, -200);
                    //p.LimitJetpackY(0.5f, 0.4f, () => p.Velocity.Y >= 0);
                }

                GameState.SetCameraBounds(toLevel);
                finishLevelChange();
                GameState.SaveProgress();
            }));
        }

        public static void InstaTransition(string toLevel)
        {
            GameState.SwitchToLevel(toLevel, () =>
            {
                Player p = Platformer.Player;

                var respawns = Engine.CurrentMap.Data.GetEntities<RespawnTrigger>();
                if (respawns.Count > 0)
                    p.Pos = respawns[0].RespawnPoint;

                p.RespawnPoint = p.Pos;
                //p.UpdateChildrenPos();
                p.CancelJump();

                p.RefillJetpack();
                p.ResetSwing();
                Platformer.GameCam.Size = Platformer.GameDefaultSize;
            });
        }
    }
}
