using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager instance;
    public InventoryData inventoryData;
    public InventoryUI inventoryUI;

    void Awake()
    {
        if (instance == null) instance = this;
        inventoryData.Load();
    }

    void Start() => Refresh();

    public void AddItemToInventory(Item item)
    {
        inventoryData.AddItem(item);
        Refresh();
    }

    /// <summary>Reads the saved items again, for example after starting over.</summary>
    public void Reload()
    {
        inventoryData.Load();
        Refresh();
    }

    private void Refresh() => inventoryUI.SyncInventory(inventoryData.inventory);
}
