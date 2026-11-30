using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource interruptibleSource;

    [Header("MainMenu & UI")]
    public AudioClip mainMenuMusic;
    public AudioClip UISound;

    [Header("Player and bow")]
    public AudioClip jumpClip;
    public AudioClip takeOffClip;
    public AudioClip bowChargeClip;
    public AudioClip bowReleaseClip;
    public AudioClip arrowHitClip;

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
}