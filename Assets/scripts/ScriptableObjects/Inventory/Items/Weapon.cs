using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Inventory/Weapon")]
public class Weapon : Item
{
    public int attackPower;

    public override bool Use()
    {
        if (BattleManager.Instance != null) BattleManager.Instance.EquipWeapon(this);
        return false;
    }
}
