using Microsoft.Xna.Framework;
using OP_Engine.Characters;
using OP_Engine.Jobs;
using OP_Engine.Utility;
using OP_Engine.Tiles;
using OP_Engine.Enums;
using OP_Engine.Time;
using Despicaville.Util;

namespace Despicaville.SubTasks
{
    public class Push : JobTask
    {
        public Character? character;
        public Tile? tile;
        public Location? destination;
        public Location? newLocation;
        public float travelled;
        public bool moved;
        public bool isBlocked;
        public bool fall;

        public override void Action_Start()
        {
            if (Location == null ||
                TimeManager.Now == null)
            {
                return;
            }

            if (Owner_Character == null)
            {
                return;
            }

            character = null;
            tile = null;
            destination = null;
            newLocation = null;
            travelled = 0;
            moved = false;
            isBlocked = false;
            fall = false;

            character = WorldUtil.GetCharacter(Location, false);
            if (character == null)
            {
                tile = WorldUtil.GetFurniture_Movable(Handler.MiddleFurniture, Location);
            }

            Map? map = WorldUtil.GetMap();

            if (character?.Location != null)
            {
                #region Character

                newLocation = new Location(character.Location.X, character.Location.Y, 0);

                if (Direction == Direction.North)
                {
                    destination = new Location(character.Location.X, character.Location.Y - 1, 0);
                }
                else if (Direction == Direction.East)
                {
                    destination = new Location(character.Location.X + 1, character.Location.Y, 0);
                }
                else if (Direction == Direction.South)
                {
                    destination = new Location(character.Location.X, character.Location.Y + 1, 0);
                }
                else if (Direction == Direction.West)
                {
                    destination = new Location(character.Location.X - 1, character.Location.Y, 0);
                }

                if (destination != null)
                {
                    Tile? blockingTile = WorldUtil.GetTile(destination);
                    if (blockingTile != null)
                    {
                        if (blockingTile.BlocksMovement)
                        {
                            isBlocked = true;
                            EndTime = new TimeHandler(TimeManager.Now);

                            string bodyPartName = CombatUtil.RandomBodyPart(Owner_Character, character);
                            BodyPart? bodyPart = character.GetBodyPart(bodyPartName);
                            if (bodyPart != null)
                            {
                                CombatUtil.AddWound(Owner_Character, character, bodyPart, "Bruise", true);
                            }
                        }
                        else if (blockingTile.Layer?.Name != "BottomTiles")
                        {
                            fall = true;
                        }
                    }

                    if (blockingTile == null)
                    {
                        Character? blockingCharacter = WorldUtil.GetCharacter(destination, false);
                        if (blockingCharacter != null)
                        {
                            isBlocked = true;
                            EndTime = new TimeHandler(TimeManager.Now);
                        }
                    }

                    if (!isBlocked)
                    {
                        character.ResetAnimation();
                        character.Path.Clear();
                        character.Job.Tasks.Clear();
                        character.Moving = false;
                        character.Moved = 0;
                    }
                }

                #endregion
            }
            else if (tile?.Location != null)
            {
                #region Tile

                newLocation = new Location(tile.Location.X, tile.Location.Y, 0);

                if (Direction == Direction.North)
                {
                    destination = new Location(tile.Location.X, tile.Location.Y - 1, 0);
                }
                else if (Direction == Direction.East)
                {
                    destination = new Location(tile.Location.X + 1, tile.Location.Y, 0);
                }
                else if (Direction == Direction.South)
                {
                    destination = new Location(tile.Location.X, tile.Location.Y + 1, 0);
                }
                else if (Direction == Direction.West)
                {
                    destination = new Location(tile.Location.X - 1, tile.Location.Y, 0);
                }

                if (destination != null)
                {
                    Region? size = WorldUtil.GetSize(tile);
                    for (int y = 0; y <= size?.Height; y++)
                    {
                        float Y = destination.Y + y;

                        for (int x = 0; x <= size.Width; x++)
                        {
                            float X = destination.X + x;

                            Location location = new(X, Y, 0);

                            Tile? blockingTile = WorldUtil.GetTile(location);
                            if (blockingTile != null &&
                                blockingTile.ID != tile.ID &&
                                (blockingTile.Layer?.Name == "MiddleTiles" ||
                                 blockingTile.BlocksMovement))
                            {
                                isBlocked = true;
                                EndTime = new TimeHandler(TimeManager.Now);
                                break;
                            }

                            if (!isBlocked)
                            {
                                Character? blockingCharacter = WorldUtil.GetCharacter(location, false);
                                if (blockingCharacter != null)
                                {
                                    if (tile.BlocksMovement)
                                    {
                                        isBlocked = true;
                                        EndTime = new TimeHandler(TimeManager.Now);
                                        break;
                                    }
                                }
                            }
                        }

                        if (isBlocked)
                        {
                            break;
                        }
                    }
                }

                #endregion
            }

            if (!isBlocked &&
                destination != null)
            {
                #region Break Window

                Layer? middle_tiles = map?.GetLayer("MiddleTiles");

                if (character != null)
                {
                    Tile? middle_tile = middle_tiles?.GetTile(destination.ToVector2);
                    if (middle_tile?.Name != null)
                    {
                        if (middle_tile.Name.Contains("Window") &&
                            middle_tile.Name.Contains("Closed"))
                        {
                            Tasker.BreakWindow(destination.ToVector2, Direction);
                        }
                    }
                }
                else if (tile != null)
                {
                    bool foundWindow = false;

                    Region? size = WorldUtil.GetSize(tile);
                    for (int y = 0; y <= size?.Height; y++)
                    {
                        float Y = destination.Y + y;

                        for (int x = 0; x <= size.Width; x++)
                        {
                            float X = destination.X + x;

                            Location location = new(X, Y, 0);

                            Tile? middle_tile = WorldUtil.GetFurniture(Handler.MiddleFurniture, location);
                            if (middle_tile?.Name != null)
                            {
                                if (middle_tile.Name.Contains("Window") &&
                                    middle_tile.Name.Contains("Closed"))
                                {
                                    foundWindow = true;
                                    Tasker.BreakWindow(location.ToVector2, Direction);
                                    break;
                                }
                            }
                        }

                        if (foundWindow)
                        {
                            break;
                        }
                    }
                }

                #endregion
            }
        }

        public override void Action()
        {
            if (Main.Game == null ||
                TimeManager.Now == null ||
                destination == null ||
                newLocation == null)
            {
                return;
            }

            if (Owner_Character == null ||
                isBlocked)
            {
                return;
            }

            float distance = Main.Game.TileSize.X;
            float speed = distance / 8;

            if (character?.Region != null)
            {
                if (destination.X > newLocation.X)
                {
                    character.Region.X += speed;
                    CharacterUtil.UpdateGear(character);

                    travelled += speed;

                    if (travelled == distance)
                    {
                        newLocation.X++;
                        moved = true;
                    }
                }
                else if (destination.X < newLocation.X)
                {
                    character.Region.X -= speed;
                    CharacterUtil.UpdateGear(character);

                    travelled += speed;

                    if (travelled == distance)
                    {
                        newLocation.X--;
                        moved = true;
                    }
                }
                else
                {
                    if (destination.Y > newLocation.Y)
                    {
                        character.Region.Y += speed;
                        CharacterUtil.UpdateGear(character);

                        travelled += speed;

                        if (travelled == distance)
                        {
                            newLocation.Y++;
                            moved = true;
                        }
                    }
                    else if (destination.Y < newLocation.Y)
                    {
                        character.Region.Y -= speed;
                        CharacterUtil.UpdateGear(character);

                        travelled += speed;

                        if (travelled == distance)
                        {
                            newLocation.Y--;
                            moved = true;
                        }
                    }
                    else
                    {
                        moved = true;
                    }
                }
            }
            else if (tile?.Region != null)
            {
                if (destination.X > newLocation.X)
                {
                    tile.Region.X += speed;
                    travelled += speed;

                    if (travelled == distance)
                    {
                        newLocation.X++;
                        moved = true;
                    }
                }
                else if (destination.X < newLocation.X)
                {
                    tile.Region.X -= speed;
                    travelled += speed;

                    if (travelled == distance)
                    {
                        newLocation.X--;
                        moved = true;
                    }
                }
                else
                {
                    if (destination.Y > newLocation.Y)
                    {
                        tile.Region.Y += speed;
                        travelled += speed;

                        if (travelled == distance)
                        {
                            newLocation.Y++;
                            moved = true;
                        }
                    }
                    else if (destination.Y < newLocation.Y)
                    {
                        tile.Region.Y -= speed;
                        travelled += speed;

                        if (travelled == distance)
                        {
                            newLocation.Y--;
                            moved = true;
                        }
                    }
                    else
                    {
                        moved = true;
                    }
                }
            }
            else
            {
                moved = true;
            }

            if (moved)
            {
                EndTime = new TimeHandler(TimeManager.Now);
            }

            if (Owner_Character.Type == "Player")
            {
                TimeTracker.Tick(Handler.ActionRate);
            }
        }

        public override void Action_End()
        {
            if (newLocation == null)
            {
                return;
            }

            if (Owner_Character == null)
            {
                return;
            }

            if (moved)
            {
                Map? map = WorldUtil.GetMap();
                if (map == null)
                {
                    return;
                }

                Layer? bottom_tiles = map.GetLayer("BottomTiles");
                if (bottom_tiles == null)
                {
                    return;
                }

                Layer? pathing_tiles = map.GetLayer("PathingTiles");
                if (pathing_tiles == null)
                {
                    return;
                }

                if (character?.Location != null)
                {
                    WorldUtil.Push_Character(character, newLocation);

                    Tile? bottom_tile = bottom_tiles.GetTile(character.Location.ToVector2);
                    if (bottom_tile?.Region != null)
                    {
                        character.Region = new Region(bottom_tile.Region.X, bottom_tile.Region.Y, bottom_tile.Region.Width, bottom_tile.Region.Height);
                        CharacterUtil.UpdateGear(character);
                    }

                    Tile? pathing_tile = pathing_tiles.GetTile(character.Location.ToVector2);
                    if (pathing_tile != null)
                    {
                        Pathing.UpdatePathingTile(pathing_tile, true);

                        switch (Direction)
                        {
                            case Direction.North:
                                Tile? south = pathing_tiles.GetTile(new Vector2(character.Location.X, character.Location.Y + 1));
                                if (south != null)
                                {
                                    Pathing.UpdatePathingTile(south, false);
                                }
                                break;

                            case Direction.East:
                                Tile? west = pathing_tiles.GetTile(new Vector2(character.Location.X - 1, character.Location.Y));
                                if (west != null)
                                {
                                    Pathing.UpdatePathingTile(west, false);
                                }
                                break;

                            case Direction.South:
                                Tile? north = pathing_tiles.GetTile(new Vector2(character.Location.X, character.Location.Y - 1));
                                if (north != null)
                                {
                                    Pathing.UpdatePathingTile(north, false);
                                }
                                break;

                            case Direction.West:
                                Tile? east = pathing_tiles.GetTile(new Vector2(character.Location.X + 1, character.Location.Y));
                                if (east != null)
                                {
                                    Pathing.UpdatePathingTile(east, false);
                                }
                                break;
                        }
                    }

                    if (fall ||
                        Utility.RandomPercent(Owner_Character.Stats.Strength))
                    {
                        CharacterUtil.Fall(character);
                    }
                }
                else if (tile?.Location != null)
                {
                    WorldUtil.Push_Tile(tile, newLocation);

                    if (tile.BlocksMovement)
                    {
                        Tile? pathing_tile = pathing_tiles.GetTile(newLocation.ToVector2);
                        if (pathing_tile != null)
                        {
                            Pathing.UpdatePathingTile(pathing_tile, true);

                            switch (Direction)
                            {
                                case Direction.North:
                                    Tile? south = pathing_tiles.GetTile(new Vector2(newLocation.X, newLocation.Y + 1));
                                    if (south != null)
                                    {
                                        Pathing.UpdatePathingTile(south, false);
                                    }
                                    break;

                                case Direction.East:
                                    Tile? west = pathing_tiles.GetTile(new Vector2(newLocation.X - 1, newLocation.Y));
                                    if (west != null)
                                    {
                                        Pathing.UpdatePathingTile(west, false);
                                    }
                                    break;

                                case Direction.South:
                                    Tile? north = pathing_tiles.GetTile(new Vector2(newLocation.X, newLocation.Y - 1));
                                    if (north != null)
                                    {
                                        Pathing.UpdatePathingTile(north, false);
                                    }
                                    break;

                                case Direction.West:
                                    Tile? east = pathing_tiles.GetTile(new Vector2(newLocation.X + 1, newLocation.Y));
                                    if (east != null)
                                    {
                                        Pathing.UpdatePathingTile(east, false);
                                    }
                                    break;
                            }
                        }
                    }

                    Character? blockingCharacter = WorldUtil.GetCharacter(tile.Location, false);
                    if (blockingCharacter?.Location != null)
                    {
                        blockingCharacter.ResetAnimation();
                        blockingCharacter.Path.Clear();
                        blockingCharacter.Job.Tasks.Clear();
                        blockingCharacter.Moving = false;
                        blockingCharacter.Moved = 0;

                        Tile? bottom_tile = bottom_tiles?.GetTile(blockingCharacter.Location.ToVector2);
                        if (bottom_tile?.Region != null)
                        {
                            blockingCharacter.Region = new Region(bottom_tile.Region.X, bottom_tile.Region.Y, bottom_tile.Region.Width, bottom_tile.Region.Height);
                            CharacterUtil.UpdateGear(blockingCharacter);
                        }

                        CharacterUtil.Fall(blockingCharacter);
                    }
                }
            }
        }
    }
}
