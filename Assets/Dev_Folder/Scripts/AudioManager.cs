using UnityEngine;

/// <summary>
/// Centralized audio manager handling background music, 2D sound effects,
/// interruptible/segmented clips, and spatialized 3D SFX.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Sources")]
    public AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource interruptibleSource;

    [Header("MainMenu & UI")]
    public AudioClip mainMenuMusic;
    public AudioClip UISound;
    public AudioClip gameOverClip;

    [Header("Player and bow")]
    public AudioClip walkingClip;
    public AudioClip jumpClip;
    public AudioClip startTakeOffClip;
    public AudioClip fullChargedClip;
    public AudioClip takeOffClip;
    public AudioClip flyingClip;
    public AudioClip bowChargeClip;
    public AudioClip bowReleaseClip;
    public AudioClip arrowHitClip;
    public AudioClip arrowTravelingClip;

    [Header("Islands and ambiance")]
    public AudioClip islandFocusClip;
    public AudioClip islandRecallClip;
    public AudioClip backgroundMusic;
    public AudioClip rewardClip;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void Start()
    {
        if (musicSource == null) return;

        // Prefer gameplay music when available, falling back to main menu music
        AudioClip initialMusic = backgroundMusic != null ? backgroundMusic : mainMenuMusic;
        if (initialMusic != null)
        {
            musicSource.clip = initialMusic;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    #region 2D & Interruptible SFX

    /// <summary>
    /// Plays a one-shot sound effect with subtle random pitch variation.
    /// </summary>
    public void PlaySFX(AudioClip clip, float volume = 1f, float pitchVariation = 0.08f)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        sfxSource.PlayOneShot(clip, volume);
    }

    /// <summary>
    /// Plays a clip on the dedicated interruptible channel, replacing any active sound.
    /// </summary>
    public void PlayInterruptibleSFX(AudioClip clip, float volume = 1f, bool loop = false)
    {
        if (clip == null || interruptibleSource == null) return;

        interruptibleSource.Stop();
        interruptibleSource.clip = clip;
        interruptibleSource.volume = volume;
        interruptibleSource.loop = loop;
        interruptibleSource.Play();
    }

    /// <summary>
    /// Stops playback on the interruptible audio channel if currently playing.
    /// </summary>
    public void StopInterruptibleSFX()
    {
        if (interruptibleSource != null && interruptibleSource.isPlaying)
        {
            interruptibleSource.Stop();
        }
    }

    /// <summary>
    /// Plays a timed clip segment starting at a specific offset using DSP scheduling.
    /// </summary>
    public void PlaySFXSegment(AudioClip clip, float startTime, float duration, float volume = 1f)
    {
        if (clip == null || interruptibleSource == null) return;

        interruptibleSource.Stop();
        interruptibleSource.clip = clip;
        interruptibleSource.volume = volume;
        interruptibleSource.loop = false;
        interruptibleSource.time = Mathf.Clamp(startTime, 0f, clip.length);

        double now = AudioSettings.dspTime;
        interruptibleSource.PlayScheduled(now);
        interruptibleSource.SetScheduledEndTime(now + duration);
    }

    #endregion

    #region Spatial 3D SFX

    /// <summary>
    /// Spawns a temporary 3D audio source at a fixed world position.
    /// </summary>
    public void PlaySFXAtPosition(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) return;

        GameObject tempAudio = CreateTemp3DAudioObject(clip, volume);
        tempAudio.transform.position = position;
    }

    /// <summary>
    /// Spawns a temporary 3D audio source parented to a moving target transform.
    /// </summary>
    public void PlaySFXAttached(AudioClip clip, Transform target, float volume = 1f)
    {
        if (clip == null || target == null) return;

        GameObject tempAudio = CreateTemp3DAudioObject(clip, volume);
        tempAudio.transform.SetParent(target);
        tempAudio.transform.localPosition = Vector3.zero;
    }

    // Instantiates a configured 3D AudioSource and schedules its cleanup
    private GameObject CreateTemp3DAudioObject(AudioClip clip, float volume)
    {
        GameObject tempAudio = new GameObject("Temp3DAudio");

        AudioSource source = tempAudio.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 2f;
        source.maxDistance = 30f;

        source.Play();
        Destroy(tempAudio, clip.length);

        return tempAudio;
    }

    #endregion
}