using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [SerializeField]
    private RectTransform contentPanel;
    [SerializeField]
    private TextMeshProUGUI text;
    [SerializeField]
    private GameObject itemSlotPrefab;

    /// <summary>Shows exactly the given items.</summary>
    public void SyncInventory(List<Item> items)
    {
        for (int i = contentPanel.childCount - 1; i >= 0; i--)
        {
            Transform slot = contentPanel.GetChild(i);
            slot.SetParent(null, false); // Destroy waits for the end of the frame, but the count must be right now
            Destroy(slot.gameObject);
        }

        foreach (Item item in items) AddSlot(item);

        RefreshLayout();
        text.text = contentPanel.childCount + (contentPanel.childCount == 1 ? " ITEM" : " ITEMS");
    }

    private void AddSlot(Item item)
    {
        if (item == null) return;
        GameObject slot = Instantiate(itemSlotPrefab, contentPanel);
        slot.GetComponentInChildren<InventoryItem>().Intialize(item);
        slot.name = item.itemName; // Naming for debugging
    }

    private void RefreshLayout()
    {
        if (contentPanel.childCount == 0) return;

        float slotWidth = ((RectTransform)contentPanel.GetChild(0)).sizeDelta.x;
        float spacing = contentPanel.GetComponent<HorizontalLayoutGroup>().spacing;
        float neededWidth = slotWidth * contentPanel.childCount + spacing * (contentPanel.childCount - 1);
        if (neededWidth > contentPanel.sizeDelta.x)
            contentPanel.sizeDelta = new Vector2(neededWidth, contentPanel.sizeDelta.y);

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentPanel);
    }
}
