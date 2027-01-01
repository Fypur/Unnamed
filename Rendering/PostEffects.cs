using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Unnamed.Bloom;

namespace Unnamed
{
    //A step of GameRenderer applied to the whole image: it draws its input, changed, into its output
    public abstract class PostEffect
    {
        public bool Enabled = true;

        protected static GraphicsDevice GraphicsDevice => Engine.Graphics.GraphicsDevice;

        public abstract void Apply(Texture2D input, RenderTarget2D output);
    }

    //Draws the image through a pixel shader. An Effect keeps its parameters, so they only need to be set once
    public class ShaderEffect : PostEffect
    {
        public readonly Effect Shader;

        public ShaderEffect(Effect shader)
        {
            Shader = shader;
        }

        public override void Apply(Texture2D input, RenderTarget2D output)
        {
            GraphicsDevice.SetRenderTarget(output);
            GraphicsDevice.Clear(Color.Transparent);

            Drawing.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, Shader, null);
            Drawing.Draw(input, Vector2.Zero, Color.White);
            Drawing.End();
        }
    }

    //Adds the glow of the bright parts of the image. BloomFilter gives the glow alone, in a texture of its own
    public class BloomEffect : PostEffect
    {
        private readonly BloomFilter filter;

        public BloomEffect(BloomFilter filter)
        {
            this.filter = filter;
        }

        public override void Apply(Texture2D input, RenderTarget2D output)
        {
            //The filter draws in its own targets and leaves the graphics device on them
            Texture2D glow = filter.Draw(input, input.Width, input.Height);

            GraphicsDevice.SetRenderTarget(output);
            GraphicsDevice.Clear(Color.Transparent);

            Drawing.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp, null, null, null, null);
            Drawing.Draw(glow, Vector2.Zero);
            Drawing.Draw(input, Vector2.Zero, Color.White);
            Drawing.End();
        }
    }
}
