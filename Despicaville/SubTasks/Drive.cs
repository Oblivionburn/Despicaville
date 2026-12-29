using System;
using Microsoft.Xna.Framework;
using OP_Engine.Jobs;
using OP_Engine.Utility;
using OP_Engine.Tiles;
using OP_Engine.Enums;
using OP_Engine.Time;
using Despicaville.Util;

namespace Despicaville.SubTasks
{
    public class Drive : JobTask
    {
        Map? map = null;
        Tile? vehicle = null;

        public override void Action_Start()
        {
            if (TimeManager.Now == null ||
                Owner_Character?.Location == null)
            {
                return;
            }

            vehicle = WorldUtil.GetVehicle(Owner_Character.Location);

            JobTask? majorTask = Owner_Character.Job.Get_CurrentTask();

            Owner_Character.MoveSpeed = 4;

            if (Direction == Direction.North)
            {
                Owner_Character.Destination = new Location(Owner_Character.Location.X, Owner_Character.Location.Y - 1, Owner_Character.Location.Z);
            }
            else if (Direction == Direction.East)
            {
                Owner_Character.Destination = new Location(Owner_Character.Location.X + 1, Owner_Character.Location.Y, Owner_Character.Location.Z);
            }
            else if (Direction == Direction.South)
            {
                Owner_Character.Destination = new Location(Owner_Character.Location.X, Owner_Character.Location.Y + 1, Owner_Character.Location.Z);
            }
            else if (Direction == Direction.West)
            {
                Owner_Character.Destination = new Location(Owner_Character.Location.X - 1, Owner_Character.Location.Y, Owner_Character.Location.Z);
            }

            map = WorldUtil.GetMap();
            if (map == null ||
                Owner_Character.Destination == null)
            {
                return;
            }

            if (WorldUtil.CanDrive(Owner_Character, map, Owner_Character.Destination, Direction))
            {
                #region Move

                if (Owner_Character.Direction != Direction)
                {
                    EndTime = new TimeHandler(TimeManager.Now);

                    if (Owner_Character.Type == "Player")
                    {
                        Owner_Character.Job.Tasks.Add(new Turn
                        {
                            Name = "Turn",
                            Owner_Character = Owner_Character,
                            StartTime = new TimeHandler(TimeManager.Now),
                            EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromMilliseconds(CharacterUtil.GetTurnTime(Owner_Character))),
                            Direction = Direction
                        });
                    }
                    else
                    {
                        majorTask?.SubTasks.Add(new Turn
                        {
                            Name = "Turn",
                            Owner_Character = Owner_Character,
                            StartTime = new TimeHandler(TimeManager.Now),
                            EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromMilliseconds(CharacterUtil.GetTurnTime(Owner_Character))),
                            Direction = Direction
                        });
                    }
                }
                else if (vehicle != null)
                {
                    Owner_Character.Moving = true;
                    vehicle.Direction = Direction;

                    if (Direction == Direction.North)
                    {
                        vehicle.Texture = Handler.GetTexture("Police_N");
                    }
                    else if (Direction == Direction.East)
                    {
                        vehicle.Texture = Handler.GetTexture("Police_E");
                    }
                    else if (Direction == Direction.South)
                    {
                        vehicle.Texture = Handler.GetTexture("Police_S");
                    }
                    else if (Direction == Direction.West)
                    {
                        vehicle.Texture = Handler.GetTexture("Police_W");
                    }
                }

                #endregion
            }
            else
            {
                #region Turn

                EndTime = new TimeHandler(TimeManager.Now);

                if (Owner_Character.Direction != Direction)
                {
                    if (Owner_Character.Type == "Player")
                    {
                        Owner_Character.Job.Tasks.Add(new Turn
                        {
                            Name = "Turn",
                            Owner_Character = Owner_Character,
                            StartTime = new TimeHandler(TimeManager.Now),
                            EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromMilliseconds(CharacterUtil.GetTurnTime(Owner_Character))),
                            Direction = Direction
                        });
                    }
                    else
                    {
                        majorTask?.SubTasks.Add(new Turn
                        {
                            Name = "Turn",
                            Owner_Character = Owner_Character,
                            StartTime = new TimeHandler(TimeManager.Now),
                            EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromMilliseconds(CharacterUtil.GetTurnTime(Owner_Character))),
                            Direction = Direction
                        });
                    }
                }

                #endregion
            }
        }

        public override void Action()
        {
            if (Main.Game == null ||
                TimeManager.Now == null ||
                vehicle == null)
            {
                return;
            }

            if (Owner_Character?.Location == null ||
                Owner_Character.Destination == null)
            {
                return;
            }

            if (Owner_Character.Type != "Player" &&
                !Handler.Action)
            {
                return;
            }

            if (!Owner_Character.Moving ||
                Owner_Character.Region == null)
            {
                return;
            }

            if (vehicle.Region == null ||
                vehicle.Location == null)
            {
                return;
            }

            float speed = Owner_Character.MoveSpeed;

            Owner_Character.Move_TotalDistance = Main.Game.TileSize.X;

            if (Owner_Character.Destination.X > Owner_Character.Location.X)
            {
                #region East

                Owner_Character.Region.X += speed;
                vehicle.Region.X += speed;

                Owner_Character.Moved += speed;

                if (Owner_Character.Moved == Owner_Character.Move_TotalDistance)
                {
                    Owner_Character.Location.X++;
                    vehicle.Location.X++;

                    EndTime = new TimeHandler(TimeManager.Now);
                }

                #endregion
            }
            else if (Owner_Character.Destination.X < Owner_Character.Location.X)
            {
                #region West

                Owner_Character.Region.X -= speed;
                vehicle.Region.X -= speed;

                Owner_Character.Moved += speed;

                if (Owner_Character.Moved == Owner_Character.Move_TotalDistance)
                {
                    Owner_Character.Location.X--;
                    vehicle.Location.X--;

                    EndTime = new TimeHandler(TimeManager.Now);
                }

                #endregion
            }
            else
            {
                if (Owner_Character.Destination.Y > Owner_Character.Location.Y)
                {
                    #region South

                    Owner_Character.Region.Y += speed;
                    vehicle.Region.Y += speed;

                    Owner_Character.Moved += speed;

                    if (Owner_Character.Moved == Owner_Character.Move_TotalDistance)
                    {
                        Owner_Character.Location.Y++;
                        vehicle.Location.Y++;

                        EndTime = new TimeHandler(TimeManager.Now);
                    }

                    #endregion
                }
                else if (Owner_Character.Destination.Y < Owner_Character.Location.Y)
                {
                    #region North

                    Owner_Character.Region.Y -= speed;
                    vehicle.Region.Y -= speed;

                    Owner_Character.Moved += speed;

                    if (Owner_Character.Moved == Owner_Character.Move_TotalDistance)
                    {
                        Owner_Character.Location.Y--;
                        vehicle.Location.Y--;

                        EndTime = new TimeHandler(TimeManager.Now);
                    }

                    #endregion
                }
                else
                {
                    EndTime = new TimeHandler(TimeManager.Now);
                }
            }

            if (Owner_Character.Type == "Player")
            {
                TimeTracker.Tick(Handler.ActionRate);
            }
        }

        public override void Action_End()
        {
            if (Main.Game == null ||
                Owner_Character?.Location == null ||
                Handler.Player == null ||
                vehicle?.Location == null)
            {
                return;
            }

            if (Owner_Character.Unconscious ||
                !Owner_Character.Moving)
            {
                return;
            }

            CharacterUtil.Rest(Owner_Character);

            Layer? bottom_tiles = map?.GetLayer("BottomTiles");
            Tile? bottom_tile = bottom_tiles?.GetTile(Owner_Character.Location.ToVector2);
            if (bottom_tile?.Region != null)
            {
                Owner_Character.Region = new Region(bottom_tile.Region.X, bottom_tile.Region.Y, bottom_tile.Region.Width, bottom_tile.Region.Height);
                vehicle.Region = new Region(bottom_tile.Region.X - Main.Game.TileSize_X, bottom_tile.Region.Y - Main.Game.TileSize_Y,
                    Main.Game.TileSize_X * 3, Main.Game.TileSize_Y * 3);
            }

            Layer? pathing_tiles = map?.GetLayer("PathingTiles");
            if (pathing_tiles == null)
            {
                return;
            }

            float min_y = vehicle.Location.Y - 1;
            float max_y = min_y + 2;
            float min_x = vehicle.Location.X - 1;
            float max_x = min_x + 2;

            for (float y = min_y; y <= max_y; y++)
            {
                for (float x = min_x; x <= max_x; x++)
                {
                    Tile? pathing_tile = pathing_tiles.GetTile(new Vector2(x, y));
                    if (pathing_tile != null)
                    {
                        Pathing.UpdatePathingTile(pathing_tile, true);
                    }
                }
            }

            switch (Direction)
            {
                case Direction.North:
                    for (float x = min_x; x <= max_x; x++)
                    {
                        Tile? south = pathing_tiles.GetTile(new Vector2(x, vehicle.Location.Y + 2));
                        if (south != null)
                        {
                            Pathing.UpdatePathingTile(south, false);
                        }
                    }
                    break;

                case Direction.East:
                    for (float y = min_y; y <= max_y; y++)
                    {
                        Tile? west = pathing_tiles.GetTile(new Vector2(vehicle.Location.X - 2, y));
                        if (west != null)
                        {
                            Pathing.UpdatePathingTile(west, false);
                        }
                    }
                    break;

                case Direction.South:
                    for (float x = min_x; x <= max_x; x++)
                    {
                        Tile? north = pathing_tiles.GetTile(new Vector2(x, vehicle.Location.Y - 2));
                        if (north != null)
                        {
                            Pathing.UpdatePathingTile(north, false);
                        }
                    }
                    break;

                case Direction.West:
                    for (float y = min_y; y <= max_y; y++)
                    {
                        Tile? east = pathing_tiles.GetTile(new Vector2(vehicle.Location.X + 2, y));
                        if (east != null)
                        {
                            Pathing.UpdatePathingTile(east, false);
                        }
                    }
                    break;
            }

            WorldUtil.SetCurrentMap(Owner_Character);

            if (Owner_Character.Type == "Player")
            {
                CharacterUtil.UpdateSight(Handler.Player);
            }

            Owner_Character.Moved = 0;
            Owner_Character.Moving = false;
        }
    }
}
