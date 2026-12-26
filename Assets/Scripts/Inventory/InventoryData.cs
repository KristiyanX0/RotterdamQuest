using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The items of the player. They are saved by name, because an asset forgets its changes
/// when a build switches scenes or restarts.
/// </summary>
[CreateAssetMenu(fileName = "NewInventoryData", menuName = "Inventory/Inventory Data")]
public class InventoryData : ScriptableObject
{
    [Tooltip("Every item that exists in the game. Needed to load the saved items.")]
    public List<Item> catalog = new List<Item>();

    [NonSerialized] public List<Item> inventory = new List<Item>(); // Stores collected items

    public void Load()
    {
        inventory = GameProgress.Items
            .Select(name => catalog.Find(item => item != null && item.itemName == name))
            .Where(item => item != null)
            .ToList();
    }

    public void AddItem(Item item)
    {
        // Going back a page and forward again must not give the same reward twice.
        if (item == null || inventory.Contains(item)) return;
        inventory.Add(item);
        Save();
    }

    public void AddItem(List<Item> items) => items.ForEach(AddItem);

    public void RemoveItem(Item item)
    {
        if (inventory.Remove(item)) Save();
    }

    private void Save() => GameProgress.SetItems(inventory.Select(item => item.itemName));
}
