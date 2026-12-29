using System;
using System.Collections.Generic;
using OP_Engine.Enums;
using OP_Engine.Jobs;
using OP_Engine.Tiles;
using OP_Engine.Utility;
using OP_Engine.Time;
using Despicaville.Util;
using Despicaville.SubTasks;

namespace Despicaville.MajorTasks
{
    public class FindComfort : JobTask
    {
        public override void Action_Start()
        {
            if (Owner_Character?.Location == null)
            {
                return;
            }

            List<Tile> comfortSpots = WorldUtil.GetComfortSpots(Owner_Character);
            if (comfortSpots.Count > 0)
            {
                Tile? comfortSpot = WorldUtil.GetClosestTile(comfortSpots, Owner_Character.Location);
                if (comfortSpot?.Location != null)
                {
                    Location = comfortSpot.Location;
                    Direction = comfortSpot.Direction;
                }
            }
        }

        public override void Action()
        {
            if (Owner_Character?.Location == null ||
                Location == null ||
                TimeManager.Now == null)
            {
                return;
            }

            bool desperate = false;
            if (Description == "Desperate")
            {
                desperate = true;
            }

            if (SubTasks.Count > 0)
            {
                //We're still busy doing stuff
                return;
            }

            if (Owner_Character.Path.Count > 0)
            {
                //We're still busy getting there
                if (!Owner_Character.Moving)
                {
                    ContinuePathing(desperate);
                }

                return;
            }

            if (Owner_Character.Location.X == Location.X &&
                Owner_Character.Location.Y == Location.Y)
            {
                if (Owner_Character.Direction != Direction)
                {
                    SubTasks.Add(new Turn
                    {
                        Name = "Turn",
                        Owner_Character = Owner_Character,
                        Priority = 101,
                        StartTime = new TimeHandler(TimeManager.Now),
                        EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromMilliseconds(CharacterUtil.GetTurnTime(Owner_Character))),
                        Direction = Direction
                    });
                }
                else
                {
                    EndTime = new TimeHandler(TimeManager.Now);
                }
            }
            else
            {
                Map? map = WorldUtil.GetMap();
                Layer? bottom_tiles = map?.GetLayer("BottomTiles");
                Layer? middle_tiles = map?.GetLayer("MiddleTiles");

                if (bottom_tiles != null &&
                    middle_tiles != null)
                {
                    PathTo(desperate);
                }
            }
        }

        private void PathTo(bool desperate)
        {
            if (Location == null ||
                Owner_Character?.Location == null ||
                TimeManager.Now == null)
            {
                return;
            }

            Map? map = WorldUtil.GetMap();
            if (map == null)
            {
                return;
            }

            Layer? bottom_tiles = map.GetLayer("BottomTiles");
            Layer? middle_tiles = map.GetLayer("MiddleTiles");

            if (middle_tiles == null)
            {
                return;
            }

            Tile? middle_tile = middle_tiles.GetTile(Owner_Character.Location.ToVector2);
            if (middle_tile?.Name != null &&
                middle_tile.Name.Contains("Door"))
            {
                if (desperate)
                {
                    SubTasks.Add(new Move
                    {
                        Name = "Run",
                        Owner_Character = Owner_Character,
                        StartTime = new TimeHandler(TimeManager.Now),
                        Direction = Owner_Character.Direction
                    });
                }
                else
                {
                    SubTasks.Add(new Move
                    {
                        Name = "Walk",
                        Owner_Character = Owner_Character,
                        StartTime = new TimeHandler(TimeManager.Now),
                        Direction = Owner_Character.Direction
                    });
                }
            }
            else if (bottom_tiles != null)
            {
                int? distance = WorldUtil.GetDistance(Owner_Character.Location, Location) * 8;
                List<ALocation> path = Pathing.GetPath(map, Owner_Character, Location, distance, false);

                if (path.Count > 0)
                {
                    if (path[0].X == Owner_Character.Location.X &&
                        path[0].Y == Owner_Character.Location.Y)
                    {
                        path.Remove(path[0]);
                    }

                    Owner_Character.Path.AddRange(path);

                    ContinuePathing(desperate);
                }
                else
                {
                    Owner_Character.Job.Tasks.Add(new Wander
                    {
                        Name = "Wander",
                        Owner_Character = Owner_Character,
                        Priority = Priority + 1,
                        StartTime = new TimeHandler(TimeManager.Now),
                    });
                }
            }
        }

        private void ContinuePathing(bool desperate)
        {
            if (Owner_Character?.Location == null ||
                TimeManager.Now == null)
            {
                return;
            }

            ALocation next_path = Owner_Character.Path[0];
            Location location = new(next_path.X, next_path.Y, 0);

            Direction direction = WorldUtil.GetDirection(Owner_Character.Location, location);
            if (direction == Direction.North)
            {
                Owner_Character.Destination = new Location(Owner_Character.Location.X, Owner_Character.Location.Y - 1, Owner_Character.Location.Z);
            }
            else if (direction == Direction.East)
            {
                Owner_Character.Destination = new Location(Owner_Character.Location.X + 1, Owner_Character.Location.Y, Owner_Character.Location.Z);
            }
            else if (direction == Direction.South)
            {
                Owner_Character.Destination = new Location(Owner_Character.Location.X, Owner_Character.Location.Y + 1, Owner_Character.Location.Z);
            }
            else if (direction == Direction.West)
            {
                Owner_Character.Destination = new Location(Owner_Character.Location.X - 1, Owner_Character.Location.Y, Owner_Character.Location.Z);
            }

            if (desperate)
            {
                SubTasks.Add(new Move
                {
                    Name = "Run",
                    Owner_Character = Owner_Character,
                    StartTime = new TimeHandler(TimeManager.Now),
                    Direction = direction
                });
            }
            else
            {
                SubTasks.Add(new Move
                {
                    Name = "Walk",
                    Owner_Character = Owner_Character,
                    StartTime = new TimeHandler(TimeManager.Now),
                    Direction = direction
                });
            }
        }
    }
}
