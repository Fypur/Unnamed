using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections;

namespace Unnamed
{
    public class CutsceneTrigger : PlayerTrigger
    {
        public enum Types { JetpackStolen, EndingIntro, Ending }

        private readonly Types type;
        private readonly Vector2[] positions;
        private bool triggered;
        private bool lockedInput;
        private Player controlledPlayer;

        public CutsceneTrigger(Vector2 position, Vector2 size, Types type, Vector2[] positions) : base(position, size, null)
        {
            this.type = type;
            this.positions = positions;
        }

        public override void OnTriggerEnter(Player player)
        {
            base.OnTriggerEnter(player);

            if (triggered)
                return;

            triggered = true;

            switch (type)
            {
                case Types.EndingIntro:
                    AddComponent(new Coroutine(EndingIntro()));
                    break;
                case Types.Ending:
                    AddComponent(new Coroutine(Ending(player)));
                    break;
                //TODO: JetpackStolen needs ChaseBoss and the UI
            }
        }

        private IEnumerator EndingIntro()
        {
            const float freezeTime = 1.4f;

            Audio.StopEvent(Platformer.Music);
            LockInput(true);
            yield return new Coroutine.WaitForSeconds(freezeTime);
            LockInput(false);
        }

        private IEnumerator Ending(Player player)
        {
            const float freezeTime = 1.5f;
            const float runTime = 0.7f;
            const float riseTime = 0.4f;
            const float fallTime = 0.7f;
            const float jumpTimeX = 1.2f;
            const float fadeTime = 1;

            if (positions == null || positions.Length != 3)
            {
                Debug.Log("CutsceneTrigger Ending: the positions should be the end of the run, the top of the jump and the end of the fall");
                yield break;
            }

            Audio.StopEvent(Platformer.Music, true);
            Platformer.CanPause = false;
            LockInput(true);
            yield return new Coroutine.WaitForSeconds(freezeTime);

            controlledPlayer = player;
            player.CanDie = false;
            player.CanMove = false;
            player.CanAnimateSprite = true;
            player.Velocity = Vector2.Zero;
            player.Facing = 1;
            LockInput(false);

            Vector2 start = player.Pos;
            player.PlayOverState("run");
            yield return Tween(runTime, (amount) => player.Pos = Vector2.Lerp(start, positions[0], amount));

            float topY = positions[1].Y;
            Vector2 end = positions[2];

            player.PlayOverState("jump");
            AddComponent(new Coroutine(Tween(jumpTimeX, (amount) => player.Pos.X = MathHelper.Lerp(positions[0].X, end.X, amount))));
            yield return Tween(riseTime, (amount) => player.Pos.Y = MathHelper.Lerp(positions[0].Y, topY, Ease.CubicOut(amount)));

            player.PlayOverState("fall");
            yield return Tween(fallTime, (amount) => player.Pos.Y = MathHelper.Lerp(topY, end.Y, Ease.CubicIn(amount)));

            yield return Tween(fadeTime, (amount) => Platformer.Brightness = 1 - amount);
            player.Active = false;

            yield return new Coroutine.WaitForSeconds(2);
            yield return Credit("A game by Fypur", GameTheme.TitleSize, 3);
            yield return Credit("with help from catapillie", UI.Theme.TextSize, 2);
            yield return Credit("With Inspiration from:\nCeleste\nHollow Knight\nOri", UI.Theme.TextSize, 1.5f);
            yield return Credit("Thanks for playing!", GameTheme.TitleSize, 3);

            ScreenWipe.StartOverMenus(1, Color.Black, GameState.SaveAndExitToMenu);
        }

        private static IEnumerator Credit(string text, float size, float stayTime)
        {
            FadingText credit = new FadingText(text, size, 1, stayTime);
            UI.Add(credit);
            yield return new Coroutine.PausedUntil(() => credit.Done);
        }

        private static IEnumerator Tween(float time, Action<float> update)
        {
            for (float timer = 0; timer < time; timer += Engine.Deltatime)
            {
                update(timer / time);
                yield return null;
            }

            update(1);
        }

        private void LockInput(bool locked)
        {
            lockedInput = locked;
            Platformer.InputLocked = locked;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();

            if (lockedInput)
            {
                LockInput(false);
                Platformer.CanPause = true;
            }

            if (controlledPlayer != null)
            {
                controlledPlayer.Active = true;
                controlledPlayer.CanDie = true;
                controlledPlayer.CanMove = true;
                controlledPlayer.CanAnimateSprite = false;
                Platformer.CanPause = true;
                Platformer.Brightness = 1;
            }
        }
    }
}
