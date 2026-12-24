using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OP_Engine.Utility;
using OP_Engine.Controls;
using OP_Engine.Menus;
using OP_Engine.Rendering;
using OP_Engine.Tiles;
using OP_Engine.Time;

namespace Despicaville.Util
{
    public static class ShaderUtil
    {
        public static Effect? BloomExtract;
        public static Effect? BloomCombine;
        public static Effect? DynamicLighting;
        public static RenderTarget2D? DynamicLighting_Render;
        public static RenderTarget2D? DynamicLighting_LightMap;
        public static RenderTarget2D? RenderTarget_BrightAreas;
        public static RenderTarget2D? RenderTarget_Blurred;

        public static void Init()
        {
            if (Main.Game == null ||
                Main.Game.GraphicsManager == null ||
                Main.Game.RenderingManager?.BufferRenderer == null)
            {
                return;
            }

            DynamicLighting_Render = new RenderTarget2D(Main.Game.GraphicsManager.GraphicsDevice, Main.Game.Resolution.X, Main.Game.Resolution.Y);

            DynamicLighting_LightMap = new RenderTarget2D(Main.Game.GraphicsManager.GraphicsDevice, Main.Game.Resolution.X, Main.Game.Resolution.Y);
            Main.Game.GraphicsManager.GraphicsDevice.SetRenderTarget(DynamicLighting_LightMap);
            Main.Game.GraphicsManager.GraphicsDevice.Clear(Color.White);
            Main.Game.GraphicsManager.GraphicsDevice.SetRenderTarget(Main.Game.RenderingManager.BufferRenderer.RenderTarget);

            RenderTarget_BrightAreas = new RenderTarget2D(Main.Game.GraphicsManager.GraphicsDevice, Main.Game.Resolution.X, Main.Game.Resolution.Y);
            RenderTarget_Blurred = new RenderTarget2D(Main.Game.GraphicsManager.GraphicsDevice, Main.Game.Resolution.X, Main.Game.Resolution.Y);

            BloomExtract = AssetManager.Shaders["BloomExtract"];

            BloomCombine = AssetManager.Shaders["BloomCombine"];
            BloomCombine.Parameters["BaseIntensity"].SetValue(1f);
            BloomCombine.Parameters["BloomSaturation"].SetValue(1.5f);
            BloomCombine.Parameters["BaseSaturation"].SetValue(1f);

            DynamicLighting = AssetManager.Shaders["DynamicLighting"];
        }

        public static Vector2[] HorizontalOffsets(int radius, float textureWidth)
        {
            Vector2[] offsets = new Vector2[radius * 2 + 1];

            int index;
            float xOffset = 1.0f / textureWidth;

            for (int i = -radius; i <= radius; ++i)
            {
                index = i + radius;
                offsets[index] = new Vector2(i * xOffset, 0.0f);
            }

            return offsets;
        }

        public static Vector2[] VerticalOffsets(int radius, float textureHeight)
        {
            Vector2[] offsets = new Vector2[radius * 2 + 1];

            int index;
            float yOffset = 1.0f / textureHeight;

            for (int i = -radius; i <= radius; ++i)
            {
                index = i + radius;
                offsets[index] = new Vector2(0.0f, i * yOffset);
            }

            return offsets;
        }

        public static float[] Kernel(int radius, float amount)
        {
            float[] kernel = new float[radius * 2 + 1];
            float sigma = radius / amount;

            float twoSigmaSquare = 2.0f * sigma * sigma;
            float sigmaRoot = (float)Math.Sqrt(twoSigmaSquare * Math.PI);
            float total = 0.0f;
            float distance;
            int index;

            for (int i = -radius; i <= radius; ++i)
            {
                distance = i * i;
                index = i + radius;
                kernel[index] = (float)Math.Exp(-distance / twoSigmaSquare) / sigmaRoot;
                total += kernel[index];
            }

            for (int i = 0; i < kernel.Length; ++i)
            {
                kernel[i] /= total;
            }

            return kernel;
        }

        public static void Apply_GaussianBlur(SpriteBatch spriteBatch, int radius, Texture2D texture, Region region, bool vertical)
        {
            if (Main.Game == null ||
                Main.Game.SpriteBatch == null)
            {
                return;
            }

            Effect GaussianBlur = AssetManager.Shaders["GaussianBlur"];
            GaussianBlur.Parameters["SampleWeights"].SetValue(Kernel(radius, 2.0f));
            GaussianBlur.Parameters["Texture1"].SetValue(texture);

            if (vertical)
            {
                GaussianBlur.Parameters["SampleOffsets"].SetValue(VerticalOffsets(radius, texture.Height));
            }
            else
            {
                GaussianBlur.Parameters["SampleOffsets"].SetValue(HorizontalOffsets(radius, texture.Width));
            }

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, null, null, null, GaussianBlur);
            spriteBatch.Draw(texture, region.ToRectangle, new Rectangle(0, 0, Main.Game.Resolution.X, Main.Game.Resolution.Y), Color.White);
            spriteBatch.End();
        }

        public static void Apply_Bloom(SpriteBatch spriteBatch, Menu menu)
        {
            if (Main.Game == null ||
                Main.Game.GraphicsManager == null ||
                Main.Game.RenderingManager?.BufferRenderer == null ||
                Main.Game.RenderingManager?.FinalRenderer == null ||
                BloomExtract == null ||
                BloomCombine == null ||
                RenderTarget_BrightAreas == null ||
                RenderTarget_Blurred == null)
            {
                return;
            }

            int blurRadius = 5;

            if (RenderTarget_BrightAreas.Width != Main.Game.Resolution.X ||
                RenderTarget_BrightAreas.Height != Main.Game.Resolution.Y)
            {
                RenderTarget_BrightAreas = new RenderTarget2D(Main.Game.GraphicsManager.GraphicsDevice, Main.Game.Resolution.X, Main.Game.Resolution.Y);
            }

            if (RenderTarget_Blurred.Width != Main.Game.Resolution.X ||
                RenderTarget_Blurred.Height != Main.Game.Resolution.Y)
            {
                RenderTarget_Blurred = new RenderTarget2D(Main.Game.GraphicsManager.GraphicsDevice, Main.Game.Resolution.X, Main.Game.Resolution.Y);
            }

            //Pass 1: draw BufferRenderer into RenderTarget_BrightAreas, using BloomExtract shader to extract only the brightest parts of the image
            Main.Game.GraphicsManager.GraphicsDevice.SetRenderTarget(RenderTarget_BrightAreas);
            Main.Game.GraphicsManager.GraphicsDevice.Clear(Color.Transparent);

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, null, null, null, BloomExtract);

            for (int i = 0; i < menu.Pictures.Count; i++)
            {
                Picture picture = menu.Pictures[i];
                if (picture.Region == null)
                {
                    continue;
                }

                BloomExtract.Parameters["render_target"].SetValue(picture.Texture);

                BloomExtract.Parameters["BloomThreshold"].SetValue(0.45f);
                BloomCombine.Parameters["BloomIntensity"].SetValue(picture.Opacity * 1.5f);

                spriteBatch.Draw(picture.Texture, picture.Region.ToRectangle, picture.Image, picture.DrawColor * picture.Opacity);
            }

            spriteBatch.End();

            //Pass 2: draw from RenderTarget_BrightAreas into RenderTarget_Blurred, using a shader to apply a horizontal gaussian blur filter
            Main.Game.GraphicsManager.GraphicsDevice.SetRenderTarget(RenderTarget_Blurred);
            Main.Game.GraphicsManager.GraphicsDevice.Clear(Color.Transparent);

            Apply_GaussianBlur(spriteBatch, blurRadius, RenderTarget_BrightAreas, new Region(0, 0, Main.Game.Resolution.X, Main.Game.Resolution.Y), false);

            //Pass 3: draw from RenderTarget_Blurred back into RenderTarget_BrightAreas, using a shader to apply a vertical gaussian blur filter
            Main.Game.GraphicsManager.GraphicsDevice.SetRenderTarget(RenderTarget_BrightAreas);

            Apply_GaussianBlur(spriteBatch, blurRadius, RenderTarget_Blurred, new Region(0, 0, Main.Game.Resolution.X, Main.Game.Resolution.Y), true);

            //Pass 4: draw RenderTarget_BrightAreas and BufferRenderer into FinalRenderer, using a shader that combines them to
            //produce the final bloomed result
            Main.Game.GraphicsManager.GraphicsDevice.SetRenderTarget(Main.Game.RenderingManager.FinalRenderer.RenderTarget);

            BloomCombine.Parameters["base_target"].SetValue(Main.Game.RenderingManager.BufferRenderer.RenderTarget);
            BloomCombine.Parameters["bloom_target"].SetValue(RenderTarget_BrightAreas);

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, null, null, null, BloomCombine);
            spriteBatch.Draw(RenderTarget_BrightAreas, new Rectangle(0, 0, Main.Game.Resolution.X, Main.Game.Resolution.Y), Color.White);
            spriteBatch.End();
        }

        public static void Apply_DynamicLighting(RenderTarget2D renderTarget)
        {
            if (Main.Game == null ||
                Main.Game.SpriteBatch == null ||
                Main.Game.GraphicsManager == null ||
                DynamicLighting == null ||
                DynamicLighting_LightMap == null ||
                DynamicLighting_Render == null ||
                Main.Game.RenderingManager == null ||
                Main.Game.RenderingManager.BufferRenderer == null ||
                RenderingManager.Lighting == null)
            {
                return;
            }

            Texture2D? black = Handler.GetTexture("Black");
            if (black == null)
            {
                return;
            }

            DynamicLighting.Parameters["light_radius"].SetValue(Handler.light_radius);
            DynamicLighting.Parameters["render_target_resolution"].SetValue(new Vector2(Main.Game.Resolution.X, Main.Game.Resolution.Y));
            DynamicLighting.Parameters["light_map_resolution"].SetValue(new Vector2(Handler.light_resolution.X, Handler.light_resolution.Y));
            DynamicLighting.Parameters["render_target"].SetValue(renderTarget);

            CreateLightMap(black);
            DynamicLighting.Parameters["light_map"].SetValue(DynamicLighting_LightMap);

            //Convert ambient lighting RGB
            float Lighting_R = RenderingManager.Lighting.DrawColor.R / 255f;
            float Lighting_G = RenderingManager.Lighting.DrawColor.G / 255f;
            float Lighting_B = RenderingManager.Lighting.DrawColor.B / 255f;
            float Lighting_A = RenderingManager.Lighting.DrawColor.A / 255f;
            Vector4 lighting = new(Lighting_R, Lighting_G, Lighting_B, Lighting_A);
            DynamicLighting.Parameters["ambient_light"].SetValue(lighting);

            GetLights();
            if (Handler.light_count > 0)
            {
                DynamicLighting.Parameters["light_count"].SetValue(Handler.light_count);
                DynamicLighting.Parameters["lights"].SetValue(Handler.lights.ToArray());
                DynamicLighting.Parameters["light_colors"].SetValue(Handler.light_colors.ToArray());
            }

            if (DynamicLighting_Render.Width != Main.Game.Resolution.X ||
                DynamicLighting_Render.Height != Main.Game.Resolution.Y)
            {
                DynamicLighting_Render = new RenderTarget2D(Main.Game.GraphicsManager.GraphicsDevice, Main.Game.Resolution.X, Main.Game.Resolution.Y);
            }

            Main.Game.GraphicsManager.GraphicsDevice.SetRenderTarget(DynamicLighting_Render);
            Main.Game.GraphicsManager.GraphicsDevice.Clear(Color.Transparent);

            //Apply shader to buffer texture
            Main.Game.SpriteBatch.Begin(SpriteSortMode.Immediate, BlendState.NonPremultiplied, null, null, null, DynamicLighting);
            Main.Game.SpriteBatch.Draw(renderTarget, new Rectangle(0, 0, renderTarget.Width, renderTarget.Height), Color.White);
            Main.Game.SpriteBatch.End();

            //Replace buffer texture with version that has lighting applied
            Main.Game.GraphicsManager.GraphicsDevice.SetRenderTarget(renderTarget);
            Main.Game.SpriteBatch.Begin(SpriteSortMode.Immediate, BlendState.NonPremultiplied);
            Main.Game.SpriteBatch.Draw(DynamicLighting_Render, new Rectangle(0, 0, DynamicLighting_Render.Width, DynamicLighting_Render.Height), Color.White);
            Main.Game.SpriteBatch.End();
        }

        private static void CreateLightMap(Texture2D black)
        {
            if (Main.Game == null ||
                DynamicLighting_LightMap == null ||
                Main.Game.GraphicsManager == null ||
                Main.Game.SpriteBatch == null)
            {
                return;
            }

            if (DynamicLighting_LightMap.Width != Handler.light_resolution.X ||
                DynamicLighting_LightMap.Height != Handler.light_resolution.Y)
            {
                DynamicLighting_LightMap = new RenderTarget2D(Main.Game.GraphicsManager.GraphicsDevice, Handler.light_resolution.X, Handler.light_resolution.Y);
            }

            Main.Game.GraphicsManager.GraphicsDevice.SetRenderTarget(DynamicLighting_LightMap);
            Main.Game.GraphicsManager.GraphicsDevice.Clear(Color.White);

            // Draw black on DynamicLighting_LightMap where light would be blocked
            Main.Game.SpriteBatch.Begin(SpriteSortMode.Immediate, BlendState.NonPremultiplied);

            Map? map = WorldUtil.GetMap();
            if (map != null)
            {
                Layer? bottom_tiles = map.GetLayer("BottomTiles");
                Layer? middle_tiles = map.GetLayer("MiddleTiles");

                if (bottom_tiles != null &&
                    middle_tiles != null)
                {
                    float min_x = 0 - Handler.light_radius;
                    float max_x = Main.Game.ScreenWidth + Handler.light_radius;
                    float min_y = 0 - Handler.light_radius;
                    float max_y = Main.Game.ScreenHeight + Handler.light_radius;

                    int bottom_count = bottom_tiles.Tiles.Count;
                    for (int i = 0; i < bottom_count; i++)
                    {
                        Tile bottom_tile = bottom_tiles.Tiles[i];
                        if (bottom_tile.Region == null ||
                            bottom_tile.Location == null)
                        {
                            continue;
                        }

                        if (bottom_tile.Region.X < min_x || bottom_tile.Region.X > max_x ||
                            bottom_tile.Region.Y < min_y || bottom_tile.Region.Y > max_y)
                        {
                            continue;
                        }

                        Rectangle region_offset = new((int)(bottom_tile.Region.X + Handler.light_radius), (int)(bottom_tile.Region.Y + Handler.light_radius),
                            (int)bottom_tile.Region.Width, (int)bottom_tile.Region.Height);

                        if (bottom_tile.BlocksMovement)
                        {
                            Main.Game.SpriteBatch.Draw(black, region_offset, Color.White);
                        }
                        else
                        {
                            Tile? middle_tile = middle_tiles.GetTile(bottom_tile.Location.ToVector2);
                            if (middle_tile?.Region != null)
                            {
                                if (middle_tile.BlocksMovement &&
                                    middle_tile.BlocksSight)
                                {
                                    Main.Game.SpriteBatch.Draw(black, region_offset, Color.White);
                                }
                            }
                        }
                    }
                }
            }

            Main.Game.SpriteBatch.End();
        }

        private static void GetLights()
        {
            if (Main.Game == null)
            {
                return;
            }

            Handler.light_count = 0;
            Handler.lights.Clear();
            Handler.light_colors.Clear();

            for (int l = 0; l < Handler.dynamic_lights.Count; l++)
            {
                Tile dynamic_light = Handler.dynamic_lights[l];

                if (!string.IsNullOrEmpty(dynamic_light.Name) &&
                    !string.IsNullOrEmpty(dynamic_light.Type) &&
                    dynamic_light.Type.Contains("Police") &&
                    TimeManager.Now != null)
                {
                    if (dynamic_light.Name == "Red")
                    {
                        if (TimeManager.Now.Seconds <= 1 ||
                            (TimeManager.Now.Seconds >= 9 && TimeManager.Now.Seconds <= 11) ||
                            (TimeManager.Now.Seconds >= 19 && TimeManager.Now.Seconds <= 21) ||
                            (TimeManager.Now.Seconds >= 29 && TimeManager.Now.Seconds <= 31) ||
                            (TimeManager.Now.Seconds >= 39 && TimeManager.Now.Seconds <= 41) ||
                            (TimeManager.Now.Seconds >= 49 && TimeManager.Now.Seconds <= 51) ||
                            TimeManager.Now.Seconds >= 59)
                        {
                            dynamic_light.IsLightSource = true;
                        }
                        else
                        {
                            dynamic_light.IsLightSource = false;
                        }
                    }
                    else if (dynamic_light.Name == "Blue")
                    {
                        if ((TimeManager.Now.Seconds >= 4 && TimeManager.Now.Seconds <= 6) ||
                            (TimeManager.Now.Seconds >= 14 && TimeManager.Now.Seconds <= 16) ||
                            (TimeManager.Now.Seconds >= 24 && TimeManager.Now.Seconds <= 26) ||
                            (TimeManager.Now.Seconds >= 34 && TimeManager.Now.Seconds <= 36) ||
                            (TimeManager.Now.Seconds >= 44 && TimeManager.Now.Seconds <= 46) ||
                            (TimeManager.Now.Seconds >= 54 && TimeManager.Now.Seconds <= 56))
                        {
                            dynamic_light.IsLightSource = true;
                        }
                        else
                        {
                            dynamic_light.IsLightSource = false;
                        }
                    }
                }

                if (dynamic_light.Region == null ||
                    !dynamic_light.IsLightSource)
                {
                    continue;
                }

                float light_width = Handler.light_tile_distance * Main.Game.TileSize.X;
                float light_height = Handler.light_tile_distance * Main.Game.TileSize.Y;

                float min_x = 0 - light_width;
                float max_x = Main.Game.ScreenWidth + light_width;
                float min_y = 0 - light_height;
                float max_y = Main.Game.ScreenHeight + light_height;

                if (dynamic_light.Region.X < min_x || dynamic_light.Region.X > max_x ||
                    dynamic_light.Region.Y < min_y || dynamic_light.Region.Y > max_y)
                {
                    continue;
                }

                Handler.light_count++;

                float half_width = Main.Game.TileSize_X / 2;
                float half_height = Main.Game.TileSize_Y / 2;

                Vector2 region_center_point = new(dynamic_light.Region.X + half_width, dynamic_light.Region.Y + half_height);
                Handler.lights.Add(region_center_point);

                float r = dynamic_light.LightColor.R / 255f;
                float g = dynamic_light.LightColor.G / 255f;
                float b = dynamic_light.LightColor.B / 255f;
                float a = dynamic_light.LightColor.A / 255f;
                Handler.light_colors.Add(new(r, g, b, a));
            }
        }
    }
}
