using Fiourp;
using Microsoft.Xna.Framework;
using System.Collections;
using System.Collections.Generic;

namespace Unnamed
{
    public class ActivationTrigger : PlayerTrigger
    {
        private List<Entity> children;
        private bool waitForMovement;
        private bool triggered;

        public ActivationTrigger(Vector2 position, Vector2 size, List<Entity> children, bool waitForMovement) : base(position, size, null)
        {
            this.children = children;
            this.waitForMovement = waitForMovement;
        }

        public override void OnTriggerEnter(Player player)
        {
            base.OnTriggerEnter(player);

            if (triggered)
                return;

            triggered = true;

            if (waitForMovement)
                AddComponent(new Coroutine(ActivateWhenPlayerMoves(player)));
            else
                Activate();
        }

        private void Activate()
        {
            foreach (Entity entity in children)
            {
                if (entity is FallingPlatform falling)
                    falling.Fall();
                else if (entity is SwingTriggered swingTriggered)
                    swingTriggered.Fall();
                else if (entity is ChaseMissile missile)
                {
                    Engine.CurrentMap.Instantiate(missile);
                    GameState.CurrentLevel.DestroyOnUnload(missile);
                }
            }
        }

        private IEnumerator ActivateWhenPlayerMoves(Player player)
        {
            yield return new Coroutine.PausedUntil(() => player.Velocity != Vector2.Zero);
            Activate();
        }
    }
}
