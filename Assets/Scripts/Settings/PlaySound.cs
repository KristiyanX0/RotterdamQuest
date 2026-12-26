using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class PlaySound : MonoBehaviour
{
    public AudioClip soundClip;

    void Start() => GetComponent<Button>().onClick.AddListener(() => SoundManager.Play(soundClip));
}
