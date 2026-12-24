using System.Collections.Generic;
using UnityEngine;

// GameAudio: Plays the game sound effects and the button click sound.
public class GameAudio : MonoBehaviour
{
    public static GameAudio instance;

    [Header("Output")]
    // The single 2D source everything plays through.
    public AudioSource source;

    // Scales every sound in the game.
    public float masterVolume = 1f;

    [Header("Anti-buzz")]
    // Shortest gap between two plays of the SAME clip, in real seconds.
    public float minGap = 0.06f;

    [Header("Economy and UI")]
    public AudioClip gold;
    public float goldVolume = 0.45f;

    public AudioClip build;
    public float buildVolume = 0.9f;

    public AudioClip click;
    public float clickVolume = 0.7f;

    [Header("Losing ground")]
    public AudioClip leak;
    public float leakVolume = 1.6f;

    [Header("Waves and outcome")]
    public AudioClip waveIncoming;
    public float waveVolume = 0.7f;

    public AudioClip victory;
    public AudioClip defeat;
    public float outcomeVolume = 1f;

    // When each clip was last played, so a clip can refuse to retrigger too soon.
    private Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();

    void Awake()
    {
        instance = this;

        if (source == null)
        {
            source = GetComponent<AudioSource>();
        }

        if (source != null)
        {
            // 2D:
            source.spatialBlend = 0f;
            source.playOnAwake = false;
            source.loop = false;
        }
    }

    // The one way anything in the game makes a noise.
    public static void Play(AudioClip clip, float volume)
    {
        if (clip == null || instance == null || instance.source == null)
        {
            return;
        }

        instance.PlayNow(clip, volume);
    }

    void PlayNow(AudioClip clip, float volume)
    {
        float now = Time.unscaledTime;
        float last;

        if (lastPlayed.TryGetValue(clip, out last))
        {
            if (now - last < minGap)
            {
                return;
            }
        }

        lastPlayed[clip] = now;
        // Up to 2:
        source.PlayOneShot(clip, Mathf.Clamp(volume * masterVolume, 0f, 2f));
    }

    // Named helpers for the shared clips.
    public static void PlayGold()
    {
        if (instance != null) Play(instance.gold, instance.goldVolume);
    }

    public static void PlayBuild()
    {
        if (instance != null) Play(instance.build, instance.buildVolume);
    }

    public static void PlayClick()
    {
        if (instance != null) Play(instance.click, instance.clickVolume);
    }

    public static void PlayLeak()
    {
        if (instance != null) Play(instance.leak, instance.leakVolume);
    }

    public static void PlayWaveIncoming()
    {
        if (instance != null) Play(instance.waveIncoming, instance.waveVolume);
    }

    public static void PlayVictory()
    {
        if (instance != null) Play(instance.victory, instance.outcomeVolume);
    }

    public static void PlayDefeat()
    {
        if (instance != null) Play(instance.defeat, instance.outcomeVolume);
    }
}
