using UnityEngine;

[CreateAssetMenu(fileName = "NewPotion", menuName = "Inventory/Potion")]
public class Potion : Item
{
    public int healAmount;

    public override bool Use() => BattleManager.Instance != null && BattleManager.Instance.HealPlayer(healAmount);
}
