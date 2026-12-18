using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static CardData;

/// <summary>
/// Координирует карточную партию: хранит ссылки на колоды, руки и слоты поля,
/// управляет ходами, боевой фазой, добором карт, пересчётом аур, интерфейсом
/// партии и завершением игры.
/// </summary>
/// <remarks>
/// Компонент размещается на сцене, зависимости назначаются в инспекторе.
/// Вызывается из InputManager, EndTurnButton, ChairInteraction и способностей карт.
/// </remarks>
public class TurnManager : MonoBehaviour
{
    [SerializeField] private DeckManager playerDeck;
    /// <summary>Менеджер руки игрока: добор карт, мана, очистка руки и отображение карт.</summary>
    public HandManager playerHandManager;
    [SerializeField] private DeckManager botDeck;
    /// <summary>Менеджер руки бота: добор карт, мана, очистка руки и отображение карт.</summary>
    public HandManager botHandManager;

    [Header("Слоты существ")]
    [SerializeField] private List<LandSlot> playerCreatureSlots;
    [SerializeField] private List<LandSlot> botCreatureSlots;

    [Header("HP")]
    [SerializeField] private int playerHP = 25;
    [SerializeField] private int botHP = 25;

    [Header("Настройки анимации боя")]
    [SerializeField] private float attackStrikeDuration = 0.3f;
    [SerializeField] private float attackReturnDuration = 0.3f;
    [SerializeField] private float attackJumpHeight = 0.3f;
    [SerializeField] private float delayBetweenAttacks = 0.2f;

    [Header("UI")]
    [SerializeField] private TMP_Text playerHPText;
    [SerializeField] private TMP_Text botHPText;
    [SerializeField] private TMP_Text turnStatusText;
    [SerializeField] private TMP_Text playerManaText;

    [SerializeField] private Image playerHPFill;
    [SerializeField] private Image botHPFill;
    [SerializeField] private Image manaFill;
    [SerializeField] private Image turnBackground;

    private float manaAtRefresh = 1f;

    private static readonly Color32 playerTurnColor =
        new Color32(65, 107, 50, 255);

    private static readonly Color32 botTurnColor =
        new Color32(116, 58, 71, 255);

    /// <summary>Текст на экране окончания игры с результатом «ПОБЕДА!» или «ПОРАЖЕНИЕ».</summary>
    [Header("Экран окончания игры")]
    public TMP_Text gameOverText;

    [SerializeField] private GameObject gameOverOverlay;
    [SerializeField] private TMP_Text resultDescription;
    [SerializeField] private Image resultIcon;
    [SerializeField] private Sprite victoryIcon;
    [SerializeField] private Sprite defeatIcon;

    [Header("Управление")]
    [SerializeField] private CameraControll cameraControll;

    /// <summary>Объект прицела, который скрывается на время боя и экрана результата.</summary>
    public GameObject crosshair;
    /// <summary>Корневой объект игрового интерфейса партии.</summary>
    public GameObject inGameUI;

    [Header("Подсказка перед игрой")]
    [SerializeField] private GameObject sitHint;

    [Header("Объекты на столе")]
    [SerializeField] private GameObject gameThings;
    /// <summary>Кнопка завершения хода; включается на время партии.</summary>
    public GameObject endTurnButton;

    [SerializeField] private InputManager inputManager;

    private List<CardData> playerHand = new List<CardData>();
    private List<CardData> botHand = new List<CardData>();

    /// <summary>Текущая сторона хода: true — ход игрока, false — ход бота.</summary>
    public bool turn;
    /// <summary>Признак того, что партия запущена и ещё не завершена.</summary>
    public bool isGameStarted = false;
    /// <summary>Признак паузы партии; выставляется при вставании из-за стола.</summary>
    public bool isGamePaused = false;

    private bool isBattling = false;

    private void Awake()
    {
        if (inGameUI != null)
            inGameUI.SetActive(false);

        if (gameOverOverlay != null)
            gameOverOverlay.SetActive(false);

        if (sitHint != null)
            sitHint.SetActive(true);
    }

    /// <summary>
    /// Сбрасывает поле, руки, колоды и здоровье сторон, выбирает первого ходящего,
    /// выдаёт стартовые карты и показывает игровой интерфейс.
    /// </summary>
    /// <remarks>
    /// Если партия уже запущена (<see cref="isGameStarted"/> равен true), метод ничего не делает.
    /// Требует назначенных в инспекторе менеджеров рук, колод и UI-элементов партии.
    /// </remarks>
    public void StartGame()
    {
        if (isGameStarted) return;

        StopAllCoroutines();

        if (sitHint != null)
            sitHint.SetActive(false);

        if (gameOverOverlay != null)
            gameOverOverlay.SetActive(false);

        if (cameraControll != null)
            cameraControll.SetResultMenu(false);

        gameThings.SetActive(true);

        playerHP = 25;
        botHP = 25;

        isBattling = false;
        isGamePaused = false;

        ClearAllCardsOnField();

        if (playerHandManager != null)
            playerHandManager.ClearHand();

        if (botHandManager != null)
            botHandManager.ClearHand();

        playerHand.Clear();
        botHand.Clear();

        if (playerDeck != null)
            playerDeck.ResetDeck();

        if (botDeck != null)
            botDeck.ResetDeck();

        isGameStarted = true;

        manaAtRefresh = playerHandManager != null
            ? Mathf.Max(1f, playerHandManager.currentMana)
            : 1f;

        if (inGameUI != null)
            inGameUI.SetActive(true);

        if (endTurnButton != null)
            endTurnButton.SetActive(true);

        if (crosshair != null)
            crosshair.SetActive(true);

        int randomTurn = UnityEngine.Random.Range(0, 2);

        if (randomTurn == 0)
        {
            turn = false;

            botHandManager.RefreshMana();

            StartCoroutine(BotTurnRoutine());
        }
        else
        {
            turn = true;

            RefreshPlayerMana();
        }

        DrawCardsForSide(true, 4);
        DrawCardsForSide(false, 4);

        UpdateInGameUI();
    }

    /// <summary>
    /// Передаёт ход другой стороне, восстанавливает ману и добирает карту;
    /// при переходе хода боту запускает корутину его действий.
    /// </summary>
    /// <remarks>
    /// Вне запущенной партии ничего не делает. Боевая фаза должна быть завершена
    /// до вызова; метод не проверяет <see cref="isGamePaused"/> и флаг боя.
    /// </remarks>
    public void EndTurn()
    {
        if (!isGameStarted) return;

        turn = !turn;

        if (turn)
        {
            RefreshPlayerMana();

            CardData drawnCard = playerDeck.DrawCard();

            if (drawnCard != null)
            {
                playerHand.Add(drawnCard);

                playerHandManager.AddCardToHand(drawnCard);
                playerHandManager.UpdateCardPositions();
            }
        }
        else
        {
            botHandManager.RefreshMana();

            CardData drawnCard = botDeck.DrawCard();

            if (drawnCard != null)
            {
                botHand.Add(drawnCard);

                botHandManager.AddCardToHand(drawnCard);
            }

            StartCoroutine(BotTurnRoutine());
        }

        UpdateInGameUI();
    }

    /// <summary>
    /// Запускает корутину боевой фазы для текущей стороны хода.
    /// </summary>
    /// <remarks>
    /// Ничего не делает, если бой уже идёт или партия не запущена. Метод не проверяет
    /// <see cref="turn"/>; ограничение на запуск только в ход игрока задаёт вызывающий код.
    /// </remarks>
    public void StartBattlePhase()
    {
        if (isBattling || !isGameStarted)
            return;

        StartCoroutine(BattlePhaseRoutine());
    }

    private IEnumerator BattlePhaseRoutine()
    {
        isBattling = true;

        List<LandSlot> attackingSlots =
            turn ? playerCreatureSlots : botCreatureSlots;

        List<LandSlot> defendingSlots =
            turn ? botCreatureSlots : playerCreatureSlots;

        for (int i = 0; i < 4; i++)
        {
            if (!isGameStarted)
                break;

            LandSlot attackerSlot = attackingSlots[i];
            LandSlot defenderSlot = defendingSlots[i];

            if (attackerSlot == null || attackerSlot.IsEmpty())
                continue;

            if (defenderSlot == null)
                continue;

            CardDisplay attackingCard =
                attackerSlot.currentCardOnSlot;

            if (attackingCard == null)
                continue;

            int attackDamage = attackingCard.currentAttack;

            if (attackDamage <= 0)
                continue;

            Vector3 startPos = attackerSlot.transform.position;
            Vector3 targetPos;

            if (!defenderSlot.IsEmpty() &&
                defenderSlot.currentCardOnSlot != null)
            {
                targetPos = Vector3.Lerp(
                    startPos,
                    defenderSlot.transform.position,
                    0.8f
                );
            }
            else
            {
                Vector3 direction =
                    (defenderSlot.transform.position - startPos)
                    .normalized;

                targetPos =
                    defenderSlot.transform.position +
                    direction * 0.25f;
            }

            float elapsed = 0f;

            while (elapsed < attackStrikeDuration)
            {
                if (attackingCard == null)
                    break;

                elapsed += Time.deltaTime;

                float t = elapsed / attackStrikeDuration;
                t = t * t;

                Vector3 pos =
                    Vector3.Lerp(startPos, targetPos, t);

                pos.y +=
                    Mathf.Sin(t * Mathf.PI) * attackJumpHeight;

                attackingCard.transform.position = pos;

                yield return null;
            }

            if (!defenderSlot.IsEmpty() &&
                defenderSlot.currentCardOnSlot != null)
            {
                CardDisplay defendingCard =
                    defenderSlot.currentCardOnSlot;

                int defenderAttack = defendingCard.currentAttack;

                defendingCard.TakeDamage(attackDamage);

                if (attackingCard != null)
                {
                    attackingCard.TakeDamage(defenderAttack);
                }
            }
            else
            {
                if (turn)
                {
                    botHP -= attackDamage;
                }
                else
                {
                    playerHP -= attackDamage;
                }

                UpdateInGameUI();

                CheckGameOver();

                if (CameraShake.Instance != null)
                {
                    CameraShake.Instance.Shake(0.25f, 0.012f);
                }
            }

            if (attackingCard != null)
            {
                Vector3 strikePos =
                    attackingCard.transform.position;

                elapsed = 0f;

                while (elapsed < attackReturnDuration)
                {
                    if (attackingCard == null)
                        break;

                    elapsed += Time.deltaTime;

                    float t = elapsed / attackReturnDuration;
                    t = 1f - Mathf.Pow(1f - t, 2f);

                    attackingCard.transform.position =
                        Vector3.Lerp(strikePos, startPos, t);

                    yield return null;
                }

                if (attackingCard != null)
                {
                    attackingCard.transform.position = startPos;
                }
            }

            yield return new WaitForSeconds(delayBetweenAttacks);
        }

        isBattling = false;

        if (isGameStarted)
        {
            EndTurn();
        }
    }

    private void CheckGameOver()
    {
        if (!isGameStarted) return;

        if (playerHP <= 0)
        {
            GameOver(false);
        }
        else if (botHP <= 0)
        {
            GameOver(true);
        }
    }

    [SerializeField] private float waitingTime = 1f;

    private IEnumerator BotTurnRoutine()
    {
        yield return new WaitForSeconds(2.0f);

        bool madeAction = true;

        while (madeAction && isGameStarted)
        {
            while (isGamePaused && isGameStarted)
            {
                yield return null;
            }

            if (!isGameStarted)
                yield break;

            madeAction = false;

            List<GameObject> botCards =
                botHandManager.GetCardsInHand();

            LandSlot freeSlot = null;

            foreach (LandSlot slot in botCreatureSlots)
            {
                if (slot != null && slot.IsEmpty())
                {
                    freeSlot = slot;
                    break;
                }
            }

            GameObject cardToPlay = null;
            CardDisplay cardComponent = null;

            foreach (GameObject cardObj in botCards)
            {
                if (cardObj == null)
                    continue;

                CardDisplay cd =
                    cardObj.GetComponent<CardDisplay>();

                if (cd == null)
                    continue;

                cd.isPlayerCard = false;

                if (cd.currentMana > botHandManager.currentMana)
                    continue;

                bool isSpell =
                    cd.cardData != null &&
                    cd.cardData.cardType == CardType.Spell;

                if (isSpell)
                {
                    bool isUseful = true;

                    if (cd.cardData.abilities != null)
                    {
                        foreach (CardAbility ability
                                 in cd.cardData.abilities)
                        {
                            if (ability != null &&
                                !ability.CanBotPlay(cd, this))
                            {
                                isUseful = false;
                                break;
                            }
                        }
                    }

                    if (!isUseful)
                        continue;
                }

                if (isSpell || freeSlot != null)
                {
                    cardToPlay = cardObj;
                    cardComponent = cd;
                    break;
                }
            }

            if (cardToPlay != null && cardComponent != null)
            {
                botHandManager.SpendMana(
                    cardComponent.currentMana
                );

                botHandManager.RemoveCardFromHand(cardToPlay);

                bool isSpell =
                    cardComponent.cardData != null &&
                    cardComponent.cardData.cardType ==
                    CardType.Spell;

                if (isSpell)
                {
                    if (cardComponent.cardData.abilities != null)
                    {
                        foreach (CardAbility ability
                                 in cardComponent.cardData.abilities)
                        {
                            if (ability != null)
                            {
                                ability.OnPlay(
                                    cardComponent,
                                    null,
                                    this
                                );
                            }
                        }
                    }

                    Destroy(cardToPlay);
                }
                else if (freeSlot != null)
                {
                    inputManager.MoveCardToSlot(
                        cardComponent,
                        freeSlot.transform
                    );
                }

                botHandManager.UpdateCardPositions();

                madeAction = true;

                yield return new WaitForSeconds(0.8f);
            }
        }

        yield return new WaitForSeconds(0.5f);

        if (isGameStarted)
            StartBattlePhase();
    }

    /// <summary>
    /// Освобождает слот, в котором находится указанная карта: ищет её сначала на поле бота,
    /// затем на поле игрока и обнуляет первую найденную ссылку <see cref="LandSlot.currentCardOnSlot"/>.
    /// </summary>
    /// <param name="deadCard">Карта, которую нужно убрать из слота; может быть null.</param>
    /// <remarks>
    /// Не уничтожает объект карты и не очищает <see cref="CardDisplay.currentSlot"/>.
    /// Если совпадение не найдено, ничего не делает.
    /// </remarks>
    public void ClearSlotForCard(CardDisplay deadCard)
    {
        foreach (LandSlot slot in botCreatureSlots)
        {
            if (slot != null &&
                slot.currentCardOnSlot == deadCard)
            {
                slot.currentCardOnSlot = null;
                return;
            }
        }

        foreach (LandSlot slot in playerCreatureSlots)
        {
            if (slot != null &&
                slot.currentCardOnSlot == deadCard)
            {
                slot.currentCardOnSlot = null;
                return;
            }
        }
    }

    private void RefreshPlayerMana()
    {
        playerHandManager.RefreshMana();

        manaAtRefresh =
            Mathf.Max(1f, playerHandManager.currentMana);
    }

    private void LateUpdate()
    {
        if (isGameStarted)
        {
            UpdateInGameUI();
        }
    }

    /// <summary>
    /// Обновляет тексты и полосы здоровья, ману, подпись хода и цвет фона хода.
    /// </summary>
    /// <remarks>
    /// Вне запущенной партии ничего не делает. Каждый элемент UI проверяется на null,
    /// поэтому часть ссылок можно не назначать. Вызывается из LateUpdate и после действий.
    /// </remarks>
    public void UpdateInGameUI()
    {
        if (!isGameStarted) return;

        if (playerHPText != null)
        {
            playerHPText.text =
                $"{Mathf.Max(0, playerHP)} / 25 HP";
        }

        if (botHPText != null)
        {
            botHPText.text =
                $"{Mathf.Max(0, botHP)} / 25 HP";
        }

        if (playerHPFill != null)
        {
            playerHPFill.fillAmount =
                Mathf.Clamp01(playerHP / 25f);
        }

        if (botHPFill != null)
        {
            botHPFill.fillAmount =
                Mathf.Clamp01(botHP / 25f);
        }

        if (playerHandManager != null)
        {
            var mana = playerHandManager.currentMana;

            if (playerManaText != null)
            {
                playerManaText.text =
                    $"Мана: {Mathf.Max(0, mana)}";
            }

            if (manaFill != null)
            {
                manaFill.fillAmount =
                    Mathf.Clamp01(mana / manaAtRefresh);
            }
        }

        if (turnStatusText != null)
        {
            turnStatusText.text =
                turn ? "ВАШ ХОД" : "ХОД ПРОТИВНИКА";
        }

        if (turnBackground != null)
        {
            turnBackground.color =
                turn ? playerTurnColor : botTurnColor;
        }
    }

    private void ClearAllCardsOnField()
    {
        List<LandSlot> allSlots = new List<LandSlot>();

        allSlots.AddRange(playerCreatureSlots);
        allSlots.AddRange(botCreatureSlots);

        foreach (LandSlot slot in allSlots)
        {
            if (slot != null && !slot.IsEmpty())
            {
                Destroy(slot.currentCardOnSlot.gameObject);

                slot.currentCardOnSlot = null;
            }
        }
    }

    private void GameOver(bool victory)
    {
        isGameStarted = false;

        if (sitHint != null)
            sitHint.SetActive(false);

        if (endTurnButton != null)
            endTurnButton.SetActive(false);

        if (crosshair != null)
            crosshair.SetActive(false);

        if (inGameUI != null)
            inGameUI.SetActive(false);

        if (gameOverOverlay != null)
            gameOverOverlay.SetActive(true);

        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(true);

            if (victory)
            {
                gameOverText.text = "ПОБЕДА!";

                gameOverText.color =
                    new Color32(65, 107, 50, 255);
            }
            else
            {
                gameOverText.text = "ПОРАЖЕНИЕ";

                gameOverText.color =
                    new Color32(165, 45, 45, 255);
            }
        }

        if (resultDescription != null)
        {
            resultDescription.text = victory
                ? "Вы одолели противника"
                : "Противник оказался сильнее";
        }

        if (resultIcon != null)
        {
            resultIcon.sprite =
                victory ? victoryIcon : defeatIcon;
        }

        if (cameraControll != null)
        {
            cameraControll.SetResultMenu(true);
        }
    }

    /// <summary>
    /// Закрывает экран результата и возвращает игрока к столу, подготавливая сцену
    /// к следующей партии: очищает поле и руки, сбрасывает флаги боя и паузы.
    /// </summary>
    /// <remarks>
    /// Ничего не делает, если партия ещё запущена. Требует <c>cameraControll</c> и успешного
    /// выхода из-за стола; при ошибке пишет предупреждение в лог. Здоровье и колоды
    /// сбрасываются только в <see cref="StartGame"/>.
    /// </remarks>
    public void ContinueGame()
    {
        if (isGameStarted)
            return;

        if (cameraControll == null)
        {
            Debug.LogWarning("CameraControll не подключён");
            return;
        }

        if (!cameraControll.LeaveTable())
        {
            Debug.LogWarning("Не удалось выйти из-за стола");
            return;
        }

        StopAllCoroutines();

        isBattling = false;
        isGamePaused = false;

        ClearAllCardsOnField();

        if (playerHandManager != null)
            playerHandManager.ClearHand();

        if (botHandManager != null)
            botHandManager.ClearHand();

        playerHand.Clear();
        botHand.Clear();

        if (gameOverOverlay != null)
            gameOverOverlay.SetActive(false);

        if (inGameUI != null)
            inGameUI.SetActive(false);

        cameraControll.SetResultMenu(false);

        if (sitHint != null)
            sitHint.SetActive(true);
    }

    /// <summary>
    /// Добирает указанное число карт из колоды выбранной стороны и добавляет их в её руку.
    /// </summary>
    /// <param name="isPlayer">true — колода и рука игрока, false — бота.</param>
    /// <param name="count">Число попыток добора; при отрицательном значении цикл не выполняется.</param>
    /// <remarks>
    /// Пустая колода возвращает null, и такая карта пропускается. Метод не возвращает число
    /// фактически добранных карт и требует назначенных колоды и менеджера руки.
    /// </remarks>
    public void DrawCardsForSide(bool isPlayer, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (isPlayer)
            {
                CardData drawnCard = playerDeck.DrawCard();

                if (drawnCard != null)
                {
                    playerHand.Add(drawnCard);

                    playerHandManager.AddCardToHand(drawnCard);
                }
            }
            else
            {
                CardData drawnCard = botDeck.DrawCard();

                if (drawnCard != null)
                {
                    botHand.Add(drawnCard);

                    botHandManager.AddCardToHand(drawnCard);
                }
            }
        }
    }

    /// <summary>
    /// Возвращает список слотов существ выбранной стороны.
    /// </summary>
    /// <param name="isPlayer">true — слоты игрока, false — слоты бота.</param>
    /// <returns>Внутренний список <see cref="List{LandSlot}"/>, а не его копия.</returns>
    /// <remarks>
    /// Изменение возвращённой коллекции меняет состояние <see cref="TurnManager"/>.
    /// Вызывающий код должен только читать список.
    /// </remarks>
    public List<LandSlot> GetSlotsForSide(bool isPlayer)
    {
        return isPlayer
            ? playerCreatureSlots
            : botCreatureSlots;
    }

    /// <summary>
    /// Пересчитывает текущую атаку всех карт на поле: сбрасывает её к базовой,
    /// применяет ауры всех способностей и обновляет визуальное отображение карт.
    /// </summary>
    /// <remarks>
    /// Обходит слоты обеих сторон; способность <see cref="CardAbility.ApplyAura"/>
    /// вызывается для каждой карты с ненулевым списком способностей. Метод не вызывает
    /// <see cref="CardAbility.RemoveAura"/> и требует корректных <see cref="CardDisplay.cardData"/>
    /// и ссылок на UI-тексты карт. Вызывается при размещении и гибели карт.
    /// </remarks>
    public void RecalculateAuras()
    {
        List<LandSlot> allSlots = new List<LandSlot>();

        allSlots.AddRange(playerCreatureSlots);
        allSlots.AddRange(botCreatureSlots);

        foreach (LandSlot slot in allSlots)
        {
            if (slot != null && !slot.IsEmpty())
            {
                CardDisplay card = slot.currentCardOnSlot;

                card.currentAttack = card.baseAttack;
            }
        }

        foreach (LandSlot slot in allSlots)
        {
            if (slot != null && !slot.IsEmpty())
            {
                CardDisplay card = slot.currentCardOnSlot;

                if (card.cardData != null &&
                    card.cardData.abilities != null)
                {
                    foreach (CardAbility ability
                             in card.cardData.abilities)
                    {
                        if (ability != null)
                        {
                            ability.ApplyAura(card, slot, this);
                        }
                    }
                }
            }
        }

        foreach (LandSlot slot in allSlots)
        {
            if (slot != null && !slot.IsEmpty())
            {
                slot.currentCardOnSlot.RefreshVisuals();
            }
        }
    }
}
