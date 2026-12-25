using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Plays the music of each scene. The choice of the player is remembered.</summary>
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    private const string Key = "settings.music";

    public static AudioManager Instance { get; private set; }
    public static bool IsOn => PlayerPrefs.GetInt(Key, 1) == 1;

    [System.Serializable]
    public class SceneMusic
    {
        public string sceneName;
        public AudioClip musicClip;
    }

    public List<SceneMusic> sceneMusicList;
    private const float FadeSeconds = 1f;

    private AudioSource audioSource; // the music that plays or gets louder
    private AudioSource fading; // the music of the previous scene
    private float volume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            gameObject.SetActive(false); // Destroy waits for the end of the frame, and it must not play until then
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;
        fading = gameObject.AddComponent<AudioSource>();
        fading.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
        fading.playOnAwake = false;
        fading.loop = true;
        volume = audioSource.volume;
        audioSource.mute = fading.mute = !IsOn;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AudioClip music = sceneMusicList.Find(entry => entry.sceneName == scene.name)?.musicClip;
        if (audioSource.clip == music && audioSource.isPlaying) return;
        (audioSource, fading) = (fading, audioSource);
        audioSource.clip = music;
        audioSource.volume = fading.isPlaying ? 0f : volume; // the first music starts at once
        if (music != null) audioSource.Play();
        else audioSource.Stop();
    }

    private void Update()
    {
        float step = volume * Mathf.Min(Time.unscaledDeltaTime, 0.05f) / FadeSeconds;
        if (audioSource.volume < volume) audioSource.volume = Mathf.Min(audioSource.volume + step, volume);
        if (!fading.isPlaying) return;
        fading.volume -= step;
        if (fading.volume > 0f) return;
        fading.Stop();
        fading.clip = null; // lets go of the memory
    }

    public void ToggleMute()
    {
        PlayerPrefs.SetInt(Key, IsOn ? 0 : 1);
        PlayerPrefs.Save();
        audioSource.mute = fading.mute = !IsOn;
    }
}
