using UnityEngine;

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
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (backgroundMusic != null && musicSource != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            musicSource.Play();
        }
        else if (mainMenuMusic != null && musicSource != null)
        {
            musicSource.clip = mainMenuMusic;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    public void PlaySFX(AudioClip clip, float volume = 1f, float pitchVariation = 0.08f)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        sfxSource.PlayOneShot(clip, volume);
    }

    public void PlayInterruptibleSFX(AudioClip clip, float volume = 1f, bool loop = false)
    {
        if (clip == null || interruptibleSource == null) return;

        interruptibleSource.Stop();
        interruptibleSource.clip = clip;
        interruptibleSource.volume = volume;
        interruptibleSource.loop = loop;
        interruptibleSource.Play();
    }

    public void StopInterruptibleSFX()
    {
        if (interruptibleSource != null && interruptibleSource.isPlaying)
        {
            interruptibleSource.Stop();
        }
    }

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

    public void PlaySFXAtPosition(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null) return;

        GameObject tempAudio = new GameObject("Temp3DAudio");
        tempAudio.transform.position = position;

        AudioSource source = tempAudio.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 2f;
        source.maxDistance = 30f;

        source.Play();
        Destroy(tempAudio, clip.length);
    }

    public void PlaySFXAttached(AudioClip clip, Transform target, float volume = 1f)
    {
        if (clip == null || target == null) return;

        GameObject tempAudio = new GameObject("Temp3DAudio");
        tempAudio.transform.SetParent(target);
        tempAudio.transform.localPosition = Vector3.zero;

        AudioSource source = tempAudio.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 2f;
        source.maxDistance = 30f;

        source.Play();
        Destroy(tempAudio, clip.length);
    }
}