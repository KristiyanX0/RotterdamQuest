using Solo.MOST_IN_ONE;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The button in the settings that switches the vibration on and off. The choice is remembered.</summary>
[RequireComponent(typeof(Button))]
public class VibrationSwitch : MonoBehaviour
{
    private const string Key = "settings.vibration";

    [SerializeField] private TMP_Text label;

    public static bool IsOn => PlayerPrefs.GetInt(Key, 1) == 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply() => Most_HapticFeedback.HapticsEnabled = IsOn;

    private void Start()
    {
        GetComponent<Button>().onClick.AddListener(Toggle);
        ShowChoice();
    }

    private void Toggle()
    {
        PlayerPrefs.SetInt(Key, IsOn ? 0 : 1);
        PlayerPrefs.Save();
        Apply();
        ShowChoice();
        Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.MediumImpact); // felt only when it is on
    }

    private void ShowChoice()
    {
        label.text = IsOn ? "VIBRATION: ON" : "VIBRATION: OFF";
        GetComponent<Image>().color = IsOn ? Color.white : new Color(0.65f, 0.65f, 0.65f);
    }
}
