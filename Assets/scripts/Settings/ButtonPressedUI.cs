using UnityEngine;
using UnityEngine.UI;

/// <summary>A button with two pictures that changes on every press.</summary>
public class ButtonSePressedUI : MonoBehaviour
{
    public bool isPressed = false;
    public Sprite pressedSprite;
    public Sprite unpressedSprite;

    public void OnButtonClicked() => Show(!isPressed);

    public void Show(bool pressed)
    {
        isPressed = pressed;
        GetComponent<Image>().sprite = pressed ? pressedSprite : unpressedSprite;
    }
}
