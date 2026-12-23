using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class Item : ScriptableObject
{
    public string itemName;
    public Sprite icon;
    public ItemType itemType;

    public enum ItemType { Potion, Weapon, Shield, Other }

    /// <summary>Items work only in the battle. Returns true when nothing is left of the item.</summary>
    public virtual bool Use() => false;
}
