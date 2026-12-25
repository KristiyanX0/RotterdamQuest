using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Inventory/Weapon")]
public class Weapon : Item
{
    public int attackPower;

    public override bool Use()
    {
        if (BattleManager.Instance == null) return false;
        BattleManager.Instance.EquipWeapon(this);
        return true; // it is in the hand now
    }
}
