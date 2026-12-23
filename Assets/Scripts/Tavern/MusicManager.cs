using System.Collections;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    [Header("Аудиоклипы")]
    [SerializeField] private AudioClip tavernClip;
    [SerializeField] private AudioClip battleClip;
    [SerializeField] private AudioClip tavernAmbienceClip; // Шум таверны

    [Header("Настройки громкости музыки")]
    [Range(0f, 1f)]
    [SerializeField] private float maxVolume = 0.4f;
    [SerializeField] private float fadeDuration = 2.0f;

    [Header("Настройки шума таверны")]
    [Range(0f, 1f)]
    [SerializeField] private float ambienceVolume = 0.35f;       // Громкость в таверне
    [Range(0f, 1f)]
    [SerializeField] private float ambienceBattleVolume = 0.15f; // Приглушённая громкость во время боя

    private AudioSource tavernSource;
    private AudioSource battleSource;
    private AudioSource ambienceSource;
    private Coroutine transitionCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        tavernSource = gameObject.AddComponent<AudioSource>();
        battleSource = gameObject.AddComponent<AudioSource>();
        ambienceSource = gameObject.AddComponent<AudioSource>();

        SetupSource(tavernSource, tavernClip);
        SetupSource(battleSource, battleClip);
        SetupSource(ambienceSource, tavernAmbienceClip);
    }

    private void SetupSource(AudioSource source, AudioClip clip)
    {
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }

    private void Start()
    {
        if (ambienceSource.clip != null)
        {
            ambienceSource.Play();
        }
        PlayTavernMusic();
    }

    public void PlayTavernMusic()
    {
        SwitchTrack(tavernSource, battleSource, ambienceVolume);
    }

    public void PlayBattleMusic()
    {
        SwitchTrack(battleSource, tavernSource, ambienceBattleVolume);
    }

    private void SwitchTrack(AudioSource fadeInSource, AudioSource fadeOutSource, float targetAmbienceVol)
    {
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        transitionCoroutine = StartCoroutine(CrossfadeRoutine(fadeInSource, fadeOutSource, targetAmbienceVol));
    }

    private IEnumerator CrossfadeRoutine(AudioSource fadeInSource, AudioSource fadeOutSource, float targetAmbienceVol)
    {
        if (fadeInSource.clip != null && !fadeInSource.isPlaying)
        {
            fadeInSource.Play();
        }

        float startInVolume = fadeInSource.volume;
        float startOutVolume = fadeOutSource.volume;
        float startAmbienceVolume = ambienceSource.volume;
        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            float t = timer / fadeDuration;

            fadeInSource.volume = Mathf.Lerp(startInVolume, maxVolume, t);
            fadeOutSource.volume = Mathf.Lerp(startOutVolume, 0f, t);
            ambienceSource.volume = Mathf.Lerp(startAmbienceVolume, targetAmbienceVol, t);

            yield return null;
        }

        fadeInSource.volume = maxVolume;
        fadeOutSource.volume = 0f;
        ambienceSource.volume = targetAmbienceVol;

        if (fadeOutSource.isPlaying)
        {
            fadeOutSource.Pause();
        }
    }
}
