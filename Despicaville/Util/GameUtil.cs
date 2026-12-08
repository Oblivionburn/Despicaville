using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OP_Engine.Menus;
using OP_Engine.Controls;
using OP_Engine.Inputs;
using OP_Engine.Scenes;
using OP_Engine.Sounds;
using OP_Engine.Characters;
using OP_Engine.Inventories;
using OP_Engine.Tiles;
using OP_Engine.Utility;
using OP_Engine.Time;
using OP_Engine.Jobs;
using OP_Engine.Enums;

namespace Despicaville.Util
{
    public static class GameUtil
    {
        public static void Start()
        {
            if (Main.Game == null ||
                Handler.Player == null)
            {
                return;
            }

            Scene? scene = SceneManager.GetScene("Gameplay");
            if (scene == null)
            {
                return;
            }

            CenterToPlayer_OnStart();

            TimeTracker.Reset();

            Main.Game.GameStarted = true;
            Toggle_MainMenu();

            Menu? ui = MenuManager.GetMenu("UI");
            if (ui != null)
            {
                ui.Active = true;
                ui.Visible = true;
            }

            SoundManager.StopMusic();
            SoundManager.NeedMusic = true;

            AddMessage("You awake.");

            scene.Resize(Main.Game.Resolution);
            SceneManager.ChangeScene(scene);

            CenterToPlayer_OnFrame();
            CharacterUtil.UpdateSight(Handler.Player);

            if (scene.World != null)
            {
                WorldUtil.UpdateWorld(scene.World);
            }
        }

        public static void ReturnToTitle()
        {
            if (Main.Game == null)
            {
                return;
            }

            Main.Game.GameStarted = false;
            TimeManager.Paused = false;

            Handler.Messages.Clear();
            Handler.VisibleTiles.Clear();
            Handler.dynamic_lights.Clear();

            ResetArmy();
            ResetInventories();

            Handler.CharGen_Stage = 0;
            Handler.Loading_Stage = 2;
            Handler.Loading_Percent = 0;
            Handler.Loading_Message = "";

            Toggle_MainMenu();

            Menu? ui = MenuManager.GetMenu("UI");
            if (ui != null)
            {
                ui.Visible = false;
                ui.Active = false;
            }

            for (int i = 0; i < Handler.MessageMax; i++)
            {
                Label? label = ui?.GetLabel("Message" + i.ToString());
                if (label != null)
                {
                    label.Text = "";
                }
            }

            Menu? main = MenuManager.GetMenu("Main");
            if (main != null)
            {
                main.Visible = true;
                main.Active = true;
            }

            SceneManager.ChangeScene("Title");

            SoundManager.StopAll();
            SoundManager.NeedMusic = true;
        }

        public static void ResetArmy()
        {
            CharacterManager.Armies =
            [
                new Army
                {
                    ID = Handler.GetID(),
                    Name = "Characters",
                    Squads =
                    [
                        new Squad
                        {
                            ID = Handler.GetID(),
                            Name = "Players"
                        },
                        new Squad
                        {
                            ID = Handler.GetID(),
                            Name = "Citizens"
                        }
                    ]
                }
            ];
        }

        public static void ResetInventories()
        {
            for (int i = 0; i < InventoryManager.Inventories.Count; i++)
            {
                Inventory inventory = InventoryManager.Inventories[i];
                if (inventory.Name != "Assets")
                {
                    InventoryManager.Inventories.Remove(inventory);
                    i--;
                }
            }
        }

        public static void CenterToPlayer_OnStart()
        {
            if (Handler.Player == null ||
                Handler.Player.Region == null ||
                Handler.Player.Location == null ||
                Main.Game == null)
            {
                return;
            }

            Army? army = CharacterManager.GetArmy("Characters");
            if (army == null)
            {
                return;
            }

            Handler.Player.MoveSpeed = (Main.Game.TileSize.X / 32);
            Handler.Player.Move_TotalDistance = Main.Game.TileSize.X;

            Handler.Player.Region.X = (Main.Game.ScreenWidth / 2) - (Main.Game.TileSize.X / 2);
            Handler.Player.Region.Y = (Main.Game.ScreenHeight / 2) - (Main.Game.TileSize.Y / 2) - (Main.Game.TileSize.Y * 2);
            Handler.Player.Region.Width = Main.Game.TileSize.X;
            Handler.Player.Region.Height = Main.Game.TileSize.Y;

            World? world = SceneManager.GetScene("Gameplay")?.World;
            if (world != null)
            {
                Map map = world.Maps[0];
                if (map != null)
                {
                    Layer? bottom_tiles = map.GetLayer("BottomTiles");
                    Layer? room_tiles = map.GetLayer("RoomTiles");
                    Layer? middle_tiles = map.GetLayer("MiddleTiles");
                    Layer? top_tiles = map.GetLayer("TopTiles");
                    Layer? effect_tiles = map.GetLayer("EffectTiles");
                    Layer? roof_tiles = map.GetLayer("RoofTiles");
                    Layer? vehicle_tiles = map.GetLayer("VehicleTiles");

                    if (bottom_tiles != null)
                    {
                        Tile? current = bottom_tiles.GetTile(Handler.Player.Location.ToVector2);
                        if (current != null &&
                            current.Region != null &&
                            current.Location != null)
                        {
                            current.Region.X = Handler.Player.Region.X;
                            current.Region.Y = Handler.Player.Region.Y;
                            current.Region.Width = Main.Game.TileSize.X;
                            current.Region.Height = Main.Game.TileSize.Y;

                            foreach (Tile tile in bottom_tiles.Tiles)
                            {
                                if (tile.Region == null ||
                                    tile.Location == null)
                                {
                                    continue;
                                }

                                int x_diff = (int)tile.Location.X - (int)current.Location.X;
                                if (x_diff < 0)
                                {
                                    x_diff *= -1;
                                }

                                int y_diff = (int)tile.Location.Y - (int)current.Location.Y;
                                if (y_diff < 0)
                                {
                                    y_diff *= -1;
                                }

                                if (tile.Location.X < current.Location.X)
                                {
                                    tile.Region.X = current.Region.X - (x_diff * Main.Game.TileSize.X);
                                }
                                else if (tile.Location.X > current.Location.X)
                                {
                                    tile.Region.X = current.Region.X + (x_diff * Main.Game.TileSize.X);
                                }
                                else if (tile.Location.X == current.Location.X)
                                {
                                    tile.Region.X = current.Region.X;
                                }

                                if (tile.Location.Y < current.Location.Y)
                                {
                                    tile.Region.Y = current.Region.Y - (y_diff * Main.Game.TileSize.Y);
                                }
                                else if (tile.Location.Y > current.Location.Y)
                                {
                                    tile.Region.Y = current.Region.Y + (y_diff * Main.Game.TileSize.Y);
                                }
                                else if (tile.Location.Y == current.Location.Y)
                                {
                                    tile.Region.Y = current.Region.Y;
                                }

                                tile.Region.Width = Main.Game.TileSize.X;
                                tile.Region.Height = Main.Game.TileSize.Y;

                                Tile? middle_tile = middle_tiles?.GetTile(tile.Location.ToVector2);
                                if (middle_tile?.Region != null)
                                {
                                    middle_tile.Region.X = tile.Region.X;
                                    middle_tile.Region.Y = tile.Region.Y;

                                    if (!string.IsNullOrEmpty(middle_tile.Name))
                                    {
                                        if (middle_tile.Name.Contains("Tree"))
                                        {
                                            middle_tile.Region.X = tile.Region.X - Main.Game.TileSize.X;
                                            middle_tile.Region.Y = tile.Region.Y - Main.Game.TileSize.Y;
                                            middle_tile.Region.Width = Main.Game.TileSize.X * 3;
                                            middle_tile.Region.Height = Main.Game.TileSize.Y * 3;
                                        }
                                        else if (middle_tile.Name.Contains("Bench") ||
                                                 middle_tile.Name.Contains("Couch"))
                                        {
                                            if (middle_tile.Direction == Direction.North ||
                                                middle_tile.Direction == Direction.South)
                                            {
                                                middle_tile.Region.Width = Main.Game.TileSize.X * 3;
                                                middle_tile.Region.Height = Main.Game.TileSize.Y;
                                            }
                                            else if (middle_tile.Direction == Direction.West ||
                                                     middle_tile.Direction == Direction.East)
                                            {
                                                middle_tile.Region.Width = Main.Game.TileSize.X;
                                                middle_tile.Region.Height = Main.Game.TileSize.Y * 3;
                                            }
                                        }
                                        else if (middle_tile.Name.Contains("Dresser") ||
                                                 middle_tile.Name.Contains("Loveseat"))
                                        {
                                            if (middle_tile.Direction == Direction.North ||
                                                middle_tile.Direction == Direction.South)
                                            {
                                                middle_tile.Region.Width = Main.Game.TileSize.X * 2;
                                                middle_tile.Region.Height = Main.Game.TileSize.Y;
                                            }
                                            else if (middle_tile.Direction == Direction.West ||
                                                     middle_tile.Direction == Direction.East)
                                            {
                                                middle_tile.Region.Width = Main.Game.TileSize.X;
                                                middle_tile.Region.Height = Main.Game.TileSize.Y * 2;
                                            }
                                        }
                                        else if (middle_tile.Name.Contains("Bath") ||
                                                 middle_tile.Name.Contains("Bed") ||
                                                 middle_tile.Name.Contains("Desk"))
                                        {
                                            if (middle_tile.Name.Contains("Bed") &&
                                                middle_tile.Name.Contains("Double"))
                                            {
                                                middle_tile.Region.Width = Main.Game.TileSize.X * 2;
                                                middle_tile.Region.Height = Main.Game.TileSize.Y * 2;
                                            }
                                            else if (middle_tile.Name.Contains("Desk"))
                                            {
                                                if (middle_tile.Direction == Direction.North ||
                                                    middle_tile.Direction == Direction.South)
                                                {
                                                    middle_tile.Region.Width = Main.Game.TileSize.X * 2;
                                                    middle_tile.Region.Height = Main.Game.TileSize.Y;
                                                }
                                                else if (middle_tile.Direction == Direction.East ||
                                                         middle_tile.Direction == Direction.West)
                                                {
                                                    middle_tile.Region.Width = Main.Game.TileSize.X;
                                                    middle_tile.Region.Height = Main.Game.TileSize.Y * 2;
                                                }
                                            }
                                            else
                                            {
                                                if (middle_tile.Direction == Direction.North ||
                                                    middle_tile.Direction == Direction.South)
                                                {
                                                    middle_tile.Region.Width = Main.Game.TileSize.X;
                                                    middle_tile.Region.Height = Main.Game.TileSize.Y * 2;
                                                }
                                                else if (middle_tile.Direction == Direction.East ||
                                                         middle_tile.Direction == Direction.West)
                                                {
                                                    middle_tile.Region.Width = Main.Game.TileSize.X * 2;
                                                    middle_tile.Region.Height = Main.Game.TileSize.Y;
                                                }
                                            }
                                        }
                                        else
                                        {
                                            middle_tile.Region.Width = Main.Game.TileSize.X;
                                            middle_tile.Region.Height = Main.Game.TileSize.Y;
                                        }
                                    }
                                    else
                                    {
                                        middle_tile.Region.Width = Main.Game.TileSize.X;
                                        middle_tile.Region.Height = Main.Game.TileSize.Y;
                                    }
                                }

                                Tile? top_tile = top_tiles?.GetTile(tile.Location.ToVector2);
                                if (top_tile != null)
                                {
                                    top_tile.Region = tile.Region;
                                }

                                Tile? room_tile = room_tiles?.GetTile(tile.Location.ToVector2);
                                if (room_tile != null)
                                {
                                    room_tile.Region = tile.Region;
                                }

                                Tile? effect_tile = effect_tiles?.GetTile(tile.Location.ToVector3);
                                if (effect_tile != null)
                                {
                                    effect_tile.Region = tile.Region;
                                }

                                Tile? vehicle_tile = vehicle_tiles?.GetTile(tile.Location.ToVector3);
                                if (vehicle_tile != null)
                                {
                                    vehicle_tile.Region = new Region(tile.Region.X - Main.Game.TileSize_X, tile.Region.Y - Main.Game.TileSize_Y,
                                        Main.Game.TileSize_X * 3, Main.Game.TileSize_Y * 3);
                                }

                                Tile? roof_tile = roof_tiles?.GetTile(tile.Location.ToVector2);
                                if (roof_tile != null)
                                {
                                    roof_tile.Region = tile.Region;
                                }

                                foreach (Squad squad in army.Squads)
                                {
                                    if (squad.Name != "Players")
                                    {
                                        foreach (Character character in squad.Characters)
                                        {
                                            if (character.Location != null &&
                                                character.Region != null &&
                                                character.Location.X == tile.Location.X &&
                                                character.Location.Y == tile.Location.Y)
                                            {
                                                character.MoveSpeed = 1;
                                                character.Move_TotalDistance = Main.Game.TileSize.X;

                                                character.Region.X = tile.Region.X;
                                                character.Region.Y = tile.Region.Y;
                                                character.Region.Width = Main.Game.TileSize.X;
                                                character.Region.Height = Main.Game.TileSize.Y;

                                                if (character.Moving &&
                                                    character.Destination != null)
                                                {
                                                    if (character.Destination.Y < character.Location.Y)
                                                    {
                                                        character.Region.Y -= (int)character.Moved;
                                                    }
                                                    else if (character.Destination.X > character.Location.X)
                                                    {
                                                        character.Region.X += (int)character.Moved;
                                                    }
                                                    else if (character.Destination.Y > character.Location.Y)
                                                    {
                                                        character.Region.Y += (int)character.Moved;
                                                    }
                                                    else if (character.Destination.X < character.Location.X)
                                                    {
                                                        character.Region.X -= (int)character.Moved;
                                                    }
                                                }

                                                JobTask? task = character.Job.CurrentTask;
                                                if (task != null)
                                                {
                                                    ProgressBar? taskbar = task.TaskBar;
                                                    if (taskbar != null)
                                                    {
                                                        if (taskbar.Base_Texture != null)
                                                        {
                                                            taskbar.Base_Region = new Region(character.Region.X + (Main.Game.TileSize.X / 8), character.Region.Y + character.Region.Height - (Main.Game.TileSize.Y / 4), Main.Game.TileSize.X - (Main.Game.TileSize.X / 4), Main.Game.TileSize.Y / 8);
                                                            taskbar.Update();
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        public static void CenterToPlayer_OnFrame()
        {
            if (Handler.Player == null ||
                Handler.Player.Region == null ||
                Handler.Player.Location == null ||
                Main.Game == null)
            {
                return;
            }

            Army? characters = CharacterManager.GetArmy("Characters");
            if (characters == null)
            {
                return;
            }

            int center_x = (int)((Main.Game.ScreenWidth / 2) - (Main.Game.TileSize.X / 2));
            int center_y = (int)((Main.Game.ScreenHeight / 2) - (Main.Game.TileSize.Y / 2) - (Main.Game.TileSize.Y * 2));

            float x_diff = center_x - Handler.Player.Region.X;
            float y_diff = center_y - Handler.Player.Region.Y;

            if (x_diff != 0 ||
                y_diff != 0)
            {
                Handler.Player.Region.X += x_diff;
                Handler.Player.Region.Y += y_diff;

                Map? map = WorldUtil.GetMap();

                Layer? middle_tiles = map?.GetLayer("MiddleTiles");
                Layer? vehicle_tiles = map?.GetLayer("VehicleTiles");

                Layer? bottom_tiles = map?.GetLayer("BottomTiles");
                if (bottom_tiles == null)
                {
                    return;
                }

                int count = bottom_tiles.Tiles.Count;
                for (int i = 0; i < count; i++)
                {
                    Tile bottom_tile = bottom_tiles.Tiles[i];
                    if (bottom_tile.Region == null ||
                        bottom_tile.Location == null)
                    {
                        continue;
                    }
                    Region bottom_region = bottom_tile.Region;

                    if (x_diff != 0)
                    {
                        bottom_region.X += x_diff;
                    }

                    if (y_diff != 0)
                    {
                        bottom_region.Y += y_diff;
                    }

                    Tile? middle_tile = middle_tiles?.GetTile(bottom_tile.Location.ToVector2);
                    if (middle_tile?.Region != null)
                    {
                        Region middle_region = middle_tile.Region;

                        if (x_diff != 0)
                        {
                            middle_region.X += x_diff;
                        }

                        if (y_diff != 0)
                        {
                            middle_region.Y += y_diff;
                        }
                    }

                    Tile? vehicle_tile = vehicle_tiles?.GetTile(bottom_tile.Location.ToVector3);
                    if (vehicle_tile?.Region != null)
                    {
                        Region vehicle_region = vehicle_tile.Region;

                        if (x_diff != 0)
                        {
                            vehicle_region.X += x_diff;
                        }

                        if (y_diff != 0)
                        {
                            vehicle_region.Y += y_diff;
                        }
                    }
                }

                int squadCount = characters.Squads.Count;
                for (int s = 0; s < squadCount; s++)
                {
                    Squad squad = characters.Squads[s];

                    int charCount = squad.Characters.Count;
                    for (int c = 0; c < charCount; c++)
                    {
                        Character character = squad.Characters[c];
                        if (character.Type != "Player" &&
                            character.Region != null)
                        {
                            character.Region.X += x_diff;
                            character.Region.Y += y_diff;

                            JobTask? task = character.Job.CurrentTask;
                            if (task != null)
                            {
                                ProgressBar? taskbar = task.TaskBar;
                                if (taskbar != null)
                                {
                                    if (taskbar.Base_Region != null)
                                    {
                                        taskbar.Base_Region.X += x_diff;
                                        taskbar.Base_Region.Y += y_diff;
                                        taskbar.Update();
                                    }
                                }

                                if (task.SubTasks.Count > 0)
                                {
                                    JobTask subTask = task.SubTasks[0];

                                    ProgressBar? subTaskbar = subTask.TaskBar;
                                    if (subTaskbar != null)
                                    {
                                        if (subTaskbar.Base_Region != null)
                                        {
                                            subTaskbar.Base_Region.X += x_diff;
                                            subTaskbar.Base_Region.Y += y_diff;
                                            subTaskbar.Update();
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        public static void Examine(Menu? menu, string? text)
        {
            if (Main.Game == null ||
                InputManager.Mouse == null)
            {
                return;
            }

            Label? examine = menu?.GetLabel("Examine");
            if (examine == null)
            {
                return;
            }

            examine.Text = text;

            int width = (int)(Main.Game.MenuSize_X * 4);
            int height = (int)Main.Game.MenuSize_X;

            int X = InputManager.Mouse.X - (width / 2);
            if (X < 0)
            {
                X = 0;
            }
            else if (X > Main.Game.Resolution.X - width)
            {
                X = Main.Game.Resolution.X - width;
            }

            int Y = InputManager.Mouse.Y + 20;
            if (Y < 0)
            {
                Y = 0;
            }
            else if (Y > Main.Game.Resolution.Y - height)
            {
                Y = Main.Game.Resolution.Y - height;
            }

            examine.Region = new Region(X, Y, width, height);
            examine.Visible = true;
        }

        public static void AddMessage(string message)
        {
            if (TimeManager.Now == null)
            {
                return;
            }

            int NewHours = (int)TimeManager.Now.Hours;
            string am_pm = " AM";

            if (NewHours > 12)
            {
                NewHours -= 12;
                am_pm = " PM";
            }
            else if (NewHours == 0)
            {
                NewHours = 12;
            }
            else if (NewHours == 12)
            {
                am_pm = " PM";
            }

            string months = TimeManager.Now.Months >= 10 ? TimeManager.Now.Months.ToString() : "0" + TimeManager.Now.Months.ToString();
            string days = TimeManager.Now.Days >= 10 ? TimeManager.Now.Days.ToString() : "0" + TimeManager.Now.Days.ToString();
            string hours = NewHours >= 10 ? NewHours.ToString() : "0" + NewHours.ToString();
            string minutes = TimeManager.Now.Minutes >= 10 ? TimeManager.Now.Minutes.ToString() : "0" + TimeManager.Now.Minutes.ToString();
            string seconds = TimeManager.Now.Seconds >= 10 ? TimeManager.Now.Seconds.ToString() : "0" + TimeManager.Now.Seconds.ToString();

            string datestamp = months + "/" + days + "/" + TimeManager.Now.TotalYears.ToString();
            string timestamp = hours + ":" + minutes + ":" + seconds + am_pm;

            List<string> messages = [];
            int max_length = 98;

            string full_message = datestamp + " " + timestamp + ": " + message;
            if (full_message.Length > max_length)
            {
                for (int m = 0; m < full_message.Length; m++)
                {
                    int index_break = 0;
                    for (int i = max_length; i > 0; i--)
                    {
                        if (full_message[i] == ' ')
                        {
                            index_break = i;
                            break;
                        }
                    }

                    string message_part = full_message.Substring(0, index_break);
                    messages.Add(message_part);

                    full_message = full_message.Remove(0, index_break);
                    m = 0;

                    if (full_message.Length < max_length)
                    {
                        messages.Add(full_message);
                        break;
                    }
                }
            }
            else
            {
                messages.Add(full_message);
            }

            foreach (string new_message in messages)
            {
                Handler.Messages.Add(new_message);
            }

            Menu? UI = MenuManager.GetMenu("UI");
            if (UI != null)
            {
                int start = 0;
                if (Handler.Messages.Count >= Handler.MessageMax)
                {
                    start = Handler.Messages.Count - Handler.MessageMax;
                }

                int end = Handler.Messages.Count;

                for (int i = start; i < end; i++)
                {
                    int message_num = (i + Handler.MessageMax) - Handler.Messages.Count;

                    Label? label = UI.GetLabel("Message" + message_num.ToString());
                    if (label != null)
                    {
                        if (Handler.Messages.Count >= i + 1)
                        {
                            label.Text = Handler.Messages[i];
                        }
                        else
                        {
                            label.Text = "";
                        }
                    }
                }
            }
        }

        public static void Toggle_MainMenu()
        {
            if (Main.Game == null)
            {
                return;
            }

            Menu? menu = MenuManager.GetMenu("Main");
            if (menu == null)
            {
                return;
            }

            if (Main.Game.GameStarted)
            {
                Picture? background = menu.GetPicture("Background");
                if (background != null)
                {
                    background.Visible = true;
                }

                Button? back = menu.GetButton("Back");
                if (back != null)
                {
                    back.Visible = true;
                }

                Button? play = menu.GetButton("Play");
                if (play != null)
                {
                    play.Visible = false;
                }

                Button? mapEditor = menu.GetButton("MapEditor");
                if (mapEditor != null)
                {
                    mapEditor.Visible = false;
                }

                Button? main = menu.GetButton("Main");
                if (main != null)
                {
                    main.Visible = true;
                }

                Button? exit = menu.GetButton("Exit");
                if (exit != null)
                {
                    exit.Visible = false;
                }
            }
            else
            {
                Picture? background = menu.GetPicture("Background");
                if (background != null)
                {
                    background.Visible = false;
                }

                Button? back = menu.GetButton("Back");
                if (back != null)
                {
                    back.Visible = false;
                }

                Button? play = menu.GetButton("Play");
                if (play != null)
                {
                    play.Visible = true;
                }

                Button? mapEditor = menu.GetButton("MapEditor");
                if (mapEditor != null)
                {
                    mapEditor.Visible = true;
                }

                Button? main = menu.GetButton("Main");
                if (main != null)
                {
                    main.Visible = false;
                }

                Button? exit = menu.GetButton("Exit");
                if (exit != null)
                {
                    exit.Visible = true;
                }
            }
        }

        public static bool MouseOnPixel(Picture picture)
        {
            if (InputManager.Mouse == null)
            {
                return false;
            }

            Texture2D? texture = picture.Texture;
            if (texture == null ||
                picture.Region == null ||
                picture.Texture == null)
            {
                return false;
            }

            Color[] colors = new Color[texture.Width * texture.Height];
            texture.GetData(colors);

            int x = (int)((InputManager.Mouse.X - picture.Region.X) / ((float)picture.Region.Width / picture.Texture.Width));
            int y = (int)((InputManager.Mouse.Y - picture.Region.Y) / ((float)picture.Region.Height / picture.Texture.Height));

            int index = (texture.Width * y) + x;
            if (index >= 0 && index < colors.Length)
            {
                Color check_color = colors[index];

                if (check_color != new Color(0, 0, 0, 0))
                {
                    return true;
                }
            }

            return false;
        }

        public static void ResetHover(Picture picture)
        {
            Texture2D? texture = picture.Texture;
            if (texture == null)
            {
                return;
            }

            Color[] colors = new Color[texture.Width * texture.Height];
            texture.GetData(colors);

            for (int i = 0; i < colors.Length; i++)
            {
                Color color = colors[i];
                if (color.R == 254 &&
                    color.G == 254 &&
                    color.B == 254 &&
                    color.A == 255)
                {
                    colors[i] = new Color(0, 0, 0, 255);
                }
            }

            texture.SetData(colors);
            picture.Value = 0;
        }

        public static void Texture_ChangeColor(Picture picture, Color new_color)
        {
            Texture2D? texture = picture.Texture;
            if (texture == null)
            {
                return;
            }

            Color[] colors = new Color[texture.Width * texture.Height];
            texture.GetData(colors);

            for (int i = 0; i < colors.Length; i++)
            {
                Color color = colors[i];
                if (color.R == 0 &&
                    color.G == 0 &&
                    color.B == 0)
                {
                    //Reserved black
                    //Do nothing
                }
                else if (color.R == 254 &&
                         color.G == 254 &&
                         color.B == 254)
                {
                    //Reserved white
                    //Do nothing
                }
                else
                {
                    colors[i] = new_color;
                }
            }

            texture.SetData(colors);
        }

        public static string DetectKeyPresses(InputBox input, string name)
        {
            StringBuilder sb = new();
            sb.Append(name);

            if (InputManager.KeyPressed("Back"))
            {
                if (sb.Length > 0)
                {
                    sb.Remove(sb.Length - 1, 1);
                }
            }
            else
            {
                bool ok = true;
                if (sb.Length > 0)
                {
                    if (sb.Length == input.MaxLength)
                    {
                        ok = false;
                    }
                }

                if (ok)
                {
                    bool found = false;

                    if (found == false)
                    {
                        bool upper = false;
                        if (InputManager.KeyDown("LeftShift") ||
                            InputManager.KeyDown("RightShift"))
                        {
                            upper = true;
                        }

                        if (InputManager.KeyPressed("Space"))
                        {
                            found = true;
                            sb.Append(' ');
                        }

                        if (!found)
                        {
                            for (int i = 0; i < 10; i++)
                            {
                                if (InputManager.KeyPressed("D" + i))
                                {
                                    found = true;
                                    sb.Append(i);
                                    break;
                                }
                            }
                        }

                        if (!found)
                        {
                            for (char c = 'A'; c <= 'Z'; c++)
                            {
                                if (InputManager.KeyPressed(c.ToString()))
                                {
                                    if (upper)
                                    {
                                        sb.Append(c);
                                    }
                                    else
                                    {
                                        sb.Append(c.ToString().ToLower());
                                    }

                                    break;
                                }
                            }
                        }
                    }
                }
            }

            return sb.ToString();
        }

        public static Color ColorFromName(string? name)
        {
            if (name == "Black")
            {
                return new Color(16, 16, 16, 255);
            }
            else if (name == "Blue")
            {
                return Color.Blue;
            }
            else if (name == "Brown")
            {
                return new Color(95, 80, 80, 255);
            }
            else if (name == "Cyan")
            {
                return Color.Cyan;
            }
            else if (name == "Green")
            {
                return Color.Green;
            }
            else if (name == "Grey")
            {
                return new Color(80, 80, 80, 255);
            }
            else if (name == "Orange")
            {
                return new Color(230, 102, 0, 255);
            }
            else if (name == "Pink")
            {
                return new Color(255, 143, 255, 255);
            }
            else if (name == "Purple")
            {
                return new Color(97, 62, 110, 255);
            }
            else if (name == "Red")
            {
                return new Color(189, 0, 0, 255);
            }
            else if (name == "White" ||
                     name == "Default")
            {
                return Color.White;
            }
            else if (name == "Yellow")
            {
                return Color.Yellow;
            }
            else if (name == "Blonde")
            {
                return new Color(255, 255, 140, 255);
            }
            else
            {
                return Color.Transparent;
            }
        }

        public static bool NameStartsWithVowel(string? name)
        {
            if (name == null)
            {
                return false;
            }

            if (name[0] == 'A' ||
                name[0] == 'E' ||
                name[0] == 'I' ||
                name[0] == 'O' ||
                name[0] == 'U')
            {
                return true;
            }

            return false;
        }

        public static string SecondsToTime(float seconds)
        {
            float hours = seconds / 60 / 60;
            float minutes = (hours - (int)hours) * 60;
            float secs = (minutes - (int)minutes) * 60;

            string hours_str = (hours >= 10) ? ((int)hours).ToString() : ("0" + ((int)hours));
            string minutes_str = (minutes >= 10) ? ((int)minutes).ToString() : ("0" + ((int)minutes));
            string seconds_str = (secs >= 10) ? ((int)secs).ToString() : ("0" + ((int)secs));

            return hours_str + ":" + minutes_str + ":" + seconds_str;
        }

        public static List<Color> CopyTexture(Color[] colors, int width, int x, int y, int new_width, int new_height)
        {
            List<Color> new_data = [];
            for (int Y = y; Y < y + new_height; Y++)
            {
                for (int X = x; X < x + new_width; X++)
                {
                    Color current = colors[(Y * width) + X];
                    new_data.Add(current);
                }
            }

            return new_data;
        }

        public static void ParseAutoTile(string base_texture, string type)
        {
            Texture2D? original = Handler.GetTexture(base_texture);
            if (original != null)
            {
                int width = original.Width;
                int height = original.Height;

                Color[] data = new Color[width * height];
                original.GetData(data);

                if (data.Length > 0)
                {
                    List<Rectangle> list = [];

                    int single = width / 3;
                    int half = single / 2;
                    int twice = single * 2;
                    int triple = single * 3;

                    int single_plus_half = single + half;
                    int twice_plus_half = twice + half;
                    int triple_plus_half = triple + half;

                    #region Island

                    list.Add(new Rectangle(0, 0, single, single));
                    CreateTile(type, type + "_Island", data, width, single, half, list);

                    #endregion

                    #region Cross

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, single, single));
                    CreateTile(type, type + "_Cross", data, width, single, half, list);

                    #endregion

                    #region Open

                    list.Clear();
                    list.Add(new Rectangle(single, twice, single, single));
                    CreateTile(type, type + "_Open", data, width, single, half, list);

                    #endregion

                    #region WE

                    list.Clear();
                    list.Add(new Rectangle(single, single, single, half));
                    list.Add(new Rectangle(single, triple_plus_half, single, half));
                    CreateTile(type, type + "_WE", data, width, single, half, list);

                    #endregion

                    #region NS

                    list.Clear();
                    list.Add(new Rectangle(0, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, twice, half, 1));
                    CreateTile(type, type + "_NS", data, width, single, half, list);

                    #endregion

                    #region End_N

                    list.Clear();
                    list.Add(new Rectangle(0, single, half, 1));
                    list.Add(new Rectangle(twice_plus_half, single, half, 1));
                    list.Add(new Rectangle(0, twice_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, twice_plus_half, half, 1));
                    CreateTile(type, type + "_End_N", data, width, single, half, list);

                    #endregion

                    #region End_E

                    list.Clear();
                    list.Add(new Rectangle(single, single, half, 1));
                    list.Add(new Rectangle(twice_plus_half, single, half, 1));
                    list.Add(new Rectangle(single, triple_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, triple_plus_half, half, 1));
                    CreateTile(type, type + "_End_E", data, width, single, half, list);

                    #endregion

                    #region End_S

                    list.Clear();
                    list.Add(new Rectangle(0, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, twice, half, 1));
                    list.Add(new Rectangle(0, triple_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, triple_plus_half, half, 1));
                    CreateTile(type, type + "_End_S", data, width, single, half, list);

                    #endregion

                    #region End_W

                    list.Clear();
                    list.Add(new Rectangle(0, single, half, 1));
                    list.Add(new Rectangle(single_plus_half, single, half, 1));
                    list.Add(new Rectangle(0, triple_plus_half, half, 1));
                    list.Add(new Rectangle(single_plus_half, triple_plus_half, half, 1));
                    CreateTile(type, type + "_End_W", data, width, single, half, list);

                    #endregion

                    #region Corner_NE

                    list.Clear();
                    list.Add(new Rectangle(twice, single, single, half));
                    list.Add(new Rectangle(twice, half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, single_plus_half, half, 1));

                    CreateTile(type, type + "_Corner_NE", data, width, single, half, list);

                    #endregion

                    #region Corner_NW

                    list.Clear();
                    list.Add(new Rectangle(0, single, single, half));
                    list.Add(new Rectangle(0, single_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, half, half, 1));
                    CreateTile(type, type + "_Corner_NW", data, width, single, half, list);

                    #endregion

                    #region Corner_SE

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, half, 1));
                    list.Add(new Rectangle(twice_plus_half, triple, half, 1));
                    list.Add(new Rectangle(twice, triple_plus_half, single, half));
                    CreateTile(type, type + "_Corner_SE", data, width, single, half, list);

                    #endregion

                    #region Corner_SW

                    list.Clear();
                    list.Add(new Rectangle(0, triple, half, 1));
                    list.Add(new Rectangle(twice_plus_half, 0, half, 1));
                    list.Add(new Rectangle(0, triple_plus_half, single, half));
                    CreateTile(type, type + "_Corner_SW", data, width, single, half, list);

                    #endregion

                    #region TSection_W

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, half, 1));
                    list.Add(new Rectangle(twice_plus_half, twice, half, 1));
                    CreateTile(type, type + "_TSection_W", data, width, single, half, list);

                    #endregion

                    #region TSection_E

                    list.Clear();
                    list.Add(new Rectangle(0, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, 0, half, 1));
                    CreateTile(type, type + "_TSection_E", data, width, single, half, list);

                    #endregion

                    #region TSection_N

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, single, half));
                    list.Add(new Rectangle(single, triple_plus_half, single, half));
                    CreateTile(type, type + "_TSection_N", data, width, single, half, list);

                    #endregion

                    #region TSection_S

                    list.Clear();
                    list.Add(new Rectangle(single, single, single, half));
                    list.Add(new Rectangle(twice, half, single, half));
                    CreateTile(type, type + "_TSection_S", data, width, single, half, list);

                    #endregion

                    #region Open_N

                    list.Clear();
                    list.Add(new Rectangle(single, triple, single, single));
                    CreateTile(type, type + "_Open_N", data, width, single, half, list);

                    #endregion

                    #region Open_E

                    list.Clear();
                    list.Add(new Rectangle(0, twice, single, single));
                    CreateTile(type, type + "_Open_E", data, width, single, half, list);

                    #endregion

                    #region Open_S

                    list.Clear();
                    list.Add(new Rectangle(single, single, single, single));
                    CreateTile(type, type + "_Open_S", data, width, single, half, list);

                    #endregion

                    #region Open_W

                    list.Clear();
                    list.Add(new Rectangle(twice, twice, single, single));
                    CreateTile(type, type + "_Open_W", data, width, single, half, list);

                    #endregion

                    #region Open_NE

                    list.Clear();
                    list.Add(new Rectangle(single, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, 0, half, 1));
                    list.Add(new Rectangle(single, twice_plus_half, single, half));
                    CreateTile(type, type + "_Open_NE", data, width, single, half, list);

                    #endregion

                    #region Open_NW

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice, half, 1));
                    list.Add(new Rectangle(single, twice_plus_half, single, half));
                    CreateTile(type, type + "_Open_NW", data, width, single, half, list);

                    #endregion

                    #region Open_SE

                    list.Clear();
                    list.Add(new Rectangle(single, twice, single, half));
                    list.Add(new Rectangle(single, twice_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, half, half, 1));
                    CreateTile(type, type + "_Open_SE", data, width, single, half, list);

                    #endregion

                    #region Open_SW

                    list.Clear();
                    list.Add(new Rectangle(single, twice, single, half));
                    list.Add(new Rectangle(twice, half, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice_plus_half, half, 1));
                    CreateTile(type, type + "_Open_SW", data, width, single, half, list);

                    #endregion

                    #region Open_NW_SE

                    list.Clear();
                    list.Add(new Rectangle(single, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, 0, half, 1));
                    list.Add(new Rectangle(twice, half, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice_plus_half, half, 1));
                    CreateTile(type, type + "_Open_NW_SE", data, width, single, half, list);

                    #endregion

                    #region Open_SW_NE

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice, half, 1));
                    list.Add(new Rectangle(single, twice_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, half, half, 1));
                    CreateTile(type, type + "_Open_SW_NE", data, width, single, half, list);

                    #endregion

                    #region OpenCorner_NE

                    list.Clear();
                    list.Add(new Rectangle(twice, single, single, single));
                    CreateTile(type, type + "_OpenCorner_NE", data, width, single, half, list);

                    #endregion

                    #region OpenCorner_NW

                    list.Clear();
                    list.Add(new Rectangle(0, single, single, single));
                    CreateTile(type, type + "_OpenCorner_NW", data, width, single, half, list);

                    #endregion

                    #region OpenCorner_SE

                    list.Clear();
                    list.Add(new Rectangle(twice, triple, single, single));
                    CreateTile(type, type + "_OpenCorner_SE", data, width, single, half, list);

                    #endregion

                    #region OpenCorner_SW

                    list.Clear();
                    list.Add(new Rectangle(0, triple, single, single));
                    CreateTile(type, type + "_OpenCorner_SW", data, width, single, half, list);

                    #endregion

                    #region OpenCross_NE

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice, half, 1));
                    list.Add(new Rectangle(twice, half, single, half));
                    CreateTile(type, type + "_OpenCross_NE", data, width, single, half, list);

                    #endregion

                    #region OpenCross_NW

                    list.Clear();
                    list.Add(new Rectangle(single, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, 0, half, 1));
                    list.Add(new Rectangle(twice, half, single, half));
                    CreateTile(type, type + "_OpenCross_NW", data, width, single, half, list);

                    #endregion

                    #region OpenCross_SE

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, single, half));
                    list.Add(new Rectangle(twice, half, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice_plus_half, half, 1));
                    CreateTile(type, type + "_OpenCross_SE", data, width, single, half, list);

                    #endregion

                    #region OpenCross_SW

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, single, half));
                    list.Add(new Rectangle(single, twice_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, half, half, 1));
                    CreateTile(type, type + "_OpenCross_SW", data, width, single, half, list);

                    #endregion

                    #region OpenT_N

                    list.Clear();
                    list.Add(new Rectangle(single, twice, single, half));
                    list.Add(new Rectangle(twice, half, single, half));
                    CreateTile(type, type + "_OpenT_N", data, width, single, half, list);

                    #endregion

                    #region OpenT_E

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice, half, 1));
                    list.Add(new Rectangle(twice, half, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice_plus_half, half, 1));
                    CreateTile(type, type + "_OpenT_E", data, width, single, half, list);

                    #endregion

                    #region OpenT_S

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, single, half));
                    list.Add(new Rectangle(single, twice_plus_half, single, half));
                    CreateTile(type, type + "_OpenT_S", data, width, single, half, list);

                    #endregion

                    #region OpenT_W

                    list.Clear();
                    list.Add(new Rectangle(single, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, 0, half, 1));
                    list.Add(new Rectangle(single, twice_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, half, half, 1));
                    CreateTile(type, type + "_OpenT_W", data, width, single, half, list);

                    #endregion

                    #region OpenT_EN

                    list.Clear();
                    list.Add(new Rectangle(0, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, 0, half, 1));
                    list.Add(new Rectangle(0, twice_plus_half, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice_plus_half, half, 1));
                    CreateTile(type, type + "_OpenT_EN", data, width, single, half, list);

                    #endregion

                    #region OpenT_ES

                    list.Clear();
                    list.Add(new Rectangle(0, twice, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice, half, 1));
                    list.Add(new Rectangle(0, twice_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, half, half, 1));
                    CreateTile(type, type + "_OpenT_ES", data, width, single, half, list);

                    #endregion

                    #region OpenT_NE

                    list.Clear();
                    list.Add(new Rectangle(single, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, 0, half, 1));
                    list.Add(new Rectangle(single, triple_plus_half, single, half));
                    CreateTile(type, type + "_OpenT_NE", data, width, single, half, list);

                    #endregion

                    #region OpenT_NW

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice, half, 1));
                    list.Add(new Rectangle(single, triple_plus_half, single, half));
                    CreateTile(type, type + "_OpenT_NW", data, width, single, half, list);

                    #endregion

                    #region OpenT_SE

                    list.Clear();
                    list.Add(new Rectangle(single, single, single, half));
                    list.Add(new Rectangle(single, twice_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, half, half, 1));
                    CreateTile(type, type + "_OpenT_SE", data, width, single, half, list);

                    #endregion

                    #region OpenT_SW

                    list.Clear();
                    list.Add(new Rectangle(single, single, single, half));
                    list.Add(new Rectangle(twice, half, half, 1));
                    list.Add(new Rectangle(single_plus_half, twice_plus_half, half, 1));
                    CreateTile(type, type + "_OpenT_SW", data, width, single, half, list);

                    #endregion

                    #region OpenT_WN

                    list.Clear();
                    list.Add(new Rectangle(twice, 0, half, 1));
                    list.Add(new Rectangle(twice_plus_half, twice, half, 1));
                    list.Add(new Rectangle(single, twice_plus_half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, twice_plus_half, half, 1));
                    CreateTile(type, type + "_OpenT_WN", data, width, single, half, list);

                    #endregion

                    #region OpenT_WS

                    list.Clear();
                    list.Add(new Rectangle(single, twice, half, 1));
                    list.Add(new Rectangle(twice_plus_half, twice, half, 1));
                    list.Add(new Rectangle(twice, half, half, 1));
                    list.Add(new Rectangle(twice_plus_half, twice_plus_half, half, 1));
                    CreateTile(type, type + "_OpenT_WS", data, width, single, half, list);

                    #endregion
                }
            }
        }

        private static void CreateTile(string type, string name, Color[] data, int width, int single, int half, List<Rectangle> list)
        {
            Texture2D? new_texture = null;

            if (Main.Game?.GraphicsManager == null)
            {
                return;
            }

            if (list.Count > 0)
            {
                new_texture = new(Main.Game.GraphicsManager.GraphicsDevice, single, single)
                {
                    Name = name
                };

                List<Color> colors = [];

                if (list[0].Width == single)
                {
                    if (list[0].Height == single)
                    {
                        colors.AddRange(CopyTexture(data, width, list[0].X, list[0].Y, list[0].Width, list[0].Height));
                    }
                    else if (list[0].Height == half)
                    {
                        if (list.Count == 2)
                        {
                            colors.AddRange(CopyTexture(data, width, list[0].X, list[0].Y, list[0].Width, list[0].Height));
                            colors.AddRange(CopyTexture(data, width, list[1].X, list[1].Y, list[1].Width, list[1].Height));
                        }
                        else if (list.Count > 2)
                        {
                            colors.AddRange(CopyTexture(data, width, list[0].X, list[0].Y, list[0].Width, list[0].Height));

                            for (int i = 0; i < half; i++)
                            {
                                colors.AddRange(CopyTexture(data, width, list[1].X, i + list[1].Y, list[1].Width, list[1].Height));
                                colors.AddRange(CopyTexture(data, width, list[2].X, i + list[2].Y, list[2].Width, list[2].Height));
                            }
                        }
                    }
                }
                else if (list[0].Width == half &&
                         list[0].Height == 1)
                {
                    if (list.Count == 2)
                    {
                        for (int i = 0; i < single; i++)
                        {
                            colors.AddRange(CopyTexture(data, width, list[0].X, i + list[0].Y, list[0].Width, list[0].Height));
                            colors.AddRange(CopyTexture(data, width, list[1].X, i + list[1].Y, list[1].Width, list[1].Height));
                        }
                    }
                    else if (list.Count == 3)
                    {
                        for (int i = 0; i < half; i++)
                        {
                            colors.AddRange(CopyTexture(data, width, list[0].X, i + list[0].Y, list[0].Width, list[0].Height));
                            colors.AddRange(CopyTexture(data, width, list[1].X, i + list[1].Y, list[1].Width, list[1].Height));
                        }

                        colors.AddRange(CopyTexture(data, width, list[2].X, list[2].Y, list[2].Width, list[2].Height));
                    }
                    else if (list.Count == 4)
                    {
                        for (int i = 0; i < half; i++)
                        {
                            colors.AddRange(CopyTexture(data, width, list[0].X, i + list[0].Y, list[0].Width, list[0].Height));
                            colors.AddRange(CopyTexture(data, width, list[1].X, i + list[1].Y, list[1].Width, list[1].Height));
                        }

                        for (int i = 0; i < half; i++)
                        {
                            colors.AddRange(CopyTexture(data, width, list[2].X, i + list[2].Y, list[2].Width, list[2].Height));
                            colors.AddRange(CopyTexture(data, width, list[3].X, i + list[3].Y, list[3].Width, list[3].Height));
                        }
                    }
                }

                if (colors.Count > 0)
                {
                    new_texture.SetData(colors.ToArray());
                }
            }

            if (new_texture != null)
            {
                AssetManager.Textures.Add(name, new_texture);
            }
        }
    }
}
