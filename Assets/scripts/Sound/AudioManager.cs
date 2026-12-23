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
    private AudioSource audioSource;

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
        audioSource.mute = !IsOn;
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
        audioSource.clip = music;
        if (music != null) audioSource.Play();
        else audioSource.Stop();
    }

    public void ToggleMute()
    {
        PlayerPrefs.SetInt(Key, IsOn ? 0 : 1);
        PlayerPrefs.Save();
        audioSource.mute = !IsOn;
    }
}
