using System.Collections.Generic;
using Microsoft.Xna.Framework;
using OP_Engine.Jobs;
using OP_Engine.Utility;
using OP_Engine.Tiles;
using OP_Engine.Enums;
using OP_Engine.Characters;
using Despicaville.Util;

namespace Despicaville.SubTasks
{
    public class ExitVehicle : JobTask
    {
        public override void Action_End()
        {
            if (Location == null ||
                Owner_Character == null ||
                Main.Game == null)
            {
                return;
            }

            if (Owner_Character.Location == null ||
                Owner_Character.Region == null)
            {
                return;
            }

            Map? map = WorldUtil.GetMap();

            Layer? vehicles = map?.GetLayer("VehicleTiles");
            Tile? vehicle = vehicles?.GetTile(Location.ToVector3);
            if (vehicle != null &&
                vehicle.Location != null &&
                vehicle.Region != null)
            {
                Layer? bottom_tiles = map?.GetLayer("BottomTiles");
                Tile? bottom_tile = null;

                Layer? middle_tiles = map?.GetLayer("MiddleTiles");
                List<Character> nearby_characters = WorldUtil.GetNearbyCharacters(Owner_Character.ID, Owner_Character.Location);

                Location? location = null;
                bool canExit = true;

                switch (vehicle.Direction)
                {
                    case Direction.North:
                        //Try exiting driver-side
                        location = new(vehicle.Location.X - 2, vehicle.Location.Y);
                        bottom_tile = bottom_tiles?.GetTile(location.ToVector2);

                        canExit = CanExit(bottom_tile, middle_tiles, nearby_characters, location);
                        if (!canExit)
                        {
                            //Try exiting passenger-side
                            location = new(vehicle.Location.X + 2, vehicle.Location.Y);
                            bottom_tile = bottom_tiles?.GetTile(location.ToVector2);

                            canExit = CanExit(bottom_tile, middle_tiles, nearby_characters, location);
                        }
                        break;

                    case Direction.East:
                        //Try exiting driver-side
                        location = new(vehicle.Location.X, vehicle.Location.Y - 2);
                        bottom_tile = bottom_tiles?.GetTile(location.ToVector2);

                        canExit = CanExit(bottom_tile, middle_tiles, nearby_characters, location);
                        if (!canExit)
                        {
                            //Try exiting passenger-side
                            location = new(vehicle.Location.X, vehicle.Location.Y + 2);
                            bottom_tile = bottom_tiles?.GetTile(location.ToVector2);

                            canExit = CanExit(bottom_tile, middle_tiles, nearby_characters, location);
                        }
                        break;

                    case Direction.South:
                        //Try exiting driver-side
                        location = new(vehicle.Location.X + 2, vehicle.Location.Y);
                        bottom_tile = bottom_tiles?.GetTile(location.ToVector2);

                        canExit = CanExit(bottom_tile, middle_tiles, nearby_characters, location);
                        if (!canExit)
                        {
                            //Try exiting passenger-side
                            location = new(vehicle.Location.X - 2, vehicle.Location.Y);
                            bottom_tile = bottom_tiles?.GetTile(location.ToVector2);

                            canExit = CanExit(bottom_tile, middle_tiles, nearby_characters, location);
                        }
                        break;

                    case Direction.West:
                        //Try exiting driver-side
                        location = new(vehicle.Location.X, vehicle.Location.Y + 2);
                        bottom_tile = bottom_tiles?.GetTile(location.ToVector2);

                        canExit = CanExit(bottom_tile, middle_tiles, nearby_characters, location);
                        if (!canExit)
                        {
                            //Try exiting passenger-side
                            location = new(vehicle.Location.X, vehicle.Location.Y - 2);
                            bottom_tile = bottom_tiles?.GetTile(location.ToVector2);

                            canExit = CanExit(bottom_tile, middle_tiles, nearby_characters, location);
                        }
                        break;
                }

                if (canExit &&
                    location != null &&
                    bottom_tile?.Region != null)
                {
                    if (Handler.Player?.Location != null)
                    {
                        int x_diff = (int)(Handler.Player.Location.X - Location.X) * -1;
                        int y_diff = (int)(Handler.Player.Location.Y - Location.Y) * -1;
                        AssetManager.PlaySound_Random_In3D("CarClose", new Vector3(x_diff, y_diff, 1), 1, 20);
                    }

                    Owner_Character.Location = new Location(location.X, location.Y);
                    Owner_Character.Region = new Region(bottom_tile.Region.X, bottom_tile.Region.Y, Owner_Character.Region.Width, Owner_Character.Region.Height);
                    //Owner_Character.Visible = true;

                    if (Owner_Character.Type == "Player")
                    {
                        Handler.InVehicle = false;
                    }
                }
            }
        }

        private bool CanExit(Tile? bottom_tile, Layer? middle_tiles, List<Character> nearby_characters, Location location)
        {
            if (bottom_tile == null)
            {
                return false;
            }
            else if (bottom_tile.BlocksMovement)
            {
                return false;
            }

            Tile? middle_tile = middle_tiles?.GetTile(location.ToVector2);
            if (middle_tile != null &&
                middle_tile.BlocksMovement)
            {
                return false;
            }

            Character? other = WorldUtil.GetCharacter(nearby_characters, location, true);
            if (other != null)
            {
                return false;
            }

            return true;
        }
    }
}
