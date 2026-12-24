using UnityEngine;

[CreateAssetMenu(fileName = "NewShield", menuName = "Inventory/Shield")]
public class Shield : Item
{
    public int defensePower;

    public override bool Use()
    {
        if (BattleManager.Instance == null) return false;
        BattleManager.Instance.EquipShield(this);
        return true; // it is in the hand now
    }
}
