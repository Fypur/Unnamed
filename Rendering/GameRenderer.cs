using Fiourp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Unnamed.Bloom;

namespace Unnamed
{
    public class GameRenderer : IDisposable
    {
        public readonly List<PostEffect> PostEffects = new();

        private readonly GraphicsDevice graphicsDevice;
        private readonly BloomFilter bloomFilter;

        private readonly RenderTarget2D background;
        //The post effects go back and forth between these two: each one reads the result of the previous one
        private readonly RenderTarget2D composed;
        private readonly RenderTarget2D postEffect;
        private Texture2D result;

        //Drawing translucent things into a transparent target, then the target over the background, darkens them twice
        //with the usual blending. This keeps the colors of the target premultiplied by their alpha, and the target is
        //then drawn with AlphaBlend, which expects that: they end up over the background as if drawn on it directly
        private static readonly BlendState intoTransparentTarget = new BlendState
        {
            ColorSourceBlend = Blend.SourceAlpha,
            ColorDestinationBlend = Blend.InverseSourceAlpha,
            AlphaSourceBlend = Blend.One,
            AlphaDestinationBlend = Blend.InverseSourceAlpha,
        };

        //The camera only draws in its top left corner, GameCam.Size
        private static RenderTarget2D World => Engine.RenderTarget;
        private static RenderTarget2D Primitives => Engine.PrimitivesRenderTarget;
        private static RenderTarget2D LightMasks => Engine.LightsRenderTarget;

        public GameRenderer(GraphicsDevice graphicsDevice, ContentManager content)
        {
            this.graphicsDevice = graphicsDevice;

            background = CreateTarget();
            composed = CreateTarget();
            postEffect = CreateTarget();

            bloomFilter = new BloomFilter();
            bloomFilter.Load(graphicsDevice, content, World.Width, World.Height);
            bloomFilter.BloomPreset = BloomFilter.BloomPresets.SuperWide;
            //After the preset, which sets its own streak length
            bloomFilter.BloomThreshold = 0.4f;
            bloomFilter.BloomStreakLength = 0.4f;
            bloomFilter.BloomStrengthMultiplier = 0.55f;

            Effect vignette = DataManager.PixelShaders["Vignette"];
            vignette.Parameters["extent"].SetValue(0.4f);
            vignette.Parameters["strength"].SetValue(25f);

            PostEffects.Add(new ShaderEffect(vignette));
            PostEffects.Add(new BloomEffect(bloomFilter));
        }

        private RenderTarget2D CreateTarget()
            => new RenderTarget2D(graphicsDevice, World.Width, World.Height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

        public void Draw()
        {
            Clear(background, World, Primitives, LightMasks);

            DrawBackground();
            DrawWorld();
            DrawLightMasks();
#if DEBUG
            DrawDebug();
#endif
            Compose();
            result = ApplyPostEffects();
        }

        public void DrawToScreen(float brightness)
        {
            Drawing.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, null, null, null, null);
            Drawing.Draw(result, Screen.Bounds, Color.Lerp(Color.Black, Color.White, brightness));
            Drawing.End();
        }

        private void Clear(params RenderTarget2D[] targets)
        {
            foreach (RenderTarget2D target in targets)
            {
                graphicsDevice.SetRenderTarget(target);
                graphicsDevice.Clear(Color.Transparent);
            }
        }

        private void DrawBackground()
        {
            graphicsDevice.SetRenderTarget(background);
            Drawing.Begin(SpriteSortMode.Deferred, intoTransparentTarget, SamplerState.PointClamp, null, null, null, null);
            Platformer.BackgroundTile?.Render();
            Drawing.End();
        }

        //The entities, and the primitives they draw in their own target
        private void DrawWorld()
        {
            graphicsDevice.SetRenderTarget(World);
            Drawing.Begin(SpriteSortMode.Deferred, intoTransparentTarget, SamplerState.PointClamp, null, null, null, Platformer.GameCam.ViewMatrix);
            Drawing.BeginPrimitives(Primitives);

            Engine.CurrentMap.Render();

            Drawing.EndPrimitives();
            Drawing.End();
        }

        //Where the light of each light reaches, cut by the walls
        private static void DrawLightMasks()
        {
            Drawing.BeginPrimitives(LightMasks, null, BlendState.Opaque, false, null);
            Lighting.FlushLights(GameState.CurrentGrid.GridCollider);
            Drawing.EndPrimitives();
        }

#if DEBUG
        private static void DrawDebug()
        {
            Drawing.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, null, null, null, Platformer.GameCam.ViewMatrix);
            Drawing.DebugPoint(1, 1);
            Drawing.DebugEvents();
            Drawing.End();
        }
#endif

        //The background, the world and its primitives scaled to the screen, then the lights added over them
        private void Compose()
        {
            graphicsDevice.SetRenderTarget(composed);
            graphicsDevice.Clear(Color.Transparent);

            //The camera only draws in the top left corner of the world, and the background at the size of its texture, without the camera
            Rectangle cameraArea = new Rectangle(0, 0, Platformer.GameCam.Width, Platformer.GameCam.Height);
            Vector2 cameraScale = new Vector2(composed.Width, composed.Height) / Platformer.GameCam.Size;
            float backgroundScale = (float)composed.Width / Platformer.BackgroundTile.Width;

            Drawing.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, null);

            Drawing.Draw(background, Vector2.Zero, null, Color.White, 0, Vector2.Zero, Vector2.One * backgroundScale, SpriteEffects.None, 0);
            Drawing.Draw(World, Vector2.Zero, cameraArea, Color.White, 0, Vector2.Zero, cameraScale, SpriteEffects.None, 0);

            Drawing.End();

            Drawing.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp, null, null, null, null);
            Drawing.Draw(Primitives, Vector2.Zero, cameraArea, Color.White, 0, Vector2.Zero, cameraScale, SpriteEffects.None, 0);
            Drawing.End();

            Drawing.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp, null, null, null, Platformer.GameCam.ViewMatrix * Matrix.CreateScale(cameraScale.X));
            Lighting.DrawAllLights();
            Drawing.End();
        }

        private Texture2D ApplyPostEffects()
        {
            RenderTarget2D input = composed;
            RenderTarget2D output = postEffect;

            foreach (PostEffect effect in PostEffects)
            {
                if (!effect.Enabled)
                    continue;

                effect.Apply(input, output);
                (input, output) = (output, input);
            }

            return input;
        }

        public void Dispose()
        {
            bloomFilter.Dispose();
            background.Dispose();
            composed.Dispose();
            postEffect.Dispose();
        }
    }
}
