using UnityEngine;
using UnityEngine.UI;

/// <summary>The key in the battle: shows the drawn hint that helps the most at this moment.</summary>
public class BattleHints : MonoBehaviour
{
    public enum Hint { Life, Weapons, Shield, Attacks, Daze }

    private const float LittleLife = 0.4f;

    [SerializeField] private Image target;
    [SerializeField] private HearthHealthManager player;
    [SerializeField] private GameObject shield;
    [Tooltip("In the order of the list Hint.")]
    [SerializeField] private Sprite[] pictures;

    private bool toldAboutAttacks;

    /// <summary>Called by the button of the key.</summary>
    public void Toggle()
    {
        bool open = !target.gameObject.activeSelf;
        target.gameObject.SetActive(open);
        if (!open) return;

        PlatformInputHandler enemy = PlatformInputHandler.Instance;
        Hint hint = Choose(BattleManager.Instance.sword.activeSelf && shield.activeSelf,
            player.currentHealth / player.Max, enemy != null && enemy.IsAttacking, toldAboutAttacks);
        if (hint == Hint.Daze || hint == Hint.Attacks) toldAboutAttacks = !toldAboutAttacks;
        ImageResizer.AdjustImageToSprite(target, pictures[(int)hint]);
    }

    /// <param name="toldAboutAttacks">The two hints about hurting him take turns.</param>
    public static Hint Choose(bool armed, float life, bool attacked, bool toldAboutAttacks)
    {
        if (!armed) return Hint.Weapons;
        if (attacked) return Hint.Shield;
        if (life <= LittleLife) return Hint.Life;
        return toldAboutAttacks ? Hint.Attacks : Hint.Daze;
    }
}
