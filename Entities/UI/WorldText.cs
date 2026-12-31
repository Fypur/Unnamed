using Fiourp;
using Microsoft.Xna.Framework;
using System;

namespace Unnamed
{
    public class WorldText : UIElement
    {
        private const string font = "Recursive-Medium";
        private const float charactersPerSecond = 60;
        private const float lineHeight = 5.75f; //In pixels of the world, like the position and the width

        public override UILayer Layer => UILayer.World;

        public string Text; //Desired shown text
        public bool Shown;

        private readonly Vector2 position;
        private readonly Color color;
        private readonly float maxWidth;

        private string writtenText; //Actually written text
        private float writtenCharacters;

        public WorldText(string text, Vector2 position, Color color, float maxWidth)
        {
            Text = text;
            writtenText = text;
            this.position = position;
            this.color = color;
            this.maxWidth = maxWidth;
        }

        public override void Update()
        {
            //This is here so that the actual shown text can switch : changing Text will make the WorldText erase everything and rewrite
            bool textChanged = writtenText != Text;

            if (Shown && !textChanged)
                writtenCharacters += charactersPerSecond * Engine.Deltatime;
            else
                writtenCharacters -= charactersPerSecond * Engine.Deltatime;

            writtenCharacters = MathHelper.Clamp(writtenCharacters, 0, ControlNames.Fill(writtenText).Length);

            //The new text is only written once the previous one is erased
            if (textChanged && writtenCharacters == 0)
                writtenText = Text;
        }

        public override void Render()
        {
            if (writtenCharacters == 0)
                return;

            string text = ControlNames.Fill(writtenText);
            float worldScale = (float)Screen.UIWidth / Engine.Cam.ViewportWidth;
            float size = lineHeight * worldScale;
            float width = UI.MeasureText(text, size, font).X;
            size *= Math.Min(maxWidth * worldScale / width, 1);

            int length = Math.Min((int)Math.Ceiling(writtenCharacters), text.Length);
            UI.DrawText(text[..length], Screen.WorldToUI(position), size, color, font);
        }
    }
}
