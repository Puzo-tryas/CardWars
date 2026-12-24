using System.Collections;
using TMPro;
using UnityEngine;
using static CardData;

public class CardDisplay : MonoBehaviour
{
    public CardData cardData;
    public bool isPlayerCard = true;
    public bool isPlayedOnField = false;
    public int baseAttack;
    public int baseHP;
    public LandSlot currentSlot;

    [Header("Ссылки на UI")]
    public TMP_Text manaText;
    public TMP_Text attackText;
    public TMP_Text healthText;
    public TMP_Text nameText;
    public TMP_Text typeText;
    public TMP_Text descriptionText;

    [Header("Текущие характеристики на столе (динамические)")]
    public int currentMana;
    public int currentAttack;
    public int currentHealth;

    [Header("Ссылка на картинку всей карты")]
    public UnityEngine.UI.Image cardArtImage;

    [Header("Настройки эффектов урона и гибели")]
    [SerializeField] private float damageFlashDuration = 0.22f;
    [SerializeField] private float shakeIntensity = 0.08f;
    [SerializeField] private float deathShrinkDuration = 0.25f;

    private Renderer visualRenderer;
    private Color originalVisualColor = Color.white;
    private Color originalArtColor = Color.white;
    private bool isDying = false;

    private void Awake()
    {
        // Ищем Renderer либо на дочернем "Visual", либо на самой карте
        Transform visual = transform.Find("Visual");
        visualRenderer = visual != null ? visual.GetComponent<Renderer>() : GetComponent<Renderer>();

        if (visualRenderer != null)
        {
            originalVisualColor = visualRenderer.material.color;
        }
        if (cardArtImage != null)
        {
            originalArtColor = cardArtImage.color;
        }
    }

    void Start()
    {
        if (cardData != null)
        {
            ApplyCardData(cardData);
        }
    }

    public void ApplyCardData(CardData newData)
    {
        cardData = newData;

        currentMana = cardData.manaCost;
        nameText.text = cardData.cardName;

        baseAttack = cardData.attack;
        currentAttack = baseAttack;

        baseHP = cardData.health;
        currentHealth = baseHP;

        nameText.text = cardData.cardName;

        if (cardData.cardType == CardData.CardType.Building)
        {
            typeText.text = "Строение";
        }
        if (cardData.cardType == CardData.CardType.Spell)
        {
            typeText.text = "Заклинание";
        }
        if (cardData.cardType == CardData.CardType.Creature)
        {
            typeText.text = "Существо";
        }

        descriptionText.text = "";
        foreach (CardAbility ability in cardData.abilities)
        {
            if (ability != null && !string.IsNullOrEmpty(ability.description))
            {
                descriptionText.text += ability.description + "\n";
            }
        }


        if (cardData.cardArt != null && cardArtImage != null)
        {
            cardArtImage.sprite = cardData.cardArt;
        }

        RefreshVisuals();
    }

    public void TakeDamage(int damage)
    {
        if (isDying) return;

        currentHealth -= damage;
        SFXManager.Instance?.PlaySFX(SFXManager.Instance.attackHitClip, SFXManager.Instance.attackHitVolume);

        RefreshVisuals();

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        // Если карта выжила — запускаем вспышку красным и встряску
        StopCoroutine(nameof(AnimateDamageRoutine));
        StartCoroutine(AnimateDamageRoutine());
    }

    public void Die()
    {
        if (isDying) return;
        isDying = true;
        SFXManager.Instance?.PlaySFX(SFXManager.Instance.cardDeathClip, SFXManager.Instance.cardDeathVolume);

        TurnManager turnManager = Object.FindFirstObjectByType<TurnManager>();
        if (turnManager != null)
        {
            turnManager.ClearSlotForCard(this);
        }

        if (cardData != null && cardData.abilities != null)
        {
            foreach (CardAbility ability in cardData.abilities)
            {
                if (ability != null)
                {
                    ability.OnDeath(this, currentSlot, turnManager);
                    ability.RemoveAura(this, currentSlot, turnManager);
                }
            }
        }

        if (turnManager != null)
        {
            turnManager.RecalculateAuras();
        }

        // Запускаем красивую анимацию гибели (вспышка + схлопывание) перед Destroy
        StartCoroutine(AnimateDeathRoutine());
    }

    private IEnumerator AnimateDamageRoutine()
    {
        Transform visual = transform.Find("Visual");
        Transform targetTransform = visual != null ? visual : transform;
        Vector3 startLocalPos = targetTransform.localPosition;

        float elapsed = 0f;
        while (elapsed < damageFlashDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / damageFlashDuration;

            // Плавный переход от ярко-красного обратно к родному цвету
            Color flashColor = Color.Lerp(Color.red, Color.white, t);
            SetCardTint(flashColor);

            // Лёгкая тряска, которая затухает к концу
            float currentShake = shakeIntensity * (1f - t);
            Vector3 randomOffset = new Vector3(
                Random.Range(-currentShake, currentShake),
                0f,
                Random.Range(-currentShake, currentShake)
            );
            targetTransform.localPosition = startLocalPos + randomOffset;

            yield return null;
        }

        SetCardTint(Color.white);
        targetTransform.localPosition = startLocalPos;
    }

    private IEnumerator AnimateDeathRoutine()
    {
        SetCardTint(Color.red);

        Vector3 startScale = transform.localScale;
        float elapsed = 0f;

        while (elapsed < deathShrinkDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / deathShrinkDuration;
            // Плавное ускорение схлопывания
            t = t * t;

            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            yield return null;
        }

        Destroy(gameObject);
    }

    private void SetCardTint(Color tint)
    {
        if (visualRenderer != null)
        {
            visualRenderer.material.color = originalVisualColor * tint;
        }
        if (cardArtImage != null)
        {
            cardArtImage.color = originalArtColor * tint;
        }
    }

    public void RefreshVisuals()
    {
        bool isCreature = cardData.cardType == CardType.Creature;

        if (attackText != null) attackText.gameObject.SetActive(isCreature);
        if (healthText != null) healthText.gameObject.SetActive(isCreature);

        manaText.text = currentMana.ToString();
        attackText.text = currentAttack.ToString();
        healthText.text = currentHealth.ToString();

        if (cardData != null)
        {
            if (currentHealth < cardData.health)
            {
                healthText.color = Color.red;
            }
            else if (currentHealth > cardData.health)
            {
                healthText.color = Color.green;
            }
            else
            {
                healthText.color = Color.black;
            }

            if (currentAttack > cardData.attack)
            {
                attackText.color = Color.green;
            }
            else
            {
                attackText.color = Color.black;
            }
        }
    }

    public void UpdatePlayableHighlight(bool canPlay)
    {
        if (manaText == null) return;

        if (isPlayedOnField)
        {
            manaText.color = Color.white;
            return;
        }

        manaText.color = canPlay ? Color.green : new Color(0.65f, 0.65f, 0.65f, 1f);
    }
}
