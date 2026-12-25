using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class InventoryItem : MonoBehaviour
{
    public Item item;

    public void Use()
    {
        if (BattleManager.Instance == null)
        {
            GameDialog.Show("Not yet!", "Keep it safe in your bag. You will need it in the battle with the Forsaken Scholar.",
                "Back to the map", null);
            return;
        }
        // A healthy player cannot drink the potion, so it stays in the bag.
        if (item.Use()) GetComponentInParent<InventoryUI>().Remove(this);
    }

    public void Intialize(Item item)
    {
        this.item = item;
        GetComponent<Image>().sprite = item.icon;
    }
}
