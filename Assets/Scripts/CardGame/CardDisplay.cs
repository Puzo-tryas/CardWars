using System.Collections;
using TMPro;
using UnityEngine;
using static CardData;

/// <summary>
/// Компонент экземпляра карты: хранит ссылку на данные, текущие характеристики,
/// состояние на поле, обновляет UI карты и обрабатывает урон, гибель и анимации.
/// </summary>
/// <remarks>
/// Используется подсистемами руки, ввода, боя, способностей и слота поля.
/// Ссылки на UI-тексты и изображение назначаются в префабе карты.
/// </remarks>
public class CardDisplay : MonoBehaviour
{
    /// <summary>Данные карты (имя, тип, стоимость, базовые характеристики, способности).</summary>
    public CardData cardData;
    /// <summary>Признак принадлежности карты игроку; используется для выбора стороны в способностях.</summary>
    public bool isPlayerCard = true;
    /// <summary>Признак того, что карта уже выложена на поле и участвует в бою.</summary>
    public bool isPlayedOnField = false;
    /// <summary>Базовая атака, к которой возвращается карта при пересчёте аур.</summary>
    public int baseAttack;
    /// <summary>Базовое здоровье, полученное из данных карты.</summary>
    public int baseHP;
    /// <summary>Слот поля, в котором находится карта; заполняется при выкладывании.</summary>
    public LandSlot currentSlot;

    /// <summary>Текст стоимости карты в UI.</summary>
    [Header("Ссылки на UI")]
    public TMP_Text manaText;
    /// <summary>Текст текущей атаки карты в UI.</summary>
    public TMP_Text attackText;
    /// <summary>Текст текущего здоровья карты в UI.</summary>
    public TMP_Text healthText;
    /// <summary>Текст имени карты в UI.</summary>
    public TMP_Text nameText;

    /// <summary>Текущая стоимость карты; при создании равна <see cref="CardData.manaCost"/>.</summary>
    [Header("Текущие характеристики на столе (динамические)")]
    public int currentMana;
    /// <summary>Текущая атака карты с учётом аур и изменений во время боя.</summary>
    public int currentAttack;
    /// <summary>Текущее здоровье карты; уменьшается уроном и определяет гибель при значении 0 или ниже.</summary>
    public int currentHealth;

    /// <summary>Изображение карты в UI; при наличии заменяется спрайтом из <see cref="CardData.cardArt"/>.</summary>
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

    /// <summary>
    /// Применяет данные карты: задаёт имя, стоимость, базовые и текущие характеристики,
    /// изображение и обновляет визуальное отображение.
    /// </summary>
    /// <param name="newData">Данные карты; должен быть не null.</param>
    /// <remarks>
    /// Требует назначенных <c>nameText</c>, <c>manaText</c>, <c>attackText</c> и <c>healthText</c>.
    /// Изображение обновляется только при ненулевых <c>cardArt</c> и <c>cardArtImage</c>.
    /// </remarks>
    public void ApplyCardData(CardData newData)
    {
        cardData = newData;

        currentMana = cardData.manaCost;
        nameText.text = cardData.cardName;

        baseAttack = cardData.attack;
        currentAttack = baseAttack;

        baseHP = cardData.health;
        currentHealth = baseHP;

        if (cardData.cardArt != null && cardArtImage != null)
        {
            cardArtImage.sprite = cardData.cardArt;
        }

        RefreshVisuals();
    }

    /// <summary>
    /// Уменьшает текущее здоровье карты на величину урона, обновляет UI и при нулевом
    /// или отрицательном здоровье запускает гибель карты.
    /// </summary>
    /// <param name="damage">Величина урона; отрицательное значение увеличит здоровье.</param>
    /// <remarks>
    /// Если карта уже умирает, вызов игнорируется. При выживании запускается анимация
    /// вспышки и встряски. После смертельного урона объект карты будет уничтожен
    /// корутиной гибели, поэтому вызывающий код не должен продолжать с ним работать.
    /// </remarks>
    public void TakeDamage(int damage)
    {
        if (isDying) return;

        currentHealth -= damage;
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

    /// <summary>
    /// Обрабатывает гибель карты: освобождает её слот, вызывает способности смерти
    /// и удаления аур, пересчитывает ауры и запускает анимацию уничтожения объекта.
    /// </summary>
    /// <remarks>
    /// Повторный вызов во время анимации ничего не делает. Ищет <see cref="TurnManager"/>
    /// в сцене; при его отсутствии слот и ауры не пересчитываются. Уничтожение объекта
    /// отложено на <c>deathShrinkDuration</c> секунд.
    /// </remarks>
    public void Die()
    {
        if (isDying) return;
        isDying = true;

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

    /// <summary>
    /// Обновляет тексты маны, атаки и здоровья и подсвечивает изменённые характеристики.
    /// </summary>
    /// <remarks>
    /// Требует ненулевых <see cref="cardData"/>, <c>manaText</c>, <c>attackText</c> и <c>healthText</c>.
    /// Для заклинаний и построек тексты атаки и здоровья скрываются. Здоровье ниже
    /// базового отображается красным, выше — зелёным; повышенная атака — зелёным.
    /// </remarks>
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
                healthText.color = Color.white;
            }

            if (currentAttack > cardData.attack)
            {
                attackText.color = Color.green;
            }
            else
            {
                attackText.color = Color.white;
            }
        }
    }

    /// <summary>
    /// Подсвечивает стоимость карты в руке в зависимости от доступности розыгрыша.
    /// </summary>
    /// <param name="canPlay">true — карту можно разыграть по мане и ходу; false — нельзя.</param>
    /// <remarks>
    /// Для карты на поле цвет стоимости сбрасывается в белый. При отсутствии <c>manaText</c>
    /// метод ничего не делает; сам факт возможности розыгрыша не проверяется.
    /// </remarks>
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
