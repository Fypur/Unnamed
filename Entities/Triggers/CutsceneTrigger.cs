using Fiourp;
using Microsoft.Xna.Framework;
using System.Collections;

namespace Unnamed
{
    public class CutsceneTrigger : PlayerTrigger
    {
        public enum Types { ChaseLvl65, ChaseLvl66, ChaseLvl68, ChaseLvl71Bottom, ChaseLvl71Middle, ChaseLvl71Top, JetpackStolen, EndingIntro, Ending }

        private const float endingIntroFreezeTime = 1.4f;

        private readonly Types type;
        private bool triggered;
        private bool lockedInput;

        public CutsceneTrigger(Vector2 position, Vector2 size, Types type) : base(position, size, null)
        {
            this.type = type;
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
                //TODO: The chase boss sequences, JetpackStolen and Ending need ChaseBoss and the UI
            }
        }

        private IEnumerator EndingIntro()
        {
            Audio.StopEvent(Platformer.Music);
            LockInput(true);
            yield return new Coroutine.WaitForSeconds(endingIntroFreezeTime);
            LockInput(false);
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
                LockInput(false);
        }
    }
}
