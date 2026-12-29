using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using OP_Engine.Scenes;
using OP_Engine.Sounds;
using OP_Engine.Characters;
using OP_Engine.Inputs;
using OP_Engine.Tiles;
using OP_Engine.Menus;
using OP_Engine.Utility;
using OP_Engine.Jobs;
using OP_Engine.Controls;
using OP_Engine.Time;
using OP_Engine.Inventories;
using OP_Engine.Rendering;
using OP_Engine.Enums;
using Despicaville.Util;
using Despicaville.SubTasks;

namespace Despicaville.Scenes
{
    public class Gameplay : Scene
    {
        #region Variables



        #endregion

        #region Constructor

        public Gameplay(ContentManager content)
        {
            ID = Handler.GetID();
            Name = "Gameplay";
            Load(content);
        }

        #endregion

        #region Methods

        public override void Update(Game? gameRef, ContentManager? content)
        {
            if (Visible)
            {
                if (SoundManager.NeedMusic)
                {
                    if (TimeManager.Now?.Hours >= 5 && TimeManager.Now.Hours <= 21)
                    {
                        AssetManager.PlayMusic_Random("Day", false);
                    }
                    else
                    {
                        AssetManager.PlayMusic_Random("Night", false);
                    }
                }

                if (TimeManager.Paused ||
                    Handler.Player == null)
                {
                    return;
                }

                if (Handler.Player.Dead)
                {
                    return;
                }

                if (Handler.WorldMap_Visible)
                {
                    WorldUtil.UpdateWorldMap();
                }

                if (!Handler.Player.Moving &&
                    !Handler.Player.Unconscious &&
                    !Handler.Player.Laying)
                {
                    UpdatePlayerControls();
                }

                UpdatePlayer();
            }
        }

        public override void DrawWorld(SpriteBatch spriteBatch, Point resolution, Color color)
        {
            if (Main.Game == null)
            {
                return;
            }

            if (Visible &&
                World != null)
            {
                if (World.Visible)
                {
                    Army? characters = CharacterManager.GetArmy("Characters");

                    List<Tile> trees = [];

                    Map map = World.Maps[0];

                    Layer? bottom_tiles = map.GetLayer("BottomTiles");
                    Layer? room_tiles = map.GetLayer("RoomTiles");
                    
                    if (bottom_tiles != null)
                    {
                        int bottom_count = bottom_tiles.Tiles.Count;
                        for (int i = 0; i < bottom_count; i++)
                        {
                            Tile bottom_tile = bottom_tiles.Tiles[i];

                            bottom_tile.Update(resolution);
                            if (!bottom_tile.InView)
                            {
                                continue;
                            }

                            bottom_tile.Draw(spriteBatch, resolution, color);

                            if (Main.Game.Debugging)
                            {
                                if (room_tiles != null &&
                                    bottom_tile.Location != null)
                                {
                                    Vector2 location = bottom_tile.Location.ToVector2;

                                    Tile? room_tile = room_tiles.GetTile(location);
                                    if (room_tile != null)
                                    {
                                        if (room_tile.Texture != null)
                                        {
                                            room_tile.Update(resolution);
                                            if (room_tile.InView)
                                            {
                                                room_tile.Draw(spriteBatch, resolution, color);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }

                    Layer? effect_tiles = map.GetLayer("EffectTiles");
                    if (effect_tiles != null)
                    {
                        for (int i = 0; i < effect_tiles.Tiles.Count; i++)
                        {
                            Tile effect_tile = effect_tiles.Tiles[i];
                            if (effect_tile.Location?.Z == 0)
                            {
                                if (effect_tile.Visible)
                                {
                                    if (effect_tile.Texture != null)
                                    {
                                        effect_tile.Update(resolution);

                                        if (effect_tile.InView)
                                        {
                                            if (effect_tile.Animated)
                                            {
                                                WorldUtil.Animate_Effect(spriteBatch, effect_tile);
                                            }
                                            else
                                            {
                                                effect_tile.Draw(spriteBatch, resolution, color);
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    effect_tiles.Tiles.Remove(effect_tile);
                                    i--;
                                }
                            }
                        }
                    }

                    int middle_count = Handler.MiddleFurniture.Count;
                    for (int i = 0; i < middle_count; i++)
                    {
                        Tile middle_tile = Handler.MiddleFurniture[i];

                        middle_tile.Update(resolution);
                        if (!middle_tile.InView)
                        {
                            continue;
                        }

                        if (middle_tile.Name != null)
                        {
                            if (middle_tile.Name.Contains("Tree"))
                            {
                                trees.Add(middle_tile);
                            }
                            else
                            {
                                middle_tile.Draw(spriteBatch, resolution, color);
                            }
                        }
                    }

                    int top_count = Handler.TopFurniture.Count;
                    for (int i = 0; i < top_count; i++)
                    {
                        Tile top_tile = Handler.TopFurniture[i];

                        top_tile.Update(resolution);
                        if (!top_tile.InView)
                        {
                            continue;
                        }

                        top_tile.Draw(spriteBatch, resolution, color);
                    }

                    if (characters != null)
                    {
                        for (float i = -(Main.Game.TileSize.X * 3); i < resolution.Y + (Main.Game.TileSize.X * 3); i += 0.5f)
                        {
                            int squadCount = characters.Squads.Count;
                            for (int s = 0; s < squadCount; s++)
                            {
                                Squad squad = characters.Squads[s];

                                int charCount = squad.Characters.Count;
                                for (int c = 0; c < charCount; c++)
                                {
                                    Character character = squad.Characters[c];
                                    if (character.Region != null &&
                                        character.Location != null &&
                                        Handler.Player?.Location != null &&
                                        character.Region.Y == i)
                                    {
                                        if (character.Type == "Player" ||
                                            character.InSight)
                                        {
                                            if (character.Unconscious ||
                                                character.Laying ||
                                                character.Dead)
                                            {
                                                Texture2D? body_texture = Handler.GetTexture("Down_" + character.Texture?.Name);
                                                if (body_texture != null)
                                                {
                                                    Rectangle image = new();

                                                    if (character.Direction == Direction.North)
                                                    {
                                                        image = new Rectangle(0, 0, 128, 128);
                                                    }
                                                    else if (character.Direction == Direction.East)
                                                    {
                                                        image = new Rectangle(128, 0, 128, 128);
                                                    }
                                                    else if (character.Direction == Direction.South)
                                                    {
                                                        image = new Rectangle(256, 0, 128, 128);
                                                    }
                                                    else if (character.Direction == Direction.West)
                                                    {
                                                        image = new Rectangle(384, 0, 128, 128);
                                                    }

                                                    Rectangle region = character.Region.ToRectangle;

                                                    spriteBatch.Draw(body_texture, region, image, Color.White);

                                                    foreach (Item item in character.Inventory.Items)
                                                    {
                                                        Texture2D? texture = Handler.GetTexture(item.Type + "_Down");
                                                        if (texture != null)
                                                        {
                                                            spriteBatch.Draw(texture, region, image, item.DrawColor);
                                                        }
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                Property? damage = character.GetStatusEffect("Damage");
                                                if (damage != null)
                                                {
                                                    CombatUtil.DrawDamage(spriteBatch, character, resolution, color);
                                                }
                                                else
                                                {
                                                    character.Draw(spriteBatch, resolution, color);

                                                    JobTask? task = character.Job.CurrentTask;
                                                    if (task != null)
                                                    {
                                                        task.TaskBar?.Draw(spriteBatch);
                                                        
                                                        if (task.SubTasks.Count > 0)
                                                        {
                                                            JobTask subTask = task.SubTasks[0];
                                                            subTask.TaskBar?.Draw(spriteBatch);
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        else if (WorldUtil.InRange(character.Location, Handler.Player.Location, Handler.HearingDistance) &&
                                                 character.Moving)
                                        {
                                            Rectangle region = character.Region.ToRectangle;
                                            spriteBatch.Draw(character.Texture, region, character.Image, Color.Black * 0.25f);

                                            foreach (Item item in character.Inventory.Items)
                                            {
                                                if (item.Visible &&
                                                    item.Texture != null)
                                                {
                                                    spriteBatch.Draw(item.Texture, region, character.Image, Color.Black * 0.25f);
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }

                    Layer? vehicle_tiles = map.GetLayer("VehicleTiles");
                    if (vehicle_tiles != null)
                    {
                        for (int i = 0; i < vehicle_tiles.Tiles.Count; i++)
                        {
                            Tile vehicle = vehicle_tiles.Tiles[i];

                            vehicle.Update(resolution);
                            if (!vehicle.InView)
                            {
                                continue;
                            }

                            vehicle.Draw(spriteBatch, resolution, color);
                        }
                    }

                    int trees_count = trees.Count;
                    for (int i = 0; i < trees_count; i++)
                    {
                        Tile tile = trees[i];

                        tile.Update(resolution);
                        if (!tile.InView)
                        {
                            continue;
                        }

                        tile.Draw(spriteBatch, resolution, color);
                    }

                    if (effect_tiles != null)
                    {
                        for (int i = 0; i < effect_tiles.Tiles.Count; i++)
                        {
                            Tile effect_tile = effect_tiles.Tiles[i];
                            if (effect_tile.Location?.Z == 1)
                            {
                                if (effect_tile.Visible)
                                {
                                    if (effect_tile.Texture != null)
                                    {
                                        effect_tile.Update(resolution);

                                        if (effect_tile.InView)
                                        {
                                            if (effect_tile.Animated)
                                            {
                                                WorldUtil.Animate_Effect(spriteBatch, effect_tile);
                                            }
                                            else
                                            {
                                                effect_tile.Draw(spriteBatch, resolution, color);
                                            }
                                        }
                                    }
                                }
                                else
                                {
                                    effect_tiles.Tiles.Remove(effect_tile);
                                    i--;
                                }
                            }
                        }
                    }
                }
            }
        }

        public override void DrawWorld(SpriteBatch spriteBatch, Point resolution)
        {
            if (Main.Game == null)
            {
                return;
            }

            if (Visible &&
                World != null)
            {
                Map? map = WorldUtil.GetMap();
                if (map == null)
                {
                    return;
                }

                if (!Main.Game.Debugging)
                {
                    Layer? roof_tiles = map.GetLayer("RoofTiles");
                    if (roof_tiles == null)
                    {
                        return;
                    }

                    int roof_count = roof_tiles.Tiles.Count;
                    for (int i = 0; i < roof_count; i++)
                    {
                        Tile tile = roof_tiles.Tiles[i];

                        tile.Update(resolution);
                        if (!tile.InView)
                        {
                            continue;
                        }

                        if (!tile.InSight &&
                            RenderingManager.Lighting != null)
                        {
                            tile.Draw(spriteBatch, resolution, RenderingManager.Lighting.DrawColor);
                        }
                    }
                }
                else
                {
                    Layer? pathing_tiles = map.GetLayer("PathingTiles");
                    if (pathing_tiles == null)
                    {
                        return;
                    }

                    int pathing_count = pathing_tiles.Tiles.Count;
                    for (int i = 0; i < pathing_count; i++)
                    {
                        Tile tile = pathing_tiles.Tiles[i];

                        tile.Update(resolution);
                        if (!tile.InView)
                        {
                            continue;
                        }

                        tile.Draw(spriteBatch, resolution, Color.White);
                    }
                }

                if (Handler.Player != null &&
                    Handler.VisibleTiles.TryGetValue(Handler.Player.ID, out List<Tile>? visible))
                {
                    foreach (Tile tile in visible)
                    {
                        tile.Draw(spriteBatch, resolution);
                    }
                }

                if (Handler.WorldMap_Visible)
                {
                    foreach (Map worldTile in WorldGen.Worldmap)
                    {
                        worldTile.Draw(spriteBatch, resolution, Color.White);
                    }

                    if (Handler.Player != null)
                    {
                        CharacterUtil.UpdateGear(Handler.Player);
                        Handler.Player.Draw(spriteBatch, resolution, Color.White);
                    }
                }
            }
        }

        private void UpdatePlayerControls()
        {
            if (Main.Game == null ||
                World == null ||
                Handler.Player == null ||
                TimeManager.Now == null ||
                InputManager.Mouse == null)
            {
                return;
            }

            bool mouse_in_view = false;
            bool turning = false;

            Menu? ui = MenuManager.GetMenu("UI");
            Picture? world_view = ui?.GetPicture("view_panel");
            if (world_view?.Region != null &&
                InputManager.MouseWithin(world_view.Region.ToRectangle))
            {
                mouse_in_view = true;
            }

            if (Handler.Player.Job.Tasks.Count == 0)
            {
                #region Run

                if (InputManager.KeyDown("Run"))
                {
                    if (!Handler.Player.Running &&
                        !Handler.Pull)
                    {
                        Handler.Player.Running = true;

                        Label? label = ui?.GetLabel("Running");
                        if (label != null)
                        {
                            label.Opacity = 1;
                            label.TextColor = Color.Red;
                        }
                    }
                }
                else
                {
                    if (Handler.Player.Running)
                    {
                        Handler.Player.Running = false;

                        Label? label = ui?.GetLabel("Running");
                        if (label != null)
                        {
                            label.Opacity = 0.6f;
                            label.TextColor = Color.White;
                        }
                    }
                }

                #endregion

                #region Pull

                if (!Handler.Combat)
                {
                    if (InputManager.Mouse_RB_Held)
                    {
                        if (!Handler.Pull &&
                            Handler.Player.Location != null &&
                            InventoryUtil.HasEmptyHand(Handler.Player))
                        {
                            Handler.ResetPull();

                            Location location = new();
                            if (Handler.Player.Direction == Direction.North)
                            {
                                location = new Location(Handler.Player.Location.X, Handler.Player.Location.Y - 1, 0);
                            }
                            else if (Handler.Player.Direction == Direction.East)
                            {
                                location = new Location(Handler.Player.Location.X + 1, Handler.Player.Location.Y, 0);
                            }
                            else if (Handler.Player.Direction == Direction.South)
                            {
                                location = new Location(Handler.Player.Location.X, Handler.Player.Location.Y + 1, 0);
                            }
                            else if (Handler.Player.Direction == Direction.West)
                            {
                                location = new Location(Handler.Player.Location.X - 1, Handler.Player.Location.Y, 0);
                            }

                            Army? army = CharacterManager.GetArmy("Characters");
                            Squad? citizens = army?.GetSquad("Citizens");
                            if (citizens != null)
                            {
                                Character? character = WorldUtil.GetCharacter(citizens.Characters, location, false);
                                if (character != null)
                                {
                                    Map map = World.Maps[0];
                                    Layer? bottom_tiles = map.GetLayer("BottomTiles");
                                    Tile? tile = bottom_tiles?.GetTile(location.ToVector2);
                                    if (tile?.Region != null)
                                    {
                                        character.Region = new Region(tile.Region.X, tile.Region.Y, tile.Region.Width, tile.Region.Height);
                                        CharacterUtil.UpdateGear(character);
                                    }

                                    Handler.Pull = true;
                                    Handler.Pull_ID = character.ID;
                                    Handler.Pull_Character = character;

                                    Tasker.AbortTask(character);
                                    character.Moved = 0;
                                    character.Moving = false;

                                    Label? label = ui?.GetLabel("Pulling");
                                    if (label != null)
                                    {
                                        label.Opacity = 1;
                                        label.TextColor = Color.Red;
                                    }
                                }
                            }

                            if (!Handler.Pull)
                            {
                                Tile? middle_tile = WorldUtil.GetFurniture_Movable(Handler.MiddleFurniture, location);
                                if (middle_tile != null)
                                {
                                    Handler.Pull = true;
                                    Handler.Pull_ID = middle_tile.ID;
                                    Handler.Pull_Tile = middle_tile;

                                    Label? label = ui?.GetLabel("Pulling");
                                    if (label != null)
                                    {
                                        label.Opacity = 1;
                                        label.TextColor = Color.Red;
                                    }
                                }
                            }

                            if (Handler.Pull &&
                                Handler.Player.Running)
                            {
                                Handler.Player.Running = false;

                                Label? label = ui?.GetLabel("Running");
                                if (label != null)
                                {
                                    label.Opacity = 0.6f;
                                    label.TextColor = Color.White;
                                }
                            }
                        }
                    }
                    else if (Handler.Pull)
                    {
                        Handler.ResetPull();
                    }
                }
                else if (Handler.Pull &&
                         !Handler.Player.Moving)
                {
                    Handler.ResetPull();
                }

                #endregion

                #region Crouch

                if (InputManager.KeyDown("Crouch"))
                {
                    if (!Handler.Player.Crouching)
                    {
                        Handler.Player.Crouching = true;

                        Label? label = ui?.GetLabel("Crouching");
                        if (label != null)
                        {
                            label.Opacity = 1;
                            label.TextColor = Color.Red;
                        }
                    }
                }
                else
                {
                    if (Handler.Player.Crouching)
                    {
                        Handler.Player.Crouching = false;

                        Label? label = ui?.GetLabel("Crouching");
                        if (label != null)
                        {
                            label.Opacity = 0.6f;
                            label.TextColor = Color.White;
                        }
                    }
                }

                #endregion

                #region Move

                if (Handler.Player.Location != null)
                {
                    if (Handler.InVehicle)
                    {
                        #region In Car

                        Tile? vehicle = WorldUtil.GetVehicle(Handler.Player.Location);
                        if (vehicle != null)
                        {
                            if (InputManager.KeyDown("Up"))
                            {
                                Handler.Player.Job.Tasks.Add(new Drive
                                {
                                    Name = "Drive",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.North
                                });
                            }
                            else if (InputManager.KeyDown("Right"))
                            {
                                Handler.Player.Job.Tasks.Add(new Drive
                                {
                                    Name = "Drive",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.East
                                });
                            }
                            else if (InputManager.KeyDown("Down"))
                            {
                                Handler.Player.Job.Tasks.Add(new Drive
                                {
                                    Name = "Drive",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.South
                                });
                            }
                            else if (InputManager.KeyDown("Left"))
                            {
                                Handler.Player.Job.Tasks.Add(new Drive
                                {
                                    Name = "Drive",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.West
                                });
                            }
                        }

                        #endregion
                    }
                    else
                    {
                        #region On Foot

                        if (InputManager.KeyDown("Up"))
                        {
                            if (Handler.Player.Running)
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Run",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.North
                                });
                            }
                            else if (Handler.Player.Crouching)
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Sneak",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.North
                                });
                            }
                            else
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Walk",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.North
                                });
                            }
                        }
                        else if (InputManager.KeyDown("Right"))
                        {
                            if (Handler.Player.Running)
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Run",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.East
                                });
                            }
                            else if (Handler.Player.Crouching)
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Sneak",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.East
                                });
                            }
                            else
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Walk",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.East
                                });
                            }
                        }
                        else if (InputManager.KeyDown("Down"))
                        {
                            if (Handler.Player.Running)
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Run",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.South
                                });
                            }
                            else if (Handler.Player.Crouching)
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Sneak",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.South
                                });
                            }
                            else
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Walk",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.South
                                });
                            }
                        }
                        else if (InputManager.KeyDown("Left"))
                        {
                            if (Handler.Player.Running)
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Run",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.West
                                });
                            }
                            else if (Handler.Player.Crouching)
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Sneak",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.West
                                });
                            }
                            else
                            {
                                Handler.Player.Job.Tasks.Add(new Move
                                {
                                    Name = "Walk",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    Direction = Direction.West
                                });
                            }
                        }

                        #endregion
                    }
                }

                #endregion

                if (mouse_in_view)
                {
                    if (InputManager.Mouse.LB_Pressed)
                    {
                        #region Turn

                        if (Handler.Player.Region != null)
                        {
                            Direction direction = Direction.Nowhere;

                            int x_diff = (int)Math.Abs(InputManager.Mouse.X - (Handler.Player.Region.X + (Handler.Player.Region.Width / 2)));
                            int y_diff = (int)Math.Abs(InputManager.Mouse.Y - (Handler.Player.Region.Y + (Handler.Player.Region.Height / 2)));

                            if (x_diff > y_diff)
                            {
                                if (InputManager.Mouse.X <= Handler.Player.Region.X + (Handler.Player.Region.Width / 2))
                                {
                                    if (Handler.Player.Direction != Direction.West)
                                    {
                                        direction = Direction.West;
                                    }
                                }
                                else if (InputManager.Mouse.X > Handler.Player.Region.X + (Handler.Player.Region.Width / 2))
                                {
                                    if (Handler.Player.Direction != Direction.East)
                                    {
                                        direction = Direction.East;
                                    }
                                }
                            }
                            else
                            {
                                if (InputManager.Mouse.Y <= Handler.Player.Region.Y + (Handler.Player.Region.Height / 2))
                                {
                                    if (Handler.Player.Direction != Direction.North)
                                    {
                                        direction = Direction.North;
                                    }
                                }
                                else if (InputManager.Mouse.Y > Handler.Player.Region.Y + (Handler.Player.Region.Height / 2))
                                {
                                    if (Handler.Player.Direction != Direction.South)
                                    {
                                        direction = Direction.South;
                                    }
                                }
                            }

                            if (direction != Direction.Nowhere)
                            {
                                Handler.Player.Job.Tasks.Add(new Turn
                                {
                                    Name = "Turn",
                                    Owner_Character = Handler.Player,
                                    StartTime = new TimeHandler(TimeManager.Now),
                                    EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromMilliseconds(CharacterUtil.GetTurnTime(Handler.Player))),
                                    Direction = direction
                                });

                                turning = true;
                            }
                        }

                        #endregion
                    }
                }

                if (InputManager.Mouse.LB_Pressed)
                {
                    if (!turning)
                    {
                        if (Handler.Combat)
                        {
                            #region Attack

                            Location location = new();

                            if (CombatUtil.CanAttack_Ranged(Handler.Player))
                            {
                                List<Tile> visible = Handler.VisibleTiles[Handler.Player.ID];

                                int count = visible.Count;
                                for (int i = 0; i < count; i++)
                                {
                                    Tile tile = visible[i];
                                    if (tile.Visible &&
                                        tile.Location != null &&
                                        tile.Region != null &&
                                        InputManager.MouseWithin(tile.Region.ToRectangle))
                                    {
                                        location = new Location(tile.Location.X, tile.Location.Y, 1);
                                        break;
                                    }
                                }
                            }
                            else if (Handler.Player.Location != null)
                            {
                                if (Handler.Player.Direction == Direction.North)
                                {
                                    location = new Location(Handler.Player.Location.X, Handler.Player.Location.Y - 1, 1);
                                }
                                else if (Handler.Player.Direction == Direction.East)
                                {
                                    location = new Location(Handler.Player.Location.X + 1, Handler.Player.Location.Y, 1);
                                }
                                else if (Handler.Player.Direction == Direction.South)
                                {
                                    location = new Location(Handler.Player.Location.X, Handler.Player.Location.Y + 1, 1);
                                }
                                else if (Handler.Player.Direction == Direction.West)
                                {
                                    location = new Location(Handler.Player.Location.X - 1, Handler.Player.Location.Y, 1);
                                }
                            }

                            Dictionary<string, string> AttackingWith = CombatUtil.AttackChoice(Handler.Player);
                            string action = AttackingWith.ElementAt(0).Value;

                            int attackTime = CombatUtil.AttackTime(Handler.Player, action);
                            Handler.Player.Job.Tasks.Add(new Attack
                            {
                                Name = "Attack",
                                Owner_Character = Handler.Player,
                                Location = location,
                                Direction = Handler.Player.Direction,
                                StartTime = new TimeHandler(TimeManager.Now),
                                EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromMilliseconds(attackTime)),
                                TaskBar = CharacterUtil.GenTaskbar(Handler.Player, attackTime)
                            });

                            #endregion
                        }
                        else
                        {
                            #region Interact

                            Location? location = null;
                            Character? target = null;
                            List<Tile> visible = Handler.VisibleTiles[Handler.Player.ID];

                            int count = visible.Count;
                            for (int i = 0; i < count; i++)
                            {
                                Tile tile = visible[i];
                                if (tile.Visible &&
                                    tile.Location != null &&
                                    tile.Region != null &&
                                    InputManager.MouseWithin(tile.Region.ToRectangle))
                                {
                                    target = WorldUtil.GetCharacter(tile.Location, false);
                                    if (target == null)
                                    {
                                        location = tile.Location;
                                    }

                                    break;
                                }
                            }

                            if (target != null)
                            {
                                WorldUtil.GenDescription(target);
                            }
                            else if (location != null)
                            {
                                Tile? interaction_tile = null;

                                Map map = World.Maps[0];

                                Tile? vehicle = WorldUtil.GetVehicle(location);
                                if (vehicle != null)
                                {
                                    interaction_tile = vehicle;
                                }

                                Layer? top_tiles = map.GetLayer("TopTiles");
                                Tile? top_tile = top_tiles?.GetTile(location.ToVector2);
                                if (top_tile?.Texture != null)
                                {
                                    interaction_tile = top_tile;
                                }

                                if (interaction_tile == null)
                                {
                                    Tile? middle_tile = WorldUtil.GetFurniture(Handler.MiddleFurniture, new Location(location.X, location.Y, 0));
                                    if (middle_tile?.Texture != null)
                                    {
                                        interaction_tile = middle_tile;
                                    }
                                }

                                if (interaction_tile == null)
                                {
                                    Layer? bottom_tiles = map.GetLayer("BottomTiles");
                                    Tile? bottom_tile = bottom_tiles?.GetTile(location.ToVector2);
                                    if (bottom_tile != null)
                                    {
                                        interaction_tile = bottom_tile;
                                    }
                                }

                                if (interaction_tile != null)
                                {
                                    if (Handler.Player.Location != null &&
                                        WorldUtil.NextTo(location, Handler.Player.Location))
                                    {
                                        Tasker.Interact(interaction_tile);
                                    }
                                    else
                                    {
                                        WorldUtil.GenDescription(interaction_tile);
                                    }
                                }
                            }

                            #endregion
                        }
                    }
                }
                else if (InputManager.Mouse.RB_Pressed)
                {
                    if (Handler.Combat)
                    {
                        Character? target = CombatUtil.GetRangedTarget();

                        if (Handler.Player.Location != null)
                        {
                            if (target?.Location != null &&
                                !WorldUtil.NextTo(target.Location, Handler.Player.Location))
                            {
                                #region Aimed Attack

                                Handler.Interaction_Character = target;
                                MenuManager.GetMenu("Combat")?.Open();

                                #endregion
                            }
                            else
                            {
                                #region Push

                                Location? location = null;

                                if (Handler.Player.Direction == Direction.North)
                                {
                                    location = new Location(Handler.Player.Location.X, Handler.Player.Location.Y - 1, 1);
                                }
                                else if (Handler.Player.Direction == Direction.East)
                                {
                                    location = new Location(Handler.Player.Location.X + 1, Handler.Player.Location.Y, 1);
                                }
                                else if (Handler.Player.Direction == Direction.South)
                                {
                                    location = new Location(Handler.Player.Location.X, Handler.Player.Location.Y + 1, 1);
                                }
                                else if (Handler.Player.Direction == Direction.West)
                                {
                                    location = new Location(Handler.Player.Location.X - 1, Handler.Player.Location.Y, 1);
                                }

                                if (location != null)
                                {
                                    Handler.Player.Job.Tasks.Add(new Push
                                    {
                                        Name = "Push",
                                        Owner_Character = Handler.Player,
                                        StartTime = new TimeHandler(TimeManager.Now),
                                        Location = location,
                                        Direction = Handler.Player.Direction
                                    });
                                }

                                #endregion
                            }
                        }
                    }
                    else if (Handler.InVehicle)
                    {
                        #region Vehicle Special

                        if (Handler.Player.Location != null)
                        {
                            Tile? vehicle = WorldUtil.GetVehicle(Handler.Player.Location);
                            if (vehicle?.Region != null)
                            {
                                if (!string.IsNullOrEmpty(vehicle.Name))
                                {
                                    if (vehicle.Name.Contains("Police"))
                                    {
                                        if (!vehicle.IsLightSource)
                                        {
                                            GameUtil.PoliceLights_TurnOn(vehicle);
                                        }
                                        else
                                        {
                                            GameUtil.PoliceLights_TurnOff(vehicle);
                                        }
                                    }
                                }
                            }
                        }

                        #endregion
                    }
                }

                #region Wait

                if (TimeManager.Now != null &&
                    InputManager.KeyDown("Wait"))
                {
                    long time = Handler.ActionRate;

                    if (Handler.Player.Running)
                    {
                        time = Handler.ActionRate * 5;
                    }
                    else if (Handler.Player.Crouching)
                    {
                        time = Handler.ActionRate / 5;
                    }

                    Handler.Player.Job.Tasks.Add(new Wait
                    {
                        Name = "Wait",
                        Owner_Character = Handler.Player,
                        StartTime = new TimeHandler(TimeManager.Now),
                        EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromMilliseconds(time))
                    });

                    TimeTracker.Tick(time);
                }

                #endregion

                #region Combat

                if (InputManager.KeyPressed("Combat"))
                {
                    InputManager.Keyboard?.Flush();
                    Handler.Combat = !Handler.Combat;

                    Label? label = ui?.GetLabel("Combat");
                    if (label != null)
                    {
                        if (Handler.Combat)
                        {
                            label.Opacity = 1;
                            label.TextColor = Color.Red;
                        }
                        else
                        {
                            label.Opacity = 0.6f;
                            label.TextColor = Color.White;
                        }
                    }
                }

                #endregion

                #region MainMenu

                if (InputManager.KeyPressed("Cancel"))
                {
                    InputManager.Keyboard?.Flush();
                    MenuManager.GetMenu("Main")?.Open();
                }

                #endregion

                #region Inventory

                if (InputManager.KeyPressed("Inventory"))
                {
                    InputManager.Keyboard?.Flush();

                    Handler.Trading = false;
                    Handler.Trading_InventoryID.Clear();

                    MenuManager.GetMenu("Inventory")?.Open();
                }

                #endregion

                #region Map

                if (InputManager.KeyPressed("Map"))
                {
                    Handler.WorldMap_Visible = !Handler.WorldMap_Visible;
                }

                #endregion

                #region Debug

                if (InputManager.KeyPressed("Debug"))
                {
                    InputManager.Keyboard?.Flush();
                    Main.Game.Debugging = !Main.Game.Debugging;
                }

                #endregion
            }
        }

        private void UpdatePlayer()
        {
            if (World == null ||
                Handler.Player == null ||
                TimeManager.Now == null)
            {
                return;
            }

            if (Handler.Player.Stats.Blood <= 0)
            {
                Handler.Player.Dead = true;
                //Game Over
            }

            if (!Handler.Player.Dead)
            {
                if (Handler.Player.Unconscious)
                {
                    TimeTracker.Tick(Handler.ActionRate * 5);
                    CharacterUtil.Sleep(Handler.Player);
                }
                else if (Handler.Player.Laying)
                {
                    TimeTracker.Tick(Handler.ActionRate * 5);
                    CharacterUtil.Rest(Handler.Player);
                }
                else
                {
                    JobTask? task = Handler.Player.Job.CurrentTask;
                    if (task != null)
                    {
                        if (task.Name == "Sneak" ||
                            task.Name == "Walk" ||
                            task.Name == "Run" ||
                            task.Name == "Drive" ||
                            task.Name == "Push")
                        {
                            Handler.Player.Job.Update(TimeManager.Now);
                        }
                        else
                        {
                            if (task.EndTime != null &&
                                !task.Completed)
                            {
                                long milliseconds = task.EndTime.TotalMilliseconds - TimeManager.Now.TotalMilliseconds;

                                if (task.Name == "Attack")
                                {
                                    if (milliseconds > 60000)
                                    {
                                        //1m
                                        TimeTracker.Tick(60000);
                                    }
                                    else if (milliseconds > 10000)
                                    {
                                        //10s
                                        TimeTracker.Tick(10000);
                                    }
                                    else if (milliseconds > 1000)
                                    {
                                        //1s
                                        TimeTracker.Tick(1000);
                                    }
                                    else if (milliseconds > 100)
                                    {
                                        //100ms
                                        TimeTracker.Tick(100);
                                    }
                                    else if (milliseconds > 10)
                                    {
                                        //10ms
                                        TimeTracker.Tick(10);
                                    }
                                    else if (milliseconds > 0)
                                    {
                                        //1ms
                                        TimeTracker.Tick(milliseconds);
                                    }
                                }
                                else
                                {
                                    if (milliseconds >= 60000)
                                    {
                                        //1m
                                        TimeTracker.Tick(60000);
                                    }
                                    else if (milliseconds >= 10000)
                                    {
                                        //10s
                                        TimeTracker.Tick(10000);
                                    }
                                    else if (milliseconds >= 1000)
                                    {
                                        //1s
                                        TimeTracker.Tick(1000);
                                    }
                                    else if (milliseconds >= 100)
                                    {
                                        //100ms
                                        TimeTracker.Tick(100);
                                    }
                                    else if (milliseconds >= 10)
                                    {
                                        //10ms
                                        TimeTracker.Tick(10);
                                    }
                                    else if (milliseconds > 0)
                                    {
                                        //1ms
                                        TimeTracker.Tick(milliseconds);
                                    }
                                    else
                                    {
                                        Handler.Player.Job.Update(TimeManager.Now);
                                    }
                                }
                            }
                        }
                    }
                }

                WorldUtil.UpdateWorld(World);
                GameUtil.CenterToPlayer_OnFrame();
            }
        }

        public override void Load(ContentManager content)
        {

        }

        public override void Resize(Point point)
        {
            GameUtil.CenterToPlayer_OnStart();
        }

        #endregion
    }
}
