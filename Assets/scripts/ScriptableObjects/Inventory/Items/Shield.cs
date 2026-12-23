using UnityEngine;

[CreateAssetMenu(fileName = "NewShield", menuName = "Inventory/Shield")]
public class Shield : Item
{
    public int defensePower;

    public override bool Use()
    {
        if (BattleManager.Instance != null) BattleManager.Instance.EquipShield(this);
        return false;
    }
}
