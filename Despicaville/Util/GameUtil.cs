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

                    bottom_tile.Region.X += x_diff;
                    bottom_tile.Region.Y += y_diff;

                    Tile? middle_tile = middle_tiles?.GetTile(bottom_tile.Location.ToVector2);
                    if (middle_tile?.Region != null)
                    {
                        middle_tile.Region.X += x_diff;
                        middle_tile.Region.Y += y_diff;
                    }

                    Tile? vehicle_tile = vehicle_tiles?.GetTile(bottom_tile.Location.ToVector3);
                    if (vehicle_tile?.Region != null)
                    {
                        vehicle_tile.Region.X += x_diff;
                        vehicle_tile.Region.Y += y_diff;

                        PoliceLights_Update(vehicle_tile);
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

        public static void PoliceLights_TurnOn(Tile vehicle)
        {
            if (Main.Game == null ||
                vehicle.Region == null)
            {
                return;
            }

            vehicle.IsLightSource = true;
            vehicle.Layer = new Layer();

            switch (vehicle.Direction)
            {
                case Direction.North:
                    Tile red_light_north = new()
                    {
                        Name = "Red",
                        Type = "PoliceLights_" + vehicle.ID,
                        Region = new Region(vehicle.Region.X, vehicle.Region.Y + Main.Game.TileSize_Y + (Main.Game.TileSize_Y / 2), 0, 0),
                        LightColor = new Color(255, 0, 0, 255),
                        IsLightSource = true
                    };
                    
                    Tile blue_light_north = new()
                    {
                        Name = "Blue",
                        Type = "PoliceLights_" + vehicle.ID,
                        Region = new Region(vehicle.Region.X + (Main.Game.TileSize_X * 2), vehicle.Region.Y + Main.Game.TileSize_Y + (Main.Game.TileSize_Y / 2), 0, 0),
                        LightColor = new Color(0, 0, 255, 255),
                        IsLightSource = true
                    };

                    vehicle.Layer.Tiles.Add(red_light_north);
                    vehicle.Layer.Tiles.Add(blue_light_north);

                    Handler.dynamic_lights.Add(red_light_north);
                    Handler.dynamic_lights.Add(blue_light_north);
                    break;

                case Direction.East:
                    Tile red_light_east = new()
                    {
                        Name = "Red",
                        Type = "PoliceLights_" + vehicle.ID,
                        Region = new Region(vehicle.Region.X + (Main.Game.TileSize_X / 2), vehicle.Region.Y, 0, 0),
                        LightColor = new Color(255, 0, 0, 255),
                        IsLightSource = true
                    };
                    
                    Tile blue_light_east = new()
                    {
                        Name = "Blue",
                        Type = "PoliceLights_" + vehicle.ID,
                        Region = new Region(vehicle.Region.X + (Main.Game.TileSize_X / 2), vehicle.Region.Y + (Main.Game.TileSize_Y * 2), 0, 0),
                        LightColor = new Color(0, 0, 255, 255),
                        IsLightSource = true
                    };

                    vehicle.Layer.Tiles.Add(red_light_east);
                    vehicle.Layer.Tiles.Add(blue_light_east);

                    Handler.dynamic_lights.Add(red_light_east);
                    Handler.dynamic_lights.Add(blue_light_east);
                    break;

                case Direction.South:
                    Tile red_light_south = new()
                    {
                        Name = "Red",
                        Type = "PoliceLights_" + vehicle.ID,
                        Region = new Region(vehicle.Region.X + (Main.Game.TileSize_X * 2), vehicle.Region.Y + (Main.Game.TileSize_Y / 2), 0, 0),
                        LightColor = new Color(255, 0, 0, 255),
                        IsLightSource = true
                    };

                    Tile blue_light_south = new()
                    {
                        Name = "Blue",
                        Type = "PoliceLights_" + vehicle.ID,
                        Region = new Region(vehicle.Region.X, vehicle.Region.Y + (Main.Game.TileSize_Y / 2), 0, 0),
                        LightColor = new Color(0, 0, 255, 255),
                        IsLightSource = true
                    };

                    vehicle.Layer.Tiles.Add(red_light_south);
                    vehicle.Layer.Tiles.Add(blue_light_south);

                    Handler.dynamic_lights.Add(red_light_south);
                    Handler.dynamic_lights.Add(blue_light_south);
                    break;

                case Direction.West:
                    Tile red_light_west = new()
                    {
                        Name = "Red",
                        Type = "PoliceLights_" + vehicle.ID,
                        Region = new Region(vehicle.Region.X + Main.Game.TileSize_X + (Main.Game.TileSize_X / 2), vehicle.Region.Y + (Main.Game.TileSize_Y * 2), 0, 0),
                        LightColor = new Color(255, 0, 0, 255),
                        IsLightSource = true
                    };

                    Tile blue_light_west = new()
                    {
                        Name = "Blue",
                        Type = "PoliceLights_" + vehicle.ID,
                        Region = new Region(vehicle.Region.X + Main.Game.TileSize_X + (Main.Game.TileSize_X / 2), vehicle.Region.Y, 0, 0),
                        LightColor = new Color(0, 0, 255, 255),
                        IsLightSource = true
                    };

                    vehicle.Layer.Tiles.Add(red_light_west);
                    vehicle.Layer.Tiles.Add(blue_light_west);

                    Handler.dynamic_lights.Add(red_light_west);
                    Handler.dynamic_lights.Add(blue_light_west);
                    break;
            }
        }

        public static void PoliceLights_TurnOff(Tile vehicle)
        {
            vehicle.IsLightSource = false;
            vehicle.Layer = new Layer();

            for (int i = 0; i < Handler.dynamic_lights.Count; i++)
            {
                Tile dynamic_light = Handler.dynamic_lights[i];
                if (dynamic_light.Type == "PoliceLights_" + vehicle.ID)
                {
                    Handler.dynamic_lights.Remove(dynamic_light);
                    i--;
                }
            }
        }

        public static void PoliceLights_Update(Tile vehicle)
        {
            if (Main.Game == null ||
                vehicle.Region == null ||
                vehicle.Layer == null)
            {
                return;
            }

            Tile? red_light = null;
            Tile? blue_light = null;

            int count = vehicle.Layer.Tiles.Count;
            for (int i = 0; i < count; i++)
            {
                Tile light = vehicle.Layer.Tiles[i];
                if (light.Name == "Red")
                {
                    red_light = light;
                }
                else if (light.Name == "Blue")
                {
                    blue_light = light;
                }
            }

            switch (vehicle.Direction)
            {
                case Direction.North:
                    if (red_light != null)
                    {
                        red_light.Region = new Region(vehicle.Region.X, vehicle.Region.Y + Main.Game.TileSize_Y + (Main.Game.TileSize_Y / 2), 0, 0);
                    }
                    if (blue_light != null)
                    {
                        blue_light.Region = new Region(vehicle.Region.X + (Main.Game.TileSize_X * 2), vehicle.Region.Y + Main.Game.TileSize_Y + (Main.Game.TileSize_Y / 2), 0, 0);
                    }
                    break;

                case Direction.East:
                    if (red_light != null)
                    {
                        red_light.Region = new Region(vehicle.Region.X + (Main.Game.TileSize_X / 2), vehicle.Region.Y, 0, 0);
                    }
                    if (blue_light != null)
                    {
                        blue_light.Region = new Region(vehicle.Region.X + (Main.Game.TileSize_X / 2), vehicle.Region.Y + (Main.Game.TileSize_Y * 2), 0, 0);
                    }
                    break;

                case Direction.South:
                    if (red_light != null)
                    {
                        red_light.Region = new Region(vehicle.Region.X + (Main.Game.TileSize_X * 2), vehicle.Region.Y + (Main.Game.TileSize_Y / 2), 0, 0);
                    }
                    if (blue_light != null)
                    {
                        blue_light.Region = new Region(vehicle.Region.X, vehicle.Region.Y + (Main.Game.TileSize_Y / 2), 0, 0);
                    }
                    break;

                case Direction.West:
                    if (red_light != null)
                    {
                        red_light.Region = new Region(vehicle.Region.X + Main.Game.TileSize_X + (Main.Game.TileSize_X / 2), vehicle.Region.Y + (Main.Game.TileSize_Y * 2), 0, 0);
                    }
                    if (blue_light != null)
                    {
                        blue_light.Region = new Region(vehicle.Region.X + Main.Game.TileSize_X + (Main.Game.TileSize_X / 2), vehicle.Region.Y, 0, 0);
                    }
                    break;
            }
        }
    }
}
