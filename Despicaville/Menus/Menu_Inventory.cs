using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using OP_Engine.Controls;
using OP_Engine.Inputs;
using OP_Engine.Menus;
using OP_Engine.Utility;
using OP_Engine.Inventories;
using OP_Engine.Characters;
using OP_Engine.Time;
using Despicaville.Util;
using Despicaville.SubTasks;

namespace Despicaville.Menus
{
    public class Menu_Inventory : Menu
    {
        #region Variables

        List<Picture> GridList = [];
        List<Picture> Other_GridList = [];

        bool using_item;

        bool moving;
        Rectangle starting_pos;
        Item? selected_Item;

        List<Inventory> Inventories = [];
        int inventory_y;
        int inventory_x;

        Inventory? other_inventory;
        int other_inventory_y;
        int other_inventory_x;

        #endregion

        #region Constructor

        public Menu_Inventory()
        {
            ID = Handler.GetID();
            Name = "Inventory";
        }

        #endregion

        #region Methods

        public override void Update(Game? gameRef, ContentManager? content)
        {
            if (Visible ||
                Active)
            {
                if (moving)
                {
                    MoveItem();
                }
                else
                {
                    UpdateControls();
                }

                base.Update(gameRef, content);
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (Visible)
            {
                foreach (Picture picture in Pictures)
                {
                    if (picture.Name != "Highlight")
                    {
                        picture.Draw(spriteBatch);
                    }
                }

                foreach (Picture picture in Pictures)
                {
                    if (picture.Name == "Highlight")
                    {
                        picture.Draw(spriteBatch);
                        break;
                    }
                }

                foreach (Inventory inventory in Inventories)
                {
                    foreach (Item item in inventory.Items)
                    {
                        if (item.Icon_Visible)
                        {
                            spriteBatch.Draw(item.Icon, item.Icon_Region.ToRectangle, item.Icon_Image, item.Icon_DrawColor);
                        }
                    }
                }

                if (other_inventory != null)
                {
                    foreach (Item item in other_inventory.Items)
                    {
                        if (item.Icon_Visible)
                        {
                            spriteBatch.Draw(item.Icon, item.Icon_Region.ToRectangle, item.Icon_Image, item.Icon_DrawColor);
                        }
                    }
                }

                if (Handler.Player != null)
                {
                    foreach (Item item in Handler.Player.Inventory.Items)
                    {
                        if (item.Icon_Visible)
                        {
                            spriteBatch.Draw(item.Icon, item.Icon_Region.ToRectangle, item.Icon_Image, item.Icon_DrawColor);
                        }
                    }
                }

                foreach (Button button in Buttons)
                {
                    button.Draw(spriteBatch);
                }

                foreach (Label label in Labels)
                {
                    if (label.Name != "Examine")
                    {
                        label.Draw(spriteBatch);
                    }
                }

                foreach (Label label in Labels)
                {
                    if (label.Name == "Examine")
                    {
                        label.Draw(spriteBatch);
                        break;
                    }
                }

                if (selected_Item != null)
                {
                    spriteBatch.Draw(selected_Item.Icon, selected_Item.Icon_Region.ToRectangle, selected_Item.Icon_Image, selected_Item.Icon_DrawColor);
                }
            }
        }

        private void UpdateControls()
        {
            bool found_button = HoveringButton();
            bool found_item = HoveringItem();

            bool found_grid = false;
            bool found_slot = false;
            if (!found_item)
            {
                found_slot = FoundSlot();
                found_grid = HoveringGrid();
            }

            if ((!found_button &&
                !found_item &&
                !found_slot) ||
                moving)
            {
                Label? label = GetLabel("Examine");
                if (label != null)
                {
                    label.Visible = false;
                }
            }

            if ((!found_button &&
                !found_item &&
                !found_slot &&
                !found_grid) ||
                moving)
            {
                Picture? picture = GetPicture("Highlight");
                if (picture != null)
                {
                    picture.Visible = false;
                }
            }

            if (!found_item ||
                moving)
            {
                Picture? highlight1 = GetPicture("SlotHighlight1");
                if (highlight1 != null)
                {
                    highlight1.Visible = false;
                }

                Picture? highlight2 = GetPicture("SlotHighlight2");
                if (highlight2 != null)
                {
                    highlight2.Visible = false;
                }
            }

            if (InputManager.KeyPressed("Cancel") ||
                InputManager.KeyPressed("Inventory"))
            {
                Close();
            }
        }

        private bool HoveringButton()
        {
            bool found = false;

            foreach (Button button in Buttons)
            {
                if (button.Visible &&
                    button.Enabled)
                {
                    if (button.Region != null &&
                        InputManager.MouseWithin(button.Region.ToRectangle))
                    {
                        found = true;

                        if (button.HoverText != null)
                        {
                            GameUtil.Examine(this, button.HoverText);
                        }

                        button.Opacity = 1;
                        button.Selected = true;

                        if (InputManager.Mouse_LB_Pressed)
                        {
                            found = false;
                            CheckClick(button);
                            break;
                        }
                    }
                    else if (InputManager.Mouse_Moved)
                    {
                        button.Opacity = 0.8f;
                        button.Selected = false;
                    }
                }
            }

            return found;
        }

        private bool FoundSlot()
        {
            bool found_slot = HoveringSlot("Mask Slot");

            if (!found_slot)
            {
                found_slot = HoveringSlot("Hat Slot");
            }
            if (!found_slot)
            {
                found_slot = HoveringSlot("Coat Slot");
            }
            if (!found_slot)
            {
                found_slot = HoveringSlot("Shirt Slot");
            }
            if (!found_slot)
            {
                found_slot = HoveringSlot("Backpack Slot");
            }
            if (!found_slot)
            {
                found_slot = HoveringSlot("Right Glove Slot");
            }
            if (!found_slot)
            {
                found_slot = HoveringSlot("Pants Slot");
            }
            if (!found_slot)
            {
                found_slot = HoveringSlot("Left Glove Slot");
            }
            if (!found_slot)
            {
                found_slot = HoveringSlot("Right Weapon Slot");
            }
            if (!found_slot)
            {
                found_slot = HoveringSlot("Shoes Slot");
            }
            if (!found_slot)
            {
                found_slot = HoveringSlot("Left Weapon Slot");
            }

            return found_slot;
        }

        private bool HoveringSlot(string type)
        {
            bool found = false;

            Picture? slot = GetPicture(type);
            if (slot != null)
            {
                if (slot.Region != null &&
                    InputManager.MouseWithin(slot.Region.ToRectangle))
                {
                    found = true;

                    if (!moving)
                    {
                        GameUtil.Examine(this, slot.Name);
                    }

                    Picture? highlight = GetPicture("Highlight");
                    if (highlight != null)
                    {
                        highlight.Region = slot.Region;
                        highlight.Visible = true;
                    }
                }
            }

            return found;
        }

        private bool HoveringItem()
        {
            if (Handler.Player == null)
            {
                return false;
            }

            bool found = false;
            bool open_container = false;
            using_item = false;

            foreach (Item item in Handler.Player.Inventory.Items)
            {
                if (item.Icon_Visible)
                {
                    if (InputManager.MouseWithin(item.Icon_Region.ToRectangle))
                    {
                        found = true;

                        ExamineItem(item);

                        Picture? highlight = GetPicture("Highlight");
                        if (highlight != null)
                        {
                            highlight.Region = item.Icon_Region;
                            highlight.Visible = true;
                        }

                        if (InputManager.Mouse_LB_Held &&
                            InputManager.Mouse_Moved)
                        {
                            moving = true;
                            starting_pos = item.Icon_Region.ToRectangle;
                            selected_Item = item;

                            if (item.Equipped &&
                                InventoryUtil.IsContainer(item))
                            {
                                LoadInventories();
                            }
                        }

                        break;
                    }
                }
            }

            foreach (Inventory inventory in Inventories)
            {
                foreach (Item item in inventory.Items)
                {
                    if (item.Icon_Visible)
                    {
                        if (InputManager.MouseWithin(item.Icon_Region.ToRectangle))
                        {
                            found = true;

                            ExamineItem(item);

                            Picture? highlight = GetPicture("Highlight");
                            if (highlight != null)
                            {
                                highlight.Region = item.Icon_Region;
                                highlight.Visible = true;
                            }

                            foreach (Picture grid in GridList)
                            {
                                if (grid.Region != null &&
                                    InputManager.MouseWithin(grid.Region.ToRectangle))
                                {
                                    Picture? slotHighlight1 = GetPicture("SlotHighlight1");
                                    Picture? slotHighlight2 = GetPicture("SlotHighlight2");

                                    List<Picture> slots = GetSlots(item);
                                    if (slots.Count == 0)
                                    {
                                        if (slotHighlight1 != null)
                                        {
                                            slotHighlight1.Visible = false;
                                        }
                                        if (slotHighlight2 != null)
                                        {
                                            slotHighlight2.Visible = false;
                                        }
                                    }
                                    else if (slots.Count == 1)
                                    {
                                        if (slotHighlight1 != null)
                                        {
                                            slotHighlight1.Region = slots[0].Region;
                                            slotHighlight1.Visible = true;
                                        }
                                        if (slotHighlight2 != null)
                                        {
                                            slotHighlight2.Visible = false;
                                        }
                                    }
                                    else if (slots.Count == 2)
                                    {
                                        if (slotHighlight1 != null)
                                        {
                                            slotHighlight1.Region = slots[0].Region;
                                            slotHighlight1.Visible = true;
                                        }
                                        if (slotHighlight2 != null)
                                        {
                                            slotHighlight2.Region = slots[1].Region;
                                            slotHighlight2.Visible = true;
                                        }
                                    }

                                    break;
                                }
                            }

                            if (InputManager.Mouse_LB_Held &&
                                InputManager.Mouse_Moved)
                            {
                                moving = true;
                                starting_pos = item.Icon_Region.ToRectangle;
                                selected_Item = item;

                                if (item.Equipped &&
                                    InventoryUtil.IsContainer(item))
                                {
                                    LoadInventories();
                                }
                            }
                            else if (InputManager.Mouse_RB_Pressed)
                            {
                                if (item.Type == "Container" &&
                                    !Handler.Trading_InventoryID.Contains(item.Inventory.ID))
                                {
                                    open_container = true;
                                    Handler.Trading = true;
                                    Handler.Trading_InventoryID.Add(item.Inventory.ID);

                                    Button? back = GetButton("Back");
                                    if (back != null)
                                    {
                                        back.Visible = true;
                                    }
                                    
                                    LoadInventories();
                                }
                                else if (InventoryUtil.UseableItem(item))
                                {
                                    using_item = UseItem(item);
                                    if (using_item)
                                    {
                                        Close();
                                    }
                                }
                            }

                            break;
                        }
                    }
                }

                if (moving ||
                    open_container ||
                    using_item)
                {
                    break;
                }
            }

            if (!found &&
                other_inventory != null)
            {
                foreach (Item item in other_inventory.Items)
                {
                    if (item.Icon_Visible)
                    {
                        if (InputManager.MouseWithin(item.Icon_Region.ToRectangle))
                        {
                            found = true;

                            ExamineItem(item);

                            Picture? highlight = GetPicture("Highlight");
                            if (highlight != null)
                            {
                                highlight.Region = item.Icon_Region;
                                highlight.Visible = true;
                            }

                            foreach (Picture grid in Other_GridList)
                            {
                                if (grid.Region != null &&
                                    InputManager.MouseWithin(grid.Region.ToRectangle))
                                {
                                    Picture? slotHighlight1 = GetPicture("SlotHighlight1");
                                    Picture? slotHighlight2 = GetPicture("SlotHighlight2");

                                    List<Picture> slots = GetSlots(item);
                                    if (slots.Count == 0)
                                    {
                                        if (slotHighlight1 != null)
                                        {
                                            slotHighlight1.Visible = false;
                                        }
                                        if (slotHighlight2 != null)
                                        {
                                            slotHighlight2.Visible = false;
                                        }
                                    }
                                    else if (slots.Count == 1)
                                    {
                                        if (slotHighlight1 != null)
                                        {
                                            slotHighlight1.Region = slots[0].Region;
                                            slotHighlight1.Visible = true;
                                        }
                                        if (slotHighlight2 != null)
                                        {
                                            slotHighlight2.Visible = false;
                                        }
                                    }
                                    else if (slots.Count == 2)
                                    {
                                        if (slotHighlight1 != null)
                                        {
                                            slotHighlight1.Region = slots[0].Region;
                                            slotHighlight1.Visible = true;
                                        }
                                        if (slotHighlight2 != null)
                                        {
                                            slotHighlight2.Region = slots[1].Region;
                                            slotHighlight2.Visible = true;
                                        }
                                    }

                                    break;
                                }
                            }

                            if (InputManager.Mouse_LB_Held &&
                                InputManager.Mouse_Moved)
                            {
                                moving = true;
                                starting_pos = item.Icon_Region.ToRectangle;
                                selected_Item = item;
                            }
                            else if (InputManager.Mouse_RB_Pressed)
                            {
                                if (item.Type == "Container" &&
                                    !Handler.Trading_InventoryID.Contains(item.Inventory.ID))
                                {
                                    Handler.Trading_InventoryID.Add(item.Inventory.ID);

                                    Button? back = GetButton("Back");
                                    if (back != null)
                                    {
                                        back.Visible = true;
                                    }
                                    
                                    LoadInventories();
                                }
                                else if (InventoryUtil.UseableItem(item))
                                {
                                    using_item = UseItem(item);
                                    if (using_item)
                                    {
                                        Close();
                                    }
                                }
                            }

                            break;
                        }
                    }
                }
            }

            return found;
        }

        private bool HoveringGrid()
        {
            bool found = false;

            foreach (Picture grid in GridList)
            {
                if (grid.Region != null &&
                    InputManager.MouseWithin(grid.Region.ToRectangle))
                {
                    found = true;

                    Picture? highlight = GetPicture("Highlight");
                    if (highlight != null)
                    {
                        highlight.Region = grid.Region;
                        highlight.Visible = true;
                    }

                    break;
                }
            }

            if (!found)
            {
                foreach (Picture grid in Other_GridList)
                {
                    if (grid.Region != null &&
                        InputManager.MouseWithin(grid.Region.ToRectangle))
                    {
                        found = true;

                        Picture? highlight = GetPicture("Highlight");
                        if (highlight != null)
                        {
                            highlight.Region = grid.Region;
                            highlight.Visible = true;
                        }

                        break;
                    }
                }
            }

            return found;
        }

        private void MoveItem()
        {
            if (Main.Game == null)
            {
                return;
            }
            if (Handler.Player == null ||
                InputManager.Mouse == null)
            {
                return;
            }

            Item? item = null;
            Inventory? item_inventory = null;

            bool equipped = false;

            foreach (Item existing in Handler.Player.Inventory.Items)
            {
                if (existing.ID == selected_Item?.ID)
                {
                    item = existing;
                    item_inventory = Handler.Player.Inventory;
                    equipped = existing.Equipped;
                    break;
                }
            }

            if (item_inventory == null &&
                item == null)
            {
                foreach (Inventory inventory in Inventories)
                {
                    foreach (Item existing in inventory.Items)
                    {
                        if (existing.ID == selected_Item?.ID)
                        {
                            item = existing;
                            item_inventory = inventory;
                            equipped = existing.Equipped;
                            break;
                        }
                    }

                    if (item != null)
                    {
                        break;
                    }
                }
            }

            if (item_inventory == null &&
                item == null &&
                other_inventory != null)
            {
                foreach (Item existing in other_inventory.Items)
                {
                    if (existing.ID == selected_Item?.ID)
                    {
                        item = existing;
                        item_inventory = other_inventory;
                        break;
                    }
                }
            }

            if (item != null)
            {
                bool found_grid = HoveringGrid();
                bool found_slot = FoundSlot();
                if (!found_slot &&
                    !found_grid)
                {
                    Picture? highlight = GetPicture("Highlight");
                    if (highlight != null)
                    {
                        highlight.Visible = false;
                    }
                }

                if (InputManager.Mouse_LB_Held)
                {
                    item.Icon_Region = new Region(InputManager.Mouse.X - (Main.Game.MenuSize_X / 2), InputManager.Mouse.Y - (Main.Game.MenuSize_Y / 2), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }
                else
                {
                    moving = false;

                    if (equipped)
                    {
                        if (!found_grid)
                        {
                            selected_Item = null;
                            item.Icon_Region = new Region(starting_pos.X, starting_pos.Y, starting_pos.Width, starting_pos.Height);

                            LoadInventories();
                        }
                        else
                        {
                            bool found = false;

                            foreach (Picture grid in GridList)
                            {
                                if (grid.Region != null &&
                                    InputManager.MouseWithin(grid.Region.ToRectangle))
                                {
                                    Inventory? existing = InventoryUtil.GetInventory_FromGrid(grid);
                                    if (existing != null)
                                    {
                                        found = true;

                                        bool slot_empty = true;

                                        foreach (Item existing_item in existing.Items)
                                        {
                                            if (existing_item.Location != null &&
                                                existing_item.Location.X == grid.Location.X &&
                                                existing_item.Location.Y == grid.Location.Y)
                                            {
                                                slot_empty = false;
                                                break;
                                            }
                                        }

                                        if (slot_empty)
                                        {
                                            item.Equipped = false;
                                            item.Location = new Location(grid.Location.X, grid.Location.Y, 0);
                                            item.Icon_Region = new Region(grid.Region.X, grid.Region.Y, grid.Region.Width, grid.Region.Height);

                                            selected_Item = null;

                                            InventoryUtil.TransferItem(Handler.Player.Inventory, existing, item);

                                            Picture? slot = GetPicture(item.Assignment);
                                            if (slot != null)
                                            {
                                                item.Assignment = "";
                                                ResetSlot(slot);
                                            }
                                        }
                                        else
                                        {
                                            selected_Item = null;
                                            item.Icon_Region = new Region(starting_pos.X, starting_pos.Y, starting_pos.Width, starting_pos.Height);
                                        }
                                    }
                                    else
                                    {
                                        selected_Item = null;
                                        item.Icon_Region = new Region(starting_pos.X, starting_pos.Y, starting_pos.Width, starting_pos.Height);
                                    }

                                    break;
                                }
                            }

                            if (!found)
                            {
                                foreach (Picture grid in Other_GridList)
                                {
                                    if (grid.Region != null &&
                                        InputManager.MouseWithin(grid.Region.ToRectangle))
                                    {
                                        Inventory? existing = InventoryUtil.GetInventory_FromGrid(grid);
                                        if (existing != null)
                                        {
                                            found = true;

                                            bool slot_empty = true;

                                            foreach (Item existing_item in existing.Items)
                                            {
                                                if (existing_item.Location != null &&
                                                    existing_item.Location.X == grid.Location.X &&
                                                    existing_item.Location.Y == grid.Location.Y)
                                                {
                                                    slot_empty = false;
                                                    break;
                                                }
                                            }

                                            if (slot_empty)
                                            {
                                                item.Equipped = false;
                                                item.Location = new Location(grid.Location.X, grid.Location.Y, 0);
                                                item.Icon_Region = new Region(grid.Region.X, grid.Region.Y, grid.Region.Width, grid.Region.Height);

                                                selected_Item = null;

                                                InventoryUtil.TransferItem(Handler.Player.Inventory, existing, item);

                                                Picture? slot = GetPicture(item.Assignment);
                                                if (slot != null)
                                                {
                                                    item.Assignment = "";
                                                    ResetSlot(slot);
                                                }
                                            }
                                            else
                                            {
                                                selected_Item = null;
                                                item.Icon_Region = new Region(starting_pos.X, starting_pos.Y, starting_pos.Width, starting_pos.Height);
                                            }
                                        }
                                        else
                                        {
                                            selected_Item = null;
                                            item.Icon_Region = new Region(starting_pos.X, starting_pos.Y, starting_pos.Width, starting_pos.Height);
                                        }

                                        break;
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        if (!found_slot &&
                            !found_grid)
                        {
                            selected_Item = null;
                            item.Icon_Region = new Region(starting_pos.X, starting_pos.Y, starting_pos.Width, starting_pos.Height);
                        }
                        else if (found_grid)
                        {
                            bool found = false;

                            foreach (Picture grid in GridList)
                            {
                                if (grid.Region != null &&
                                    InputManager.MouseWithin(grid.Region.ToRectangle))
                                {
                                    found = true;

                                    Inventory? existing = InventoryUtil.GetInventory_FromGrid(grid);
                                    if (existing != null &&
                                        grid.Name != null)
                                    {
                                        string[] properties = grid.Name.Split(';');
                                        string[] coords = properties[1].Split(',');
                                        string[] x_coord = coords[0].Split(':');
                                        string[] y_coord = coords[1].Split(':');

                                        int x = int.Parse(x_coord[1]);
                                        int y = int.Parse(y_coord[1]);

                                        bool slot_empty = true;

                                        foreach (Item existing_item in existing.Items)
                                        {
                                            if (existing_item.Location != null &&
                                                existing_item.Location.X == x &&
                                                existing_item.Location.Y == y)
                                            {
                                                slot_empty = false;
                                                break;
                                            }
                                        }

                                        if (slot_empty)
                                        {
                                            item.Location = new Location(x, y, 0);
                                            item.Icon_Region = new Region(grid.Region.X, grid.Region.Y, grid.Region.Width, grid.Region.Height);

                                            selected_Item = null;

                                            if (item_inventory != null &&
                                                existing.ID != item_inventory.ID)
                                            {
                                                InventoryUtil.TransferItem(item_inventory, existing, item);
                                            }
                                        }
                                        else
                                        {
                                            selected_Item = null;
                                            item.Icon_Region = new Region(starting_pos.X, starting_pos.Y, starting_pos.Width, starting_pos.Height);
                                        }
                                    }

                                    break;
                                }
                            }

                            if (!found)
                            {
                                foreach (Picture grid in Other_GridList)
                                {
                                    if (grid.Region != null &&
                                        InputManager.MouseWithin(grid.Region.ToRectangle))
                                    {
                                        found = true;

                                        Inventory? existing = InventoryUtil.GetInventory_FromGrid(grid);
                                        if (existing != null &&
                                            grid.Name != null)
                                        {
                                            string[] properties = grid.Name.Split(';');
                                            string[] coords = properties[1].Split(',');
                                            string[] x_coord = coords[0].Split(':');
                                            string[] y_coord = coords[1].Split(':');

                                            int x = int.Parse(x_coord[1]);
                                            int y = int.Parse(y_coord[1]);

                                            bool slot_empty = true;

                                            foreach (Item existing_item in existing.Items)
                                            {
                                                if (existing_item.Location != null &&
                                                    existing_item.Location.X == x &&
                                                    existing_item.Location.Y == y)
                                                {
                                                    slot_empty = false;
                                                    break;
                                                }
                                            }

                                            if (slot_empty)
                                            {
                                                item.Location = new Location(x, y, 0);
                                                item.Icon_Region = new Region(grid.Region.X, grid.Region.Y, grid.Region.Width, grid.Region.Height);

                                                selected_Item = null;

                                                if (item_inventory != null &&
                                                    existing.ID != item_inventory.ID)
                                                {
                                                    InventoryUtil.TransferItem(item_inventory, existing, item);
                                                }
                                            }
                                            else
                                            {
                                                selected_Item = null;
                                                item.Icon_Region = new Region(starting_pos.X, starting_pos.Y, starting_pos.Width, starting_pos.Height);
                                            }
                                        }

                                        break;
                                    }
                                }
                            }
                        }
                        else if (found_slot)
                        {
                            Picture? slot = null;

                            if (item.Type == "Weapon" ||
                                (item.Name != null &&
                                (item.Name.Contains("Bag") ||
                                item.Name.Contains("Box"))))
                            {
                                if (HoveringSlot("Right Weapon Slot"))
                                {
                                    slot = GetPicture("Right Weapon Slot");
                                }
                                else if (HoveringSlot("Left Weapon Slot"))
                                {
                                    slot = GetPicture("Left Weapon Slot");
                                }
                            }
                            else if (item.Type != null &&
                                     item.Type.Contains("Shoes"))
                            {
                                slot = GetPicture("Shoes Slot");
                            }
                            else if (item.Type != null &&
                                     item.Type.Contains("Pants"))
                            {
                                slot = GetPicture("Pants Slot");
                            }
                            else if (item.Type != null &&
                                     item.Type.Contains("Shirt"))
                            {
                                slot = GetPicture("Shirt Slot");
                            }
                            else if (item.Type != null &&
                                     item.Type.Contains("Hat"))
                            {
                                slot = GetPicture("Hat Slot");
                            }
                            else if (item.Name != null &&
                                     item.Name.Contains("Backpack"))
                            {
                                slot = GetPicture("Backpack Slot");
                            }

                            if (slot != null)
                            {
                                AssetManager.PlaySound_Random("Equip");

                                Item? equippedItem = null;

                                foreach (Item existing in Handler.Player.Inventory.Items)
                                {
                                    if (existing.Equipped &&
                                        existing.Assignment == slot.Name)
                                    {
                                        equippedItem = existing;
                                        break;
                                    }
                                }

                                if (equippedItem == null)
                                {
                                    selected_Item = null;

                                    item.Equipped = true;

                                    if (slot.Region != null)
                                    {
                                        item.Icon_Region = new Region(slot.Region.X, slot.Region.Y, slot.Region.Width, slot.Region.Height);
                                    }
                                    
                                    item.Assignment = slot.Name;
                                    if (item.Texture != null)
                                    {
                                        item.Region = Handler.Player.Region;
                                        item.Image = Handler.Player.Image;

                                        if (item.Name != null &&
                                            !item.Name.Contains("Shoes") &&
                                            !item.Name.Contains("Pants"))
                                        {
                                            item.Visible = true;
                                        }
                                    }
                                    InventoryUtil.TransferItem(item_inventory, Handler.Player.Inventory, item);

                                    slot.Texture = Handler.GetTexture("Slot_Empty");

                                    LoadInventories();
                                }
                                else
                                {
                                    selected_Item = null;

                                    equippedItem.Equipped = false;
                                    equippedItem.Assignment = null;

                                    if (item.Location != null)
                                    {
                                        equippedItem.Location = new Location(item.Location.X, item.Location.Y);
                                    }
                                    
                                    InventoryUtil.TransferItem(Handler.Player.Inventory, item_inventory, equippedItem);

                                    item.Equipped = true;

                                    if (slot.Region != null)
                                    {
                                        item.Icon_Region = new Region(slot.Region.X, slot.Region.Y, slot.Region.Width, slot.Region.Height);
                                    }
                                    
                                    item.Assignment = slot.Name;
                                    if (item.Texture != null)
                                    {
                                        item.Region = Handler.Player.Region;
                                        item.Image = Handler.Player.Image;

                                        if (item.Name != null &&
                                            !item.Name.Contains("Shoes") &&
                                            !item.Name.Contains("Pants"))
                                        {
                                            item.Visible = true;
                                        }
                                    }
                                    InventoryUtil.TransferItem(item_inventory, Handler.Player.Inventory, item);

                                    LoadInventories();
                                }
                            }
                            else
                            {
                                selected_Item = null;
                                item.Icon_Region = new Region(starting_pos.X, starting_pos.Y, starting_pos.Width, starting_pos.Height);
                            }
                        }
                    }
                }
            }
        }

        private bool UseItem(Item item)
        {
            if (Handler.Player == null ||
                TimeManager.Now == null)
            {
                return false;
            }

            bool okay = false;

            if (InventoryUtil.IsFood(item))
            {
                if (item.Stats.Hunger != 0)
                {
                    if (Handler.Player.Stats.Hunger < 100)
                    {
                        okay = true;

                        Handler.Player.Job.Tasks.Add(new UseItem
                        {
                            Name = "UseItem_" + item.ID,
                            Owner_Character = Handler.Player,
                            StartTime = new TimeHandler(TimeManager.Now),
                            EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromSeconds(item.Stats.Hunger * -1)),
                        });
                    }
                }

                if (!okay)
                {
                    if (item.Stats.Thirst != 0)
                    {
                        if (Handler.Player.Stats.Thirst < 100)
                        {
                            okay = true;

                            Handler.Player.Job.Tasks.Add(new UseItem
                            {
                                Name = "UseItem_" + item.ID,
                                Owner_Character = Handler.Player,
                                StartTime = new TimeHandler(TimeManager.Now),
                                EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromSeconds(item.Stats.Thirst * -1)),
                            });
                        }
                    }
                }
            }
            else if (item.Task == "Inject")
            {
                okay = true;

                Handler.Player.Job.Tasks.Add(new UseItem
                {
                    Name = "UseItem_" + item.ID,
                    Owner_Character = Handler.Player,
                    StartTime = new TimeHandler(TimeManager.Now),
                    EndTime = new TimeHandler(TimeManager.Now, TimeSpan.FromSeconds(1)),
                });
            }

            if (!okay)
            {
                if (item.Stats.Hunger != 0)
                {
                    if (Handler.Player.Stats.Hunger >= 100)
                    {
                        GameUtil.AddMessage("You are not hungry enough to eat the " + item.Name?.ToLower() + ".");
                    }
                }
                else
                {
                    if (item.Stats.Thirst != 0)
                    {
                        if (Handler.Player.Stats.Thirst >= 100)
                        {
                            GameUtil.AddMessage("You are not thirsty enough to drink the " + item.Name?.ToLower() + ".");
                        }
                    }
                }
            }

            return okay;
        }

        private void CheckClick(Button button)
        {
            AssetManager.PlaySound_Random("Click");

            if (button.Name == "Close")
            {
                Close();
            }
            else if (button.Name == "Back")
            {
                long last_inventory_id = Handler.Trading_InventoryID[Handler.Trading_InventoryID.Count - 1];
                Handler.Trading_InventoryID.Remove(last_inventory_id);

                if (Handler.Trading_InventoryID.Count <= 1)
                {
                    button.Visible = false;
                }

                if (Handler.Trading_InventoryID.Count == 0)
                {
                    Handler.Trading = false;
                }

                LoadInventories();
            }
        }

        public override void Open()
        {
            TimeManager.Paused = true;

            Load();

            Visible = true;
            Active = true;

            Menu? menu_health = MenuManager.GetMenu("Health");
            if (menu_health != null)
            {
                menu_health.Active = false;
                menu_health.Visible = false;
            }

            Menu? menu_ui = MenuManager.GetMenu("UI");
            if (menu_ui != null)
            {
                menu_ui.Active = false;
                menu_ui.Visible = false;
            }

            Handler.Menu_Inventory = true;
        }

        public override void Close()
        {
            if (Handler.Player != null)
            {
                foreach (Item item in Handler.Player.Inventory.Items)
                {
                    item.Icon_Visible = false;
                }
            }

            foreach (Inventory inventory in Inventories)
            {
                foreach (Item item in inventory.Items)
                {
                    item.Icon_Visible = false;
                }
            }

            Clear_Inventory_Grids();
            Inventories.Clear();

            selected_Item = null;
            other_inventory = null;

            if (!using_item)
            {
                Handler.Trading = false;
                Handler.Trading_InventoryID.Clear();
            }

            Menu? ui = MenuManager.GetMenu("UI");
            if (ui != null)
            {
                ui.Visible = true;
                ui.Active = true;
            }

            if (Handler.Menu_Health)
            {
                Menu? menu_health = MenuManager.GetMenu("Health");
                if (menu_health != null)
                {
                    menu_health.Active = true;
                    menu_health.Visible = true;
                }
            }

            InputManager.Keyboard?.Flush();
            InputManager.Mouse?.Flush();

            Visible = false;
            Active = false;
            Handler.Menu_Inventory = false;

            TimeManager.Paused = false;
        }

        private void LoadEquipped()
        {
            SetSlot(Handler.Player, "Mask Slot");
            SetSlot(Handler.Player, "Hat Slot");
            SetSlot(Handler.Player, "Coat Slot");
            SetSlot(Handler.Player, "Shirt Slot");
            SetSlot(Handler.Player, "Backpack Slot");
            SetSlot(Handler.Player, "Right Glove Slot");
            SetSlot(Handler.Player, "Pants Slot");
            SetSlot(Handler.Player, "Left Glove Slot");
            SetSlot(Handler.Player, "Right Weapon Slot");
            SetSlot(Handler.Player, "Shoes Slot");
            SetSlot(Handler.Player, "Left Weapon Slot");
        }

        private void ResizeEquipped()
        {
            ResizeSlot(Handler.Player, "Mask Slot");
            ResizeSlot(Handler.Player, "Hat Slot");
            ResizeSlot(Handler.Player, "Coat Slot");
            ResizeSlot(Handler.Player, "Shirt Slot");
            ResizeSlot(Handler.Player, "Backpack Slot");
            ResizeSlot(Handler.Player, "Right Glove Slot");
            ResizeSlot(Handler.Player, "Pants Slot");
            ResizeSlot(Handler.Player, "Left Glove Slot");
            ResizeSlot(Handler.Player, "Right Weapon Slot");
            ResizeSlot(Handler.Player, "Shoes Slot");
            ResizeSlot(Handler.Player, "Left Weapon Slot");
        }

        private void LoadInventories()
        {
            if (Main.Game == null)
            {
                return;
            }

            Clear_Inventory_Grids();
            Inventories.Clear();

            if (Handler.Trading)
            {
                other_inventory = InventoryManager.GetInventory(Handler.Trading_InventoryID[Handler.Trading_InventoryID.Count - 1]);
            }
            else
            {
                other_inventory = null;
            }

            inventory_y = (int)((Main.Game.ScreenHeight / 2) - (Main.Game.MenuSize_Y * 4) - Main.Game.MenuSize_Y);

            if (Handler.Player != null)
            {
                foreach (Item item in Handler.Player.Inventory.Items)
                {
                    if (item.Equipped &&
                        InventoryUtil.IsContainer(item) &&
                        item.ID != selected_Item?.ID)
                    {
                        Inventories.Add(item.Inventory);
                    }
                }

                Label? name = GetLabel("Name");
                if (name != null)
                {
                    name.Text = Handler.Player.Name;
                }
            }

            Load_Inventory_Grids();

            if (other_inventory != null)
            {
                Load_Other_Inventory_Grid();
            }
        }

        private void ResizeInventories()
        {
            if (Main.Game == null)
            {
                return;
            }

            inventory_y = (int)((Main.Game.ScreenHeight / 2) - (Main.Game.MenuSize_Y * 4) - Main.Game.MenuSize_Y);

            Resize_Inventory_Grids();

            if (other_inventory != null)
            {
                Resize_Other_Inventory_Grid();
            }
        }

        private List<Picture> GetSlots(Item item)
        {
            List<Picture> slots = [];

            Picture? slot = GetPicture(item.Type + " Slot");
            if (slot == null)
            {
                if (item.Type == "Weapon" ||
                    (item.Name != null &&
                    (item.Name.Contains("Bag") ||
                    item.Name.Contains("Box"))))
                {
                    Picture? right_weapon_slot = GetPicture("Right Weapon Slot");
                    if (right_weapon_slot != null)
                    {
                        slots.Add(right_weapon_slot);
                    }

                    Picture? left_weapon_slot = GetPicture("Left Weapon Slot");
                    if (left_weapon_slot != null)
                    {
                        slots.Add(left_weapon_slot);
                    }
                }
                else if ((item.Name != null && item.Name.Contains("Backpack")) ||
                         item.Type == "Back")
                {
                    Picture? backpack_slot = GetPicture("Backpack Slot");
                    if (backpack_slot != null)
                    {
                        slots.Add(backpack_slot);
                    }
                }
                else if (item.Type != null &&
                         item.Type.Contains("Shoes"))
                {
                    Picture? shoes_slot = GetPicture("Shoes Slot");
                    if (shoes_slot != null)
                    {
                        slots.Add(shoes_slot);
                    }
                }
                else if (item.Type != null &&
                         item.Type.Contains("Pants"))
                {
                    Picture? pants_slot = GetPicture("Pants Slot");
                    if (pants_slot != null)
                    {
                        slots.Add(pants_slot);
                    }
                }
                else if (item.Type != null &&
                         item.Type.Contains("Shirt"))
                {
                    Picture? shirt_slot = GetPicture("Shirt Slot");
                    if (shirt_slot != null)
                    {
                        slots.Add(shirt_slot);
                    }
                }
                else if (item.Type != null &&
                         item.Type.Contains("Hat"))
                {
                    Picture? hat_slot = GetPicture("Hat Slot");
                    if (hat_slot != null)
                    {
                        slots.Add(hat_slot);
                    }
                }
            }
            else if (slot != null)
            {
                slots.Add(slot);
            }

            return slots;
        }

        private void SetSlot(Character? player, string? slot)
        {
            Item? equip = InventoryUtil.Get_EquippedItem(player, slot);
            if (equip != null)
            {
                Picture? slot_pic = GetPicture(slot);
                if (slot_pic != null)
                {
                    if (slot_pic.Region != null)
                    {
                        equip.Icon_Region = new Region(slot_pic.Region.X, slot_pic.Region.Y, slot_pic.Region.Width, slot_pic.Region.Height);

                        if (equip.Icon != null)
                        {
                            equip.Icon_Image = new Rectangle(0, 0, equip.Icon.Width, equip.Icon.Height);
                            equip.Icon_Visible = true;
                        }
                    }
                    
                    slot_pic.Texture = Handler.GetTexture("Grid");
                    if (slot_pic.Texture != null)
                    {
                        slot_pic.Image = new Rectangle(0, 0, slot_pic.Texture.Width, slot_pic.Texture.Height);
                    }
                }
            }
        }

        private void ResizeSlot(Character? player, string? slot)
        {
            Item? equip = InventoryUtil.Get_EquippedItem(player, slot);
            if (equip != null)
            {
                Picture? slot_pic = GetPicture(slot);
                if (slot_pic != null &&
                    slot_pic.Region != null &&
                    equip.Icon != null)
                {
                    equip.Icon_Region = new Region(slot_pic.Region.X, slot_pic.Region.Y, slot_pic.Region.Width, slot_pic.Region.Height);
                    equip.Icon_Image = new Rectangle(0, 0, equip.Icon.Width, equip.Icon.Height);
                }
            }
        }

        private void ResetSlot(Picture? picture)
        {
            if (picture?.Name == null)
            {
                return;
            }

            if (picture.Name.Contains("Mask"))
            {
                picture.Texture = Handler.GetTexture("Slot_Mask");
            }
            else if (picture.Name.Contains("Hat"))
            {
                picture.Texture = Handler.GetTexture("Slot_Hat");
            }
            else if (picture.Name.Contains("Coat"))
            {
                picture.Texture = Handler.GetTexture("Slot_Coat");
            }
            else if (picture.Name.Contains("Shirt"))
            {
                picture.Texture = Handler.GetTexture("Slot_Shirt");
            }
            else if (picture.Name.Contains("Backpack"))
            {
                picture.Texture = Handler.GetTexture("Slot_Backpack");
            }
            else if (picture.Name.Contains("Right Glove"))
            {
                picture.Texture = Handler.GetTexture("Slot_Glove_Right");
            }
            else if (picture.Name.Contains("Pants"))
            {
                picture.Texture = Handler.GetTexture("Slot_Pants");
            }
            else if (picture.Name.Contains("Left Glove"))
            {
                picture.Texture = Handler.GetTexture("Slot_Glove_Left");
            }
            else if (picture.Name.Contains("Right Weapon"))
            {
                picture.Texture = Handler.GetTexture("Slot_Weapon_Right");
            }
            else if (picture.Name.Contains("Shoes"))
            {
                picture.Texture = Handler.GetTexture("Slot_Shoes");
            }
            else if (picture.Name.Contains("Left Weapon"))
            {
                picture.Texture = Handler.GetTexture("Slot_Weapon_Left");
            }
        }

        private void Clear_Inventory_Grids()
        {
            foreach (Inventory inventory in Inventories)
            {
                Label? label = GetLabel(inventory.Name);
                if (label != null)
                {
                    Labels.Remove(label);
                }

                int Y = (int)inventory.Max_Value / 7;
                for (int y = 0; y <= Y; y++)
                {
                    for (int x = 0; x <= inventory.Max_Value; x++)
                    {
                        Picture? existing = GetPicture(inventory.ID + ";x:" + x.ToString() + ",y:" + y.ToString());
                        if (existing != null)
                        {
                            Pictures.Remove(existing);

                            foreach (Picture grid in GridList)
                            {
                                if (grid.ID == existing.ID)
                                {
                                    GridList.Remove(existing);
                                    break;
                                }
                            }
                        }
                    }
                }
            }

            if (other_inventory != null)
            {
                Label? label = GetLabel(other_inventory.Name);
                if (label != null)
                {
                    Labels.Remove(label);
                }

                int Y = (int)other_inventory.Max_Value / 7;
                for (int y = 0; y <= Y; y++)
                {
                    for (int x = 0; x <= other_inventory.Max_Value; x++)
                    {
                        Picture? existing = GetPicture(other_inventory.ID + ";x:" + x.ToString() + ",y:" + y.ToString());
                        if (existing != null)
                        {
                            Pictures.Remove(existing);

                            foreach (Picture grid in Other_GridList)
                            {
                                if (grid.ID == existing.ID)
                                {
                                    Other_GridList.Remove(existing);
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }

        private void Load_Inventory_Grids()
        {
            if (Main.Game == null)
            {
                return;
            }

            if (Inventories.Count > 0)
            {
                foreach (Inventory inventory in Inventories)
                {
                    if (!string.IsNullOrEmpty(inventory.Name))
                    {
                        AddLabel(AssetManager.Fonts["ControlFont"], inventory.ID, inventory.Name, inventory.Name, Color.White,
                            new Region(inventory_x, inventory_y, (Main.Game.MenuSize_X * 4), Main.Game.MenuSize_Y), true);

                        int starting_x = inventory_x;
                        int starting_y = (int)(inventory_y + Main.Game.MenuSize_Y);

                        int Y;
                        if (inventory.Max_Value / 7 >= 1)
                        {
                            Y = (int)Math.Ceiling(inventory.Max_Value / 7);
                        }
                        else
                        {
                            Y = 1;
                        }

                        int X;
                        if (inventory.Max_Value > 7)
                        {
                            X = 7;
                        }
                        else
                        {
                            X = (int)inventory.Max_Value;
                        }

                        for (int y = 0; y < Y; y++)
                        {
                            if ((y + 1) * X > inventory.Max_Value)
                            {
                                X = (int)inventory.Max_Value - (y * X);
                            }

                            for (int x = 0; x < X; x++)
                            {
                                AddPicture(Handler.GetID(), inventory.ID + ";x:" + x.ToString() + ",y:" + y.ToString(), Handler.GetTexture("Grid"),
                                    new Region(starting_x + (Main.Game.MenuSize_X * x), starting_y + (Main.Game.MenuSize_Y * y), Main.Game.MenuSize_X, Main.Game.MenuSize_Y), Color.White, true);

                                Picture? grid = GetPicture(inventory.ID + ";x:" + x.ToString() + ",y:" + y.ToString());
                                if (grid != null)
                                {
                                    grid.Location = new Location(x, y, 0);
                                    GridList.Add(grid);

                                    foreach (Item item in inventory.Items)
                                    {
                                        if (item.Location != null &&
                                            grid.Region != null &&
                                            item.Icon != null &&
                                            item.Location.X == x &&
                                            item.Location.Y == y)
                                        {
                                            item.Icon_Region = new Region(grid.Region.X, grid.Region.Y, grid.Region.Width, grid.Region.Height);
                                            item.Icon_Image = new Rectangle(0, 0, item.Icon.Width, item.Icon.Height);
                                            item.Icon_Visible = true;
                                            break;
                                        }
                                    }
                                }
                            }
                        }

                        inventory_y += (int)(Main.Game.MenuSize_Y * (Y + 1));
                    }
                }
            }
        }

        private void Resize_Inventory_Grids()
        {
            if (Main.Game == null)
            {
                return;
            }

            if (Inventories.Count > 0)
            {
                foreach (Inventory inventory in Inventories)
                {
                    if (!string.IsNullOrEmpty(inventory.Name))
                    {
                        Label? label = GetLabel(inventory.Name);
                        if (label != null)
                        {
                            label.Region = new Region(inventory_x, inventory_y, (Main.Game.MenuSize_X * 4), Main.Game.MenuSize_Y);
                        }

                        int starting_x = inventory_x;
                        int starting_y = (int)(inventory_y + Main.Game.MenuSize_Y);

                        int Y;
                        if (inventory.Max_Value / 7 >= 1)
                        {
                            Y = (int)Math.Ceiling(inventory.Max_Value / 7);
                        }
                        else
                        {
                            Y = 1;
                        }

                        int X;
                        if (inventory.Max_Value > 7)
                        {
                            X = 7;
                        }
                        else
                        {
                            X = (int)inventory.Max_Value;
                        }

                        for (int y = 0; y < Y; y++)
                        {
                            if ((y + 1) * X > inventory.Max_Value)
                            {
                                X = (int)inventory.Max_Value - (y * X);
                            }

                            for (int x = 0; x < X; x++)
                            {
                                Picture? grid = GetPicture(inventory.ID + ";x:" + x.ToString() + ",y:" + y.ToString());
                                if (grid != null)
                                {
                                    grid.Region = new Region(starting_x + (Main.Game.MenuSize_X * x), starting_y + (Main.Game.MenuSize_Y * y), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);

                                    foreach (Item item in inventory.Items)
                                    {
                                        if (item.Location != null &&
                                            grid.Region != null &&
                                            item.Icon != null &&
                                            item.Location.X == x &&
                                            item.Location.Y == y)
                                        {
                                            item.Icon_Region = new Region(grid.Region.X, grid.Region.Y, grid.Region.Width, grid.Region.Height);
                                            item.Icon_Image = new Rectangle(0, 0, item.Icon.Width, item.Icon.Height);
                                            break;
                                        }
                                    }
                                }
                            }
                        }

                        inventory_y += (int)(Main.Game.MenuSize_Y * 2);
                    }
                }
            }
        }

        private void Load_Other_Inventory_Grid()
        {
            if (Main.Game == null)
            {
                return;
            }

            if (other_inventory == null)
            {
                return;
            }

            AddLabel(AssetManager.Fonts["ControlFont"], other_inventory.ID, other_inventory.Name, other_inventory.Name, Color.White,
                new Region(other_inventory_x, other_inventory_y, (Main.Game.MenuSize_X * 4), Main.Game.MenuSize_Y), true);

            int starting_x = other_inventory_x;
            int starting_y = (int)(other_inventory_y + Main.Game.MenuSize_Y);

            int Y;
            if (other_inventory.Max_Value / 7 >= 1)
            {
                Y = (int)Math.Ceiling(other_inventory.Max_Value / 7);
            }
            else
            {
                Y = 1;
            }

            int X;
            if (other_inventory.Max_Value > 7)
            {
                X = 7;
            }
            else
            {
                X = (int)other_inventory.Max_Value;
            }

            Texture2D? grid_texture = Handler.GetTexture("Grid");

            for (int y = 0; y < Y; y++)
            {
                if ((y + 1) * X > other_inventory.Max_Value)
                {
                    X = (int)other_inventory.Max_Value - (y * X);
                }

                for (int x = 0; x < X; x++)
                {
                    AddPicture(Handler.GetID(), other_inventory.ID + ";x:" + x.ToString() + ",y:" + y.ToString(), grid_texture,
                        new Region(starting_x + (Main.Game.MenuSize_X * x), starting_y + (Main.Game.MenuSize_Y * y), Main.Game.MenuSize_X, Main.Game.MenuSize_Y), Color.White, true);

                    Picture? grid = GetPicture(other_inventory.ID + ";x:" + x.ToString() + ",y:" + y.ToString());
                    if (grid != null)
                    {
                        grid.Location = new Location(x, y, 0);
                        Other_GridList.Add(grid);

                        foreach (Item item in other_inventory.Items)
                        {
                            if (item.Location != null &&
                                grid.Region != null &&
                                item.Icon != null &&
                                item.Location.X == x &&
                                item.Location.Y == y)
                            {
                                item.Icon_Region = new Region(grid.Region.X, grid.Region.Y, grid.Region.Width, grid.Region.Height);
                                item.Icon_Image = new Rectangle(0, 0, item.Icon.Width, item.Icon.Height);
                                item.Icon_Visible = true;
                                break;
                            }
                        }
                    }
                }
            }
        }

        private void Resize_Other_Inventory_Grid()
        {
            if (Main.Game == null)
            {
                return;
            }
            if (other_inventory == null)
            {
                return;
            }

            Label? label = GetLabel(other_inventory.Name);
            if (label != null)
            {
                label.Region = new Region(other_inventory_x, other_inventory_y, (Main.Game.MenuSize_X * 4), Main.Game.MenuSize_Y);
            }

            int starting_x = other_inventory_x;
            int starting_y = (int)(other_inventory_y + Main.Game.MenuSize_Y);

            int Y;
            if (other_inventory.Max_Value / 7 >= 1)
            {
                Y = (int)Math.Ceiling(other_inventory.Max_Value / 7);
            }
            else
            {
                Y = 1;
            }

            int X;
            if (other_inventory.Max_Value > 7)
            {
                X = 7;
            }
            else
            {
                X = (int)other_inventory.Max_Value;
            }

            for (int y = 0; y < Y; y++)
            {
                if ((y + 1) * X > other_inventory.Max_Value)
                {
                    X = (int)other_inventory.Max_Value - (y * X);
                }

                for (int x = 0; x < X; x++)
                {
                    Picture? grid = GetPicture(other_inventory.ID + ";x:" + x.ToString() + ",y:" + y.ToString());
                    if (grid != null)
                    {
                        grid.Region = new Region(starting_x + (Main.Game.MenuSize_X * x), starting_y + (Main.Game.MenuSize_Y * y), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);

                        foreach (Item item in other_inventory.Items)
                        {
                            if (item.Location != null &&
                                grid.Region != null &&
                                item.Icon != null &&
                                item.Location.X == x &&
                                item.Location.Y == y)
                            {
                                item.Icon_Region = new Region(grid.Region.X, grid.Region.Y, grid.Region.Width, grid.Region.Height);
                                item.Icon_Image = new Rectangle(0, 0, item.Icon.Width, item.Icon.Height);
                                break;
                            }
                        }
                    }
                }
            }
        }

        private void ExamineItem(Item item)
        {
            if (Main.Game == null)
            {
                return;
            }

            Label? examine = GetLabel("Examine");
            if (examine == null ||
                InputManager.Mouse == null)
            {
                return;
            }

            int width = (int)((Main.Game.MenuSize_X * 4) + (Main.Game.MenuSize_X / 2));
            int height = (int)(Main.Game.MenuSize_Y + (Main.Game.MenuSize_Y / 2));

            string? text = item.Name;

            if (item.Stats.Hunger != 0)
            {
                text += "\nHunger: " + item.Stats.Hunger;
            }
            if (item.Stats.Thirst != 0)
            {
                text += "\nThirst: " + item.Stats.Thirst;
            }
            if (item.Stats.Bladder != 0)
            {
                text += "\nBladder: " + item.Stats.Bladder;
            }
            if (item.Stats.Stamina != 0)
            {
                text += "\nStamina: " + item.Stats.Stamina;
            }
            if (item.Stats.Pain != 0)
            {
                text += "\nPain: " + item.Stats.Pain;
            }
            if (item.Stats.Blood != 0)
            {
                text += "\nBlood: " + item.Stats.Blood;
            }
            if (item.Stats.Paranoia != 0)
            {
                text += "\nParanoia: " + item.Stats.Paranoia;
            }
            if (item.Stats.Consciousness != 0)
            {
                text += "\nConsciousness: " + item.Stats.Consciousness;
            }

            for (int i = 0; i < item.Properties.Count; i++)
            {
                Property property = item.Properties[i];
                if (!CombatUtil.IsWoundType(property))
                {
                    text += "\n" + property.Name + ": " + property.Value;

                    if (i < item.Properties.Count - 1)
                    {
                        height += (int)(Main.Game.MenuSize_Y / 2);
                    }
                }
            }
            
            examine.Text = text;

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

        public override void Load()
        {
            Clear();

            Texture2D? background = Handler.GetTexture("Black");
            Texture2D? frame = Handler.GetTexture("Frame");
            Texture2D? grid_Hover = Handler.GetTexture("Grid_Hover");
            Texture2D? highlight = Handler.GetTexture("Highlight");

            Texture2D? button_Back = Handler.GetTexture("Button_Back");
            Texture2D? button_Back_Hover = Handler.GetTexture("Button_Back_Hover");
            Texture2D? button_Back_Disabled = Handler.GetTexture("Button_Back_Disabled");

            Texture2D? slot_Mask = Handler.GetTexture("Slot_Mask");
            Texture2D? slot_Hat = Handler.GetTexture("Slot_Hat");
            Texture2D? slot_Coat = Handler.GetTexture("Slot_Coat");
            Texture2D? slot_Shirt = Handler.GetTexture("Slot_Shirt");
            Texture2D? slot_Backpack = Handler.GetTexture("Slot_Backpack");
            Texture2D? slot_Glove_Right = Handler.GetTexture("Slot_Glove_Right");
            Texture2D? slot_Pants = Handler.GetTexture("Slot_Pants");
            Texture2D? slot_Glove_Left = Handler.GetTexture("Slot_Glove_Left");
            Texture2D? slot_Weapon_Right = Handler.GetTexture("Slot_Weapon_Right");
            Texture2D? slot_Shoes = Handler.GetTexture("Slot_Shoes");
            Texture2D? slot_Weapon_Left = Handler.GetTexture("Slot_Weapon_Left");

            AddPicture(Handler.GetID(), "Background", background, new Region(0, 0, 0, 0), Color.White * 0.25f, true);

            AddButton(Handler.GetID(), "Close", button_Back, button_Back_Hover, button_Back_Disabled,
                new Region(0, 0, 0, 0), Color.White, true);

            Button? close = GetButton("Close");
            if (close != null)
            {
                close.HoverText = "Close";
            }

            AddButton(Handler.GetID(), "Back", button_Back, button_Back_Hover, button_Back_Disabled,
                new Region(0, 0, 0, 0), Color.White, false);

            Button? back = GetButton("Back");
            if (back != null)
            {
                back.HoverText = "Back";
            }

            AddLabel(AssetManager.Fonts["ControlFont"], Handler.GetID(), "Name", "", Color.White, new Region(0, 0, 0, 0), true);
            AddPicture(Handler.GetID(), "Mask Slot", slot_Mask, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Hat Slot", slot_Hat, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Coat Slot", slot_Coat, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Shirt Slot", slot_Shirt, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Backpack Slot", slot_Backpack, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Right Glove Slot", slot_Glove_Right, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Pants Slot", slot_Pants, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Left Glove Slot", slot_Glove_Left, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Right Weapon Slot", slot_Weapon_Right, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Shoes Slot", slot_Shoes, new Region(0, 0, 0, 0), Color.White, true);
            AddPicture(Handler.GetID(), "Left Weapon Slot", slot_Weapon_Left, new Region(0, 0, 0, 0), Color.White, true);

            AddLabel(AssetManager.Fonts["ControlFont"], Handler.GetID(), "Examine", "", Color.White, frame, new Region(0, 0, 0, 0), false);
            AddPicture(Handler.GetID(), "Highlight", grid_Hover, new Region(0, 0, 0, 0), Color.White, false);
            AddPicture(Handler.GetID(), "SlotHighlight1", highlight, new Region(0, 0, 0, 0), new Color(0, 255, 0, 255), false);
            AddPicture(Handler.GetID(), "SlotHighlight2", highlight, new Region(0, 0, 0, 0), new Color(0, 255, 0, 255), false);

            LoadEquipped();
            LoadInventories();

            if (Main.Game == null)
            {
                return;
            }
            Resize(Main.Game.Resolution);
        }

        public override void Resize(Point point)
        {
            if (Main.Game == null)
            {
                return;
            }

            int x = (int)((Main.Game.ScreenWidth / 2) - Main.Game.MenuSize_X - (Main.Game.MenuSize_X / 2));
            int y = (int)((Main.Game.ScreenHeight / 2) - (Main.Game.MenuSize_Y * 4));

            inventory_y = (int)(y - Main.Game.MenuSize_Y);
            inventory_x = (int)(x + (Main.Game.MenuSize_X * 4));

            other_inventory_y = (int)(y - Main.Game.MenuSize_Y);
            other_inventory_x = (int)(x - (Main.Game.MenuSize_X * 8));

            if (Pictures.Count > 0)
            {
                Picture? background = GetPicture("Background");
                if (background != null)
                {
                    background.Region = new Region(0, 0, Main.Game.ScreenWidth, Main.Game.ScreenHeight);
                }

                Label? name = GetLabel("Name");
                if (name != null)
                {
                    name.Region = new Region(x, y - Main.Game.MenuSize_Y, Main.Game.MenuSize_X * 3, Main.Game.MenuSize_Y);
                }
                
                Picture? slot_Mask = GetPicture("Mask Slot");
                if (slot_Mask != null)
                {
                    slot_Mask.Region = new Region(x, y, Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Hat = GetPicture("Hat Slot");
                if (slot_Hat != null)
                {
                    slot_Hat.Region = new Region(x + Main.Game.MenuSize_X, y, Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Coat = GetPicture("Coat Slot");
                if (slot_Coat != null)
                {
                    slot_Coat.Region = new Region(x, y + Main.Game.MenuSize_Y, Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Shirt = GetPicture("Shirt Slot");
                if (slot_Shirt != null)
                {
                    slot_Shirt.Region = new Region(x + Main.Game.MenuSize_X, y + Main.Game.MenuSize_Y, Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Backpack = GetPicture("Backpack Slot");
                if (slot_Backpack != null)
                {
                    slot_Backpack.Region = new Region(x + (Main.Game.MenuSize_X * 2), y + Main.Game.MenuSize_Y, Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Right_Glove = GetPicture("Right Glove Slot");
                if (slot_Right_Glove != null)
                {
                    slot_Right_Glove.Region = new Region(x, y + (Main.Game.MenuSize_Y * 2), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Pants = GetPicture("Pants Slot");
                if (slot_Pants != null)
                {
                    slot_Pants.Region = new Region(x + Main.Game.MenuSize_X, y + (Main.Game.MenuSize_Y * 2), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Left_Glove = GetPicture("Left Glove Slot");
                if (slot_Left_Glove != null)
                {
                    slot_Left_Glove.Region = new Region(x + (Main.Game.MenuSize_X * 2), y + (Main.Game.MenuSize_Y * 2), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Right_Weapon = GetPicture("Right Weapon Slot");
                if (slot_Right_Weapon != null)
                {
                    slot_Right_Weapon.Region = new Region(x, y + (Main.Game.MenuSize_Y * 3), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Shoes = GetPicture("Shoes Slot");
                if (slot_Shoes != null)
                {
                    slot_Shoes.Region = new Region(x + Main.Game.MenuSize_X, y + (Main.Game.MenuSize_Y * 3), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Picture? slot_Left_Weapon = GetPicture("Left Weapon Slot");
                if (slot_Left_Weapon != null)
                {
                    slot_Left_Weapon.Region = new Region(x + (Main.Game.MenuSize_X * 2), y + (Main.Game.MenuSize_Y * 3), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Button? close = GetButton("Close");
                if (close != null)
                {
                    close.Region = new Region(x + Main.Game.MenuSize_X, y + (Main.Game.MenuSize_Y * 5), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                Button? back = GetButton("Back");
                if (back != null)
                {
                    back.Region = new Region(x - (Main.Game.MenuSize_X * 2), y + (Main.Game.MenuSize_Y * 5), Main.Game.MenuSize_X, Main.Game.MenuSize_Y);
                }

                ResizeEquipped();
                ResizeInventories();
            }
        }

        #endregion
    }
}
