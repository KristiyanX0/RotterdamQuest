using UnityEngine;
using UnityEngine.UI;

/// <summary>A short-lived picture: a fading copy of a weapon or one of the square sparks. Removes itself.</summary>
public class WeaponSpark : MonoBehaviour
{
    private const int Sparks = 22;

    private static readonly Color[] SparkColors =
    {
        Color.white, new Color(0.31f, 0.9f, 1f), new Color(1f, 0.89f, 0.37f),
    };

    private Image image;
    private Vector2 speed;
    private float growth;
    private float seconds;
    private float age;
    private float alpha;

    /// <summary>The copy that a fast weapon leaves behind.</summary>
    public static void Shadow(Image weapon, Color color) => Copy(weapon, color, 0f, 0.16f);

    /// <summary>A copy that grows and fades when the weapon lands.</summary>
    public static void Flash(Image weapon) => Copy(weapon, new Color(1f, 1f, 1f, 0.7f), 2.2f, 0.25f);

    /// <summary>Pixels that fly out in all directions.</summary>
    public static void Burst(RectTransform weapon) =>
        Burst(weapon, weapon.sizeDelta.x / 2f + 70f); // start where the weapon does not cover them

    /// <param name="edge">How far from the middle they start.</param>
    public static void Burst(RectTransform weapon, float edge)
    {
        for (int i = 0; i < Sparks; i++)
        {
            float angle = (i + Random.value) / Sparks * Mathf.PI * 2f;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            WeaponSpark spark = Create(weapon, SparkColors[i % SparkColors.Length], Random.Range(0.3f, 0.5f));
            RectTransform rect = spark.image.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one / 2f; // some pictures are stretched over the page, a spark is not
            rect.sizeDelta = Vector2.one * (Random.Range(2, 6) * 9f); // whole pixels of the artwork
            rect.localPosition = weapon.localPosition + (Vector3)(direction * edge);
            spark.speed = direction * Random.Range(900f, 1700f);
            spark.growth = -1.2f;
        }
    }

    private static void Copy(Image weapon, Color color, float growth, float seconds)
    {
        RectTransform from = weapon.rectTransform;
        WeaponSpark copy = Create(from, color, seconds);
        RectTransform rect = copy.image.rectTransform;
        copy.image.sprite = weapon.sprite;
        copy.growth = growth;
        rect.sizeDelta = from.sizeDelta;
        rect.localRotation = from.localRotation;
        rect.localScale = from.localScale;
    }

    private static WeaponSpark Create(RectTransform weapon, Color color, float seconds)
    {
        var spark = new GameObject("WeaponSpark", typeof(RectTransform), typeof(Image)).AddComponent<WeaponSpark>();
        spark.image = spark.GetComponent<Image>();
        spark.image.color = color;
        spark.image.raycastTarget = false;
        spark.alpha = color.a;
        spark.seconds = seconds;
        RectTransform rect = spark.image.rectTransform;
        rect.SetParent(weapon.parent, false);
        rect.SetSiblingIndex(weapon.GetSiblingIndex()); // behind the weapon
        rect.anchorMin = weapon.anchorMin;
        rect.anchorMax = weapon.anchorMax;
        rect.anchoredPosition = weapon.anchoredPosition;
        return spark;
    }

    // Nothing may hang in the air when its page is opened again.
    private void OnDisable() => Destroy(gameObject);

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= seconds)
        {
            Destroy(gameObject);
            return;
        }
        RectTransform rect = image.rectTransform;
        rect.anchoredPosition += speed * Time.deltaTime;
        rect.localScale += Vector3.one * (growth * Time.deltaTime);
        Color color = image.color;
        color.a = alpha * (1f - age / seconds);
        image.color = color;
    }
}
