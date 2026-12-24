using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OP_Engine.Controls;
using OP_Engine.Enums;
using OP_Engine.Inventories;
using OP_Engine.Menus;
using OP_Engine.Scenes;
using OP_Engine.Sounds;
using OP_Engine.Tiles;
using OP_Engine.Utility;

namespace Despicaville.Util
{
    public static class ModUtil
    {
        #region Variables

        private static List<FileInfo> Sounds = [];
        private static List<FileInfo> Items = [];
        private static List<FileInfo> Maps = [];
        private static List<FileInfo> Furniture = [];

        #endregion

        public static void LoadMods()
        {
            Sounds.Clear();
            Items.Clear();
            Maps.Clear();
            Furniture.Clear();

            WorldGen.Blocks.Clear();
            Handler.Furniture.Clear();

            DirectoryInfo modsBaseDir = new(AssetManager.Directories["Mods"]);
            DirectoryInfo[] modsDirs = modsBaseDir.GetDirectories();
            foreach (DirectoryInfo modDir in modsDirs)
            {
                string modName = modDir.Name;

                DirectoryInfo[] modDirs = modDir.GetDirectories();

                //Load Textures first
                foreach (DirectoryInfo dir in modDirs)
                {
                    ScanTextures(dir);
                }

                foreach (DirectoryInfo dir in modDirs)
                {
                    if (dir.Name == "AutoTiles")
                    {
                        LoadAutoTiles(dir);
                        break;
                    }
                }

                //Load Sounds
                foreach (DirectoryInfo dir in modDirs)
                {
                    ScanSounds(dir);
                }
                LoadSounds(modName);

                //Load Items
                foreach (DirectoryInfo dir in modDirs)
                {
                    ScanItems(dir);
                }
                LoadItems(modName);

                //Load Furniture
                foreach (DirectoryInfo dir in modDirs)
                {
                    ScanFurniture(dir);
                }
                LoadFurniture(modName);

                //Load Maps
                foreach (DirectoryInfo dir in modDirs)
                {
                    ScanMaps(dir);
                }
                LoadMaps(modName);
            }

            UpdateLoadingBar(100);
        }

        #region Loading Methods

        private static void ScanTextures(DirectoryInfo dir)
        {
            FileInfo[] files = dir.GetFiles("*.png");

            int count = files.Length;
            for (int i = 0; i < count; i++)
            {
                Handler.Textures.Add(files[i]);
            }

            DirectoryInfo[] dirs = dir.GetDirectories();
            foreach (DirectoryInfo subDir in dirs)
            {
                ScanTextures(subDir);
            }
        }

        private static void LoadAutoTiles(DirectoryInfo dir)
        {
            foreach (FileInfo file in dir.GetFiles("*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file.FullName);

                string[] nameParts = name.Split('_');
                string type = nameParts[1];

                ParseAutoTile(name, type);
            }
        }

        private static void ScanSounds(DirectoryInfo dir)
        {
            List<FileInfo> Files = new List<FileInfo>();

            FileInfo[] files = dir.GetFiles();
            for (int i = 0; i < files.Length; i++)
            {
                FileInfo file = files[i];

                if (AssetManager.SoundExtensions.Contains(file.Extension))
                {
                    //mp3, wma, wav, or ogg
                    Files.Add(file);
                }
            }

            int count = Files.Count;
            for (int i = 0; i < count; i++)
            {
                Sounds.Add(Files[i]);
            }

            DirectoryInfo[] dirs = dir.GetDirectories();
            foreach (DirectoryInfo subDir in dirs)
            {
                ScanSounds(subDir);
            }
        }

        private static void LoadSounds(string modName)
        {
            Handler.Loading_Percent = 0;
            Handler.Loading_Message = "Loading " + modName + " Sounds...";
            UpdateLoadingBar(20);

            int current = 0;
            int total = Sounds.Count;

            for (int i = 0; i < total; i++)
            {
                FileInfo fileInfo = Sounds[i];

                Sound sound = new()
                {
                    Extension = fileInfo.Extension,
                    Name = Path.GetFileNameWithoutExtension(fileInfo.FullName),
                    Directory = Path.GetDirectoryName(fileInfo.FullName)
                };

                //Assumes your sound files end with numbers for variations of each sound
                //because nobody likes hearing the same sound repeatedly for hours
                //Example: Hit1.mp3, Hit2.mp3, Hit3.mp3,etc
                sound.Type = sound.Name.Substring(0, sound.Name.Length - 1);

                if (!AssetManager.Sounds.ContainsKey(sound.Type))
                {
                    Dictionary<string, Sound> sounds = new()
                    {
                        { sound.Name, sound }
                    };

                    AssetManager.Sounds.Add(sound.Type, sounds);
                }
                else if (!AssetManager.Sounds[sound.Type].ContainsKey(sound.Name))
                {
                    AssetManager.Sounds[sound.Type].Add(sound.Name, sound);
                }

                current++;
                Handler.Loading_Percent = (current * 100) / total;
            }
        }

        private static void ScanItems(DirectoryInfo dir)
        {
            FileInfo[] files = dir.GetFiles("*.item");

            int count = files.Length;
            for (int i = 0; i < count; i++)
            {
                Items.Add(files[i]);
            }

            DirectoryInfo[] dirs = dir.GetDirectories();
            foreach (DirectoryInfo subDir in dirs)
            {
                ScanItems(subDir);
            }
        }

        private static void LoadItems(string modName)
        {
            Handler.Loading_Percent = 0;
            Handler.Loading_Message = "Loading " + modName + " Items...";
            UpdateLoadingBar(40);

            int current = 0;
            int total = Items.Count;

            for (int i = 0; i < total; i++)
            {
                FileInfo fileInfo = Items[i];

                using (XmlTextReader reader = new XmlTextReader(File.OpenRead(fileInfo.FullName)))
                {
                    try
                    {
                        while (reader.Read())
                        {
                            switch (reader.Name)
                            {
                                case "Item":
                                    LoadItem(reader);

                                    current++;
                                    Handler.Loading_Percent = (current * 100) / total;
                                    break;
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Main.Game?.CrashHandler(e);
                    }
                }
            }
        }

        private static void ScanMaps(DirectoryInfo dir)
        {
            FileInfo[] files = dir.GetFiles("*.blockmap");

            int count = files.Length;
            for (int i = 0; i < count; i++)
            {
                Maps.Add(files[i]);
            }

            DirectoryInfo[] dirs = dir.GetDirectories();
            foreach (DirectoryInfo subDir in dirs)
            {
                ScanMaps(subDir);
            }
        }

        private static void LoadMaps(string modName)
        {
            Handler.Loading_Percent = 0;
            Handler.Loading_Message = "Loading " + modName + " Maps...";
            UpdateLoadingBar(80);

            int current = 0;
            int total = Maps.Count;

            for (int i = 0; i < total; i++)
            {
                FileInfo file = Maps[i];

                WorldGen.ParseBlock(file.FullName);

                current++;
                Handler.Loading_Percent = (current * 100) / total;
            }
        }

        private static void LoadItem(XmlTextReader reader)
        {
            Inventory? assets = InventoryManager.GetInventory("Assets");
            Item? item = null;

            while (reader.Read())
            {
                if (reader.Name == "Item" && reader.NodeType == XmlNodeType.EndElement)
                    break;

                switch (reader.Name)
                {
                    case "Properties":
                        item = new Item();
                        LoadItemProperties(reader, item);
                        assets?.Items.Add(item);
                        break;

                    case "Wounds":
                        LoadWounds(reader, item);
                        break;

                    case "Effects":
                        LoadEffects(reader, item);
                        break;

                    case "Rooms":
                        if (item != null)
                        {
                            LoadRooms(reader, item);
                        }
                        break;
                }
            }
        }

        private static void LoadItemProperties(XmlTextReader reader, Item item)
        {
            while (reader.MoveToNextAttribute())
            {
                switch (reader.Name)
                {
                    case "Name":
                        item.Name = reader.Value;
                        item.DrawColor = Color.White;
                        break;

                    case "Icon":
                        string icon = reader.Value;

                        try
                        {
                            item.Icon = Handler.GetTexture(icon);
                        }
                        catch (Exception ex)
                        {
                            string error = ex.Message;
                        }

                        if (item.Icon != null)
                        {
                            item.Icon_Image = new Rectangle(0, 0, item.Icon.Width, item.Icon.Height);
                        }
                        
                        item.Icon_DrawColor = Color.White;
                        break;

                    case "Texture":
                        string texture = reader.Value;

                        item.Texture = Handler.GetTexture(texture);

                        if (item.Texture != null)
                        {
                            item.Image = new Rectangle(0, 0, item.Texture.Width, item.Texture.Height);
                        }
                        
                        item.Visible = true;
                        break;

                    case "Type":
                        item.Type = reader.Value;
                        break;

                    case "Tier":
                        item.Tier = int.Parse(reader.Value);
                        break;

                    case "InventorySlots":
                        item.Inventory = new Inventory
                        {
                            Name = item.Name,
                            Max_Value = int.Parse(reader.Value)
                        };
                        break;

                    case "Action":
                        item.Task = reader.Value;
                        break;

                    case "Sound":
                        item.Sound = reader.Value;
                        break;

                    case "SoundRange":
                        item.SoundRange = int.Parse(reader.Value);
                        break;
                }
            }
        }

        private static void LoadWounds(XmlTextReader reader, Item? item)
        {
            while (reader.Read())
            {
                if (reader.Name == "Wounds" && reader.NodeType == XmlNodeType.EndElement)
                    break;

                switch (reader.Name)
                {
                    case "Wound":
                        Property property = new();
                        LoadWound(reader, property);
                        item?.Properties.Add(property);
                        break;
                }
            }
        }

        private static void LoadWound(XmlTextReader reader, Property property)
        {
            while (reader.MoveToNextAttribute())
            {
                switch (reader.Name)
                {
                    case "Name":
                        property.Name = reader.Value;
                        break;
                }
            }
        }

        private static void LoadEffects(XmlTextReader reader, Item? item)
        {
            while (reader.Read())
            {
                if (reader.Name == "Effects" && reader.NodeType == XmlNodeType.EndElement)
                    break;

                switch (reader.Name)
                {
                    case "Effect":
                        LoadEffect(reader, item);
                        break;
                }
            }
        }

        private static void LoadEffect(XmlTextReader reader, Item? item)
        {
            if (item == null)
            {
                return;
            }

            string name = "";

            while (reader.MoveToNextAttribute())
            {
                switch (reader.Name)
                {
                    case "Name":
                        name = reader.Value;
                        break;

                    case "Value":
                        switch (name)
                        {
                            case "Hunger":
                                item.Stats.Hunger = float.Parse(reader.Value);
                                break;

                            case "Thirst":
                                item.Stats.Thirst = float.Parse(reader.Value);
                                break;

                            case "Bladder":
                                item.Stats.Bladder = float.Parse(reader.Value);
                                break;

                            case "Stamina":
                                item.Stats.Stamina = float.Parse(reader.Value);
                                break;

                            case "Pain":
                                item.Stats.Pain = float.Parse(reader.Value);
                                break;

                            case "Blood":
                                item.Stats.Blood = float.Parse(reader.Value);
                                break;

                            case "Poison":
                                item.Properties.Add(new()
                                {
                                    Name = name,
                                    Value = float.Parse(reader.Value)
                                });
                                break;

                            case "Bleeding":
                                item.Properties.Add(new()
                                {
                                    Name = name,
                                    Value = float.Parse(reader.Value)
                                });
                                break;

                            case "Paranoia":
                                item.Stats.Paranoia = float.Parse(reader.Value);
                                break;

                            case "Consciousness":
                                item.Stats.Consciousness = float.Parse(reader.Value);
                                break;
                        }
                        break;
                }
            }
        }

        private static void LoadRooms(XmlTextReader reader, Item item)
        {
            while (reader.Read())
            {
                if (reader.Name == "Rooms" && reader.NodeType == XmlNodeType.EndElement)
                    break;

                switch (reader.Name)
                {
                    case "Room":
                        LoadRoom(reader, item);
                        break;
                }
            }
        }

        private static void LoadRoom(XmlTextReader reader, Item item)
        {
            while (reader.MoveToNextAttribute())
            {
                switch (reader.Name)
                {
                    case "Name":
                    case "Container":
                        string name = reader.Value;

                        if (!item.Categories.Contains(name))
                        {
                            item.Categories.Add(name);
                        }
                        break;
                }
            }
        }

        private static void ScanFurniture(DirectoryInfo dir)
        {
            FileInfo[] files = dir.GetFiles("*.furniture");

            int count = files.Length;
            for (int i = 0; i < count; i++)
            {
                Furniture.Add(files[i]);
            }

            DirectoryInfo[] dirs = dir.GetDirectories();
            foreach (DirectoryInfo subDir in dirs)
            {
                ScanFurniture(subDir);
            }
        }

        private static void LoadFurniture(string modName)
        {
            Handler.Loading_Percent = 0;
            Handler.Loading_Message = "Loading " + modName + " Furniture...";
            UpdateLoadingBar(60);

            int current = 0;
            int total = Furniture.Count;

            for (int i = 0; i < total; i++)
            {
                FileInfo fileInfo = Furniture[i];

                using (XmlTextReader reader = new XmlTextReader(File.OpenRead(fileInfo.FullName)))
                {
                    try
                    {
                        while (reader.Read())
                        {
                            switch (reader.Name)
                            {
                                case "Furniture":
                                    LoadFurniture(reader);

                                    current++;
                                    Handler.Loading_Percent = (current * 100) / total;
                                    break;
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Main.Game?.CrashHandler(e);
                    }
                }
            }
        }

        private static void LoadFurniture(XmlTextReader reader)
        {
            while (reader.Read())
            {
                if (reader.Name == "Furniture" && reader.NodeType == XmlNodeType.EndElement)
                    break;

                switch (reader.Name)
                {
                    case "Properties":
                        Tile tile = new();
                        LoadFurnitureProperties(reader, tile);
                        Handler.Furniture.Add(tile);
                        break;
                }
            }
        }

        private static void LoadFurnitureProperties(XmlTextReader reader, Tile tile)
        {
            while (reader.MoveToNextAttribute())
            {
                switch (reader.Name)
                {
                    case "Name":
                        tile.Name = reader.Value;
                        break;

                    case "Texture":
                        string texture = reader.Value;

                        tile.Texture = Handler.GetTexture(texture);
                        if (tile.Texture != null)
                        {
                            tile.Image = new Rectangle(0, 0, tile.Texture.Width, tile.Texture.Height);
                        }
                        
                        tile.DrawColor = Color.White;
                        break;

                    case "Direction":
                        if (Enum.TryParse(reader.Value, out Direction direction))
                        {
                            tile.Direction = direction;
                        }
                        break;

                    case "BlocksMovement":
                        tile.BlocksMovement = reader.Value == "True";
                        break;

                    case "BlocksSight":
                        tile.BlocksSight = reader.Value == "True";
                        break;

                    case "Sound":
                        tile.Sound = reader.Value;
                        break;

                    case "SoundRange":
                        tile.SoundRange = int.Parse(reader.Value);
                        break;

                    case "Movable":
                        tile.CanMove = reader.Value == "True";
                        break;

                    case "Searchable":
                        tile.CanUse = reader.Value == "True";
                        break;

                    case "InventorySlots":
                        tile.Inventory = new Inventory
                        {
                            Name = tile.Name,
                            Max_Value = int.Parse(reader.Value)
                        };
                        break;

                    case "LightSource":
                        tile.IsLightSource = reader.Value == "True";
                        break;

                    case "LightColor":
                        string[] values = reader.Value.Split(',');
                        int R = int.Parse(values[0]);
                        int G = int.Parse(values[1]);
                        int B = int.Parse(values[2]);

                        tile.LightColor = new Color(R, G, B, 255);
                        break;
                }
            }
        }

        #endregion

        #region Utility Methods

        private static void UpdateLoadingBar(float value)
        {
            Scene? loading = SceneManager.GetScene("Loading");
            Menu? loading_menu = loading?.Menu;

            Label? label = loading_menu?.GetLabel("Loading1");
            if (label != null)
            {
                label.Text = Handler.Loading_Message;
            }

            ProgressBar? bar = loading_menu?.GetProgressBar("Loading1");
            if (bar != null)
            {
                bar.Value = value;
                if (bar.Value > bar.Max_Value)
                {
                    bar.Value = bar.Max_Value;
                }
            }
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

        #endregion
    }
}
