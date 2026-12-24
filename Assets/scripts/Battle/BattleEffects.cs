using System.Collections;
using Solo.MOST_IN_ONE;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows what a hit does: red light and shaking when it lands, sparks when the shield stops it.</summary>
public class BattleEffects : MonoBehaviour
{
    private const float HitSeconds = 0.4f;
    private const float ShakeDistance = 26f;

    private static readonly Color Red = new Color(0.93f, 0.1f, 0.3f);

    [SerializeField] private HearthHealthManager player;
    [SerializeField] private Image shield;
    [Tooltip("The sword and the shield move by themselves and stay out of this list.")]
    [SerializeField] private RectTransform[] shaken;

    private Image light;
    private Vector2[] homes;
    private Coroutine hit;

    private void OnEnable()
    {
        player.Changed += OnHealth;
        player.Blocked += OnBlocked;
    }

    private void OnDisable()
    {
        player.Changed -= OnHealth;
        player.Blocked -= OnBlocked;
    }

    private void OnHealth(float before, float now)
    {
        if (now >= before) return;
        if (hit == null)
        {
            homes = new Vector2[shaken.Length];
            for (int i = 0; i < shaken.Length; i++) homes[i] = shaken[i].anchoredPosition;
        }
        else StopCoroutine(hit);
        hit = StartCoroutine(ShowHit());
    }

    private void OnBlocked()
    {
        if (!shield.isActiveAndEnabled) return;
        WeaponSpark.Flash(shield);
        WeaponSpark.Burst(shield.rectTransform);
        Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.RigidImpact);
    }

    private IEnumerator ShowHit()
    {
        if (light == null) light = CreateLight();
        light.gameObject.SetActive(true);
        for (float time = 0f; time < HitSeconds; time += Time.deltaTime)
        {
            float left = 1f - time / HitSeconds;
            light.color = new Color(Red.r, Red.g, Red.b, 0.5f * left);
            var offset = new Vector2(Mathf.Sin(time * 85f), Mathf.Cos(time * 70f) * 0.6f) * (ShakeDistance * left);
            for (int i = 0; i < shaken.Length; i++) shaken[i].anchoredPosition = homes[i] + offset;
            yield return null;
        }
        for (int i = 0; i < shaken.Length; i++) shaken[i].anchoredPosition = homes[i];
        light.gameObject.SetActive(false);
        hit = null;
    }

    private Image CreateLight()
    {
        var image = new GameObject("HitLight", typeof(RectTransform)).AddComponent<Image>();
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.SetParent(shield.GetComponentInParent<Canvas>(true).rootCanvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        return image;
    }
}
