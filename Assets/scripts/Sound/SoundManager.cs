using UnityEngine;

/// <summary>Plays the short sounds of the game. The choice of the player is remembered.</summary>
public class SoundManager : MonoBehaviour
{
    private const string Key = "settings.sound";

    public static SoundManager Instance { get; private set; }
    public static bool IsOn => PlayerPrefs.GetInt(Key, 1) == 1;

    private AudioSource audioSource;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (!TryGetComponent(out audioSource)) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.mute = !IsOn;
    }

    /// <summary>Does nothing when the scene was opened without the start screen.</summary>
    public static void Play(AudioClip clip)
    {
        if (Instance != null) Instance.PlaySound(clip);
    }

    public void PlaySound(AudioClip clip)
    {
        if (IsOn && clip != null) audioSource.PlayOneShot(clip);
    }

    public void ToggleSound()
    {
        PlayerPrefs.SetInt(Key, IsOn ? 0 : 1);
        PlayerPrefs.Save();
        audioSource.mute = !IsOn;
    }
}
