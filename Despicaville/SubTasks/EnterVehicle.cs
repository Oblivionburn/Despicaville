using Microsoft.Xna.Framework;
using OP_Engine.Jobs;
using OP_Engine.Utility;
using OP_Engine.Tiles;
using Despicaville.Util;

namespace Despicaville.SubTasks
{
    public class EnterVehicle : JobTask
    {
        public override void Action_End()
        {
            if (Location == null ||
                Owner_Character?.Region == null ||
                Main.Game == null)
            {
                return;
            }

            if (Handler.Player?.Location != null)
            {
                int x_diff = (int)(Handler.Player.Location.X - Location.X) * -1;
                int y_diff = (int)(Handler.Player.Location.Y - Location.Y) * -1;
                AssetManager.PlaySound_Random_In3D("CarOpen", new Vector3(x_diff, y_diff, 1), 1, 20);
            }

            Map? map = WorldUtil.GetMap();

            Layer? vehicles = map?.GetLayer("VehicleTiles");
            Tile? vehicle = vehicles?.GetTile(Location.ToVector3);
            if (vehicle != null &&
                vehicle.Location != null &&
                vehicle.Region != null)
            {
                Owner_Character.Location = new Location(vehicle.Location.X, vehicle.Location.Y);
                Owner_Character.Region = new Region(vehicle.Region.X + Main.Game.TileSize_X, vehicle.Region.Y + Main.Game.TileSize_Y,
                    Owner_Character.Region.Width, Owner_Character.Region.Height);
                //Owner_Character.Visible = false;

                if (Owner_Character.Type == "Player")
                {
                    Handler.InVehicle = true;
                }
            }
        }
    }
}
