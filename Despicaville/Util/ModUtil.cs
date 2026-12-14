using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Microsoft.Xna.Framework;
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

        #region Methods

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
                        ProcessAutoTiles(dir);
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

        private static void ProcessAutoTiles(DirectoryInfo dir)
        {
            foreach (FileInfo file in dir.GetFiles("*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file.FullName);

                string[] nameParts = name.Split('_');
                string type = nameParts[1];

                GameUtil.ParseAutoTile(name, type);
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

        #endregion
    }
}
