using UnityEngine;

public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("Звуки карт и стола")]
    public AudioClip cardPlayClip;
    [Range(0f, 2f)]
    [SerializeField] public float cardPlayVolume = 1f;

    public AudioClip cardDrawClip;
    [Range(0f, 2f)]
    [SerializeField] public float cardDrawVolume = 1f;

    public AudioClip deckShuffleClip;
    [Range(0f, 2f)]
    [SerializeField] public float deckShuffleVolume = 1f;

    [Header("Звуки боя и стула")]
    public AudioClip attackHitClip;
    [Range(0f, 2f)]
    [SerializeField] public float attackHitVolume = 1f;

    public AudioClip cardDeathClip;
    [Range(0f, 2f)]
    [SerializeField] public float cardDeathVolume = 1f;

    public AudioClip endTurnBtnClip;
    [Range(0f, 2f)]
    [SerializeField] public float endTurnBtnVolume = 1f;

    public AudioClip chairFallClip;
    [Range(0f, 2f)]
    [SerializeField] public float chairFallVolume = 1f;

    public AudioClip chairSqueaky;
    [Range(0f, 2f)]
    [SerializeField] public float chairSqueakyVolume = 1f;

    public AudioClip characterDMG;
    [Range(0f, 2f)]
    [SerializeField] public float characterDMGVolume = 1f;

    public AudioClip victory;
    [Range(0f, 2f)]
    [SerializeField] public float victoryVolume = 1f;

    public AudioClip fail;
    [Range(0f, 2f)]
    [SerializeField] public float failVolume = 1f;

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

    public void PlaySFX(AudioClip clip, float sfxVolume)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.PlayOneShot(clip, sfxVolume);
    }
}