using Fiourp;
using Microsoft.Xna.Framework;
using System;
using System.Collections;
using System.Linq;

namespace Unnamed
{
    public class CutsceneTrigger : PlayerTrigger
    {
        public enum Types { JetpackStolen, EndingIntro, Ending }

        private readonly Types type;
        private readonly Vector2[] positions;
        private readonly Guid iid;
        private bool triggered;
        private bool lockedInput;
        private bool controllingPlayer;

        public CutsceneTrigger(Vector2 position, Vector2 size, Types type, Vector2[] positions, Guid iid) : base(position, size, null)
        {
            this.type = type;
            this.positions = positions;
            this.iid = iid;
        }

        public override void Awake()
        {
            base.Awake();

            //A cutscene that only plays once is collected when played
            if (GameState.CollectedEntityIids.Contains(iid))
            {
                triggered = true;
                return;
            }

            if (type == Types.JetpackStolen)
                AddJetpackStolenBoss();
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
                case Types.JetpackStolen:
                    AddComponent(new Coroutine(JetpackStolen(player)));
                    break;
            }
        }

        private void AddJetpackStolenBoss()
        {
            if (positions == null || positions.Length != 9)
            {
                Debug.Log("CutsceneTrigger JetpackStolen: the positions should be the boss's path (its start, then a peak and a landing for each of its 3 jumps), then the player's feet once up and where the jetpack falls");
                triggered = true;
                return;
            }

            Vector2[] path = positions.Take(7).Select(ToFeet).ToArray();
            ChaseBossTrigger bossTrigger = new ChaseBossTrigger(Pos, AABBCollider.Size, ChaseBoss.SequencesID.JetpackStolen, path, Array.Empty<Entity>());
            Engine.CurrentMap.Instantiate(bossTrigger);
            GameState.CurrentLevel.DestroyOnUnload(bossTrigger);
        }

        private IEnumerator JetpackStolen(Player player)
        {
            const float throwTime = 0.4f;
            const float throwSpin = -MathHelper.TwoPi - MathHelper.PiOver4;
            const float jetpackFallTime = 1.5f;

            Vector2 standingPos = ToFeet(positions[7]) - new Vector2(Player.PlayerWidth / 2, Player.PlayerHeight);
            Vector2 lyingPos = standingPos + new Vector2(0, 3);
            Vector2 jetpackEnd = ToFeet(positions[8]);

            Audio.StopEvent(Platformer.Music, true);
            Platformer.CanPause = false;
            LockInput(true);
            controllingPlayer = true;
            player.CanDie = false;

            yield return new Coroutine.PausedUntil(() => Engine.CurrentMap.Data.GetEntity<ChaseBoss>()?.Landings >= 1);

            //The boss's landing throws the player
            player.CanMove = false;
            player.CanAnimateSprite = true;
            player.Velocity = Vector2.Zero;
            player.PlayOverState("projected");

            Vector2 thrownFrom = player.Pos;
            yield return Tween(throwTime, (amount) =>
            {
                player.Pos = Bezier.Quadratic(new Vector2[] { thrownFrom, (thrownFrom + lyingPos) / 2 + new Vector2(0, -20), lyingPos }, amount);
                player.Sprite.Rotation = throwSpin * amount;
            });

            //And their jetpack falls out of the screen
            Vector2 jetpackStart = player.MiddlePos;
            Entity jetpack = Engine.CurrentMap.Instantiate(new Entity(jetpackStart));
            jetpack.AddComponent(new CircleLight(Vector2.Zero, 4, new Color(Color.White, 200), new Color(Color.White, 0)));
            GameState.CurrentLevel.DestroyOnUnload(jetpack);

            yield return Tween(jetpackFallTime, (amount) => jetpack.Pos = Bezier.Quadratic(new Vector2[] { jetpackStart, (jetpackStart + jetpackEnd) / 2 + new Vector2(0, -60), jetpackEnd }, amount));
            jetpack.SelfDestroy();
            yield return new Coroutine.WaitForSeconds(3.5f);

            player.Pos = standingPos;
            player.Sprite.Rotation = 0;
            player.PlayOverState("pickUpReverse");
            player.CanJetpack = false;
            GameState.CollectedEntityIids.Add(iid);
            yield return new Coroutine.WaitForSeconds(1.5f);

            FadingText message = new FadingText("Jetpack has been lost", UI.Theme.TextSize, 0.5f, 2.5f);
            UI.Add(message);
            yield return new Coroutine.PausedUntil(() => message.Done);

            LockInput(false);
            ReleasePlayer();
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

            controllingPlayer = true;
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

            ScreenWipe.StartOverMenus(1, Color.Black, GameState.FinishGame);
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

        //Feet are at the bottom of a point's cell
        private static Vector2 ToFeet(Vector2 point)
            => point + new Vector2(0, GameState.CurrentGrid.GridCollider.TileHeight / 2);

        private void LockInput(bool locked)
        {
            lockedInput = locked;
            Platformer.Player.IgnoresInput = locked;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();

            if (lockedInput)
            {
                LockInput(false);
                Platformer.CanPause = true;
            }

            if (controllingPlayer)
                ReleasePlayer();
        }

        private void ReleasePlayer()
        {
            Player player = Platformer.Player;
            player.Active = true;
            player.CanDie = true;
            player.CanMove = true;
            player.CanAnimateSprite = false;
            player.Sprite.Rotation = 0;
            Platformer.CanPause = true;
            Platformer.Brightness = 1;
            controllingPlayer = false;
        }
    }
}
