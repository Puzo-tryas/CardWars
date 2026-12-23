using UnityEngine;

public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("Звуки карт и стола")]
    public AudioClip cardPlayClip;
    public AudioClip cardDrawClip;
    public AudioClip deckShuffleClip;

    [Header("Звуки боя и стула")]
    public AudioClip attackHitClip;
    public AudioClip cardDeathClip;
    public AudioClip endTurnBtnClip;
    public AudioClip chairFallClip;
    public AudioClip chairSqueaky;

    [Header("Настройки")]
    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 0.7f;

    private AudioSource sfxSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.PlayOneShot(clip, sfxVolume);
    }
}