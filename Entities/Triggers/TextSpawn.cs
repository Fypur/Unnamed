using Fiourp;
using Microsoft.Xna.Framework;

namespace Unnamed
{
    public class TextSpawn : PlayerTrigger
    {
        public string Text { get => worldText.Text; set => worldText.Text = value; }

        private readonly WorldText worldText;

        public TextSpawn(Vector2 position, Vector2 size, string text, Vector2 textPosition, Color color, float maxWidth)
            : base(position, size, null)
        {
            worldText = new WorldText(text, textPosition, color, maxWidth);
        }

        public override void Awake()
        {
            base.Awake();
            UI.Add(worldText);
        }

        public override void OnTriggerEnter(Player player)
        {
            base.OnTriggerEnter(player);
            worldText.Shown = true;
        }

        public override void OnTriggerExit(Player player)
        {
            base.OnTriggerExit(player);
            worldText.Shown = false;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            UI.Remove(worldText);
        }
    }
}
