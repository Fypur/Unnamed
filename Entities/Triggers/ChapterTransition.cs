using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class ChapterTransition : PlayerTrigger
    {
        public string ToLevel; //Iid or identifier of the level

        public ChapterTransition(Vector2 position, Vector2 size, string toLevel)
            : base(position, size, null)
        {
            ToLevel = toLevel;
        }

        public override void OnTriggerEnter(Player player)
        {
            base.OnTriggerEnter(player);

            if (player.Is(Player.States.Dead))
                return;

            Active = false;
            player.CanDie = false;

            ScreenWipe.Start(1.5f, Color.Black, FinishChapter);
        }

        private void FinishChapter()
        {
            (GameWorld toWorld, Guid toLevel) = LevelManager.FindLevel(ToLevel);

            Saving.SaveAndLoad(new SaveData()
            {
                CurrentLevel = toLevel.ToString(),
                WorldUnlocked = Math.Max(Platformer.WorldsUnlocked, (int)toWorld),
                CanJetpack = toWorld == GameWorld.Boss || toWorld == GameWorld.SwingJetpack,
            });

            GameState.FinishChapter();
        }
    }
}
