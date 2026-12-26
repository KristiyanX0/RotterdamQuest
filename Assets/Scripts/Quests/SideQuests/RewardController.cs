using System.Collections.Generic;
using UnityEngine;

public class RewardController : MonoBehaviour
{
    public List<Item> allRewards = new List<Item>();

    public void AddToInventory(string itemName)
    {
        Item reward = allRewards.Find(item => item.itemName == itemName);
        if (reward == null)
        {
            Debug.LogError("There is no reward called " + itemName);
            return;
        }
        InventoryManager.instance.AddItemToInventory(reward);
    }
}
