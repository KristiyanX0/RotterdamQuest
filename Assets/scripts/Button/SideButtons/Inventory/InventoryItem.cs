using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class InventoryItem : MonoBehaviour
{
    private static readonly Color Empty = new Color(1f, 1f, 1f, 0.3f);

    public Item item;

    public void Use()
    {
        if (item.Use()) GetComponent<Image>().color = Empty;
    }

    public void Intialize(Item item)
    {
        this.item = item;
        GetComponent<Image>().sprite = item.icon;
    }
}
