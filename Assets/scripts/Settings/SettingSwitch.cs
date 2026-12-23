using UnityEngine;

/// <summary>Shows the remembered choice on the music and sound buttons when the game starts.</summary>
[RequireComponent(typeof(ButtonSePressedUI))]
public class SettingSwitch : MonoBehaviour
{
    public enum Setting { Music, Sound }

    public Setting setting;

    void Start()
    {
        bool isOn = setting == Setting.Music ? AudioManager.IsOn : SoundManager.IsOn;
        GetComponent<ButtonSePressedUI>().Show(!isOn);
    }
}
