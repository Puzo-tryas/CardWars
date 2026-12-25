using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static CardData;

public class TurnManager : MonoBehaviour
{
    [SerializeField] private DeckManager playerDeck;
    public HandManager playerHandManager;
    [SerializeField] private DeckManager botDeck;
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
    [SerializeField] private float delayBetweenAttacks = 0.3f;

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

    [Header("Экран окончания игры")]
    public TMP_Text gameOverText;
    [SerializeField] private TMP_Text resultDescription;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private Image resultIcon;
    [SerializeField] private Animator bossAnimator;

    public GameObject crosshair;
    public GameObject inGameUI;

    [Header("Объекты на столе")]
    [SerializeField] private GameObject gameThings;
    public GameObject endTurnButton;

    [SerializeField] private InputManager inputManager;

    private List<CardData> playerHand = new List<CardData>();
    private List<CardData> botHand = new List<CardData>();

    public bool turn;
    public bool isGameStarted = false;
    public bool isGamePaused = false;
    private bool isBattling = false;
    private bool isGameOver = false;
    private Sprite victoryIconSprite;
    private Sprite defeatIconSprite;
    private Button gameOverContinueButton;
    private Button gameOverPlayAgainButton;

    public bool IsGameOverScreenVisible => isGameOver;

    private void Awake()
    {
        ResolveGameOverReferences();
        ResolveBossAnimator();
        EnsureGameOverButtons();
        victoryIconSprite = Resources.Load<Sprite>("GameOverIcons/VictoryIcon");
        defeatIconSprite = Resources.Load<Sprite>("GameOverIcons/DefeatIcon");
    }

    public void StartGame()
    {
        if (isGameStarted) return;
        StopAllCoroutines();

        CloseGameOverUI();
        ResetBossAnimation();
        isGamePaused = false;
        isGameStarted = true;

        if (endTurnButton != null)
            endTurnButton.SetActive(true);

        if (crosshair != null)
            crosshair.SetActive(true);

        gameThings.SetActive(true);

        playerHP = 25;
        botHP = 25;
        isBattling = false;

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

        

        manaAtRefresh = playerHandManager != null
            ? Mathf.Max(1f, playerHandManager.currentMana)
            : 1f;

        if (inGameUI != null)
            inGameUI.SetActive(true);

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
                SFXManager.Instance?.PlaySFX(SFXManager.Instance.cardDrawClip, SFXManager.Instance.cardDrawVolume);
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
                SFXManager.Instance?.PlaySFX(SFXManager.Instance.cardDrawClip, SFXManager.Instance.cardDrawVolume);
                botHand.Add(drawnCard);
                botHandManager.AddCardToHand(drawnCard);
            }

            StartCoroutine(BotTurnRoutine());
        }

        UpdateInGameUI();
    }

    public void StartBattlePhase()
    {
        if (isBattling || !isGameStarted) return;

        StartCoroutine(BattlePhaseRoutine());
    }

    private IEnumerator BattlePhaseRoutine()
    {
        isBattling = true;
        yield return new WaitForSeconds(delayBetweenAttacks);

        List<LandSlot> attackingSlots =
            turn ? playerCreatureSlots : botCreatureSlots;

        List<LandSlot> defendingSlots =
            turn ? botCreatureSlots : playerCreatureSlots;

        for (int i = 0; i < 4; i++)
        {
            if (!isGameStarted) break;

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
                    SFXManager.Instance?.PlaySFX(SFXManager.Instance.characterDMG, SFXManager.Instance.characterDMGVolume);
                }
                else
                {
                    playerHP -= attackDamage;
                    SFXManager.Instance?.PlaySFX(SFXManager.Instance.characterDMG, SFXManager.Instance.characterDMGVolume);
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

            LandSlot freeBuildingSlot = null;
            foreach (LandSlot slot in botCreatureSlots)
            {
                if (slot != null && slot.IsBuildingSlotEmpty() && !slot.IsEmpty())
                {
                    freeBuildingSlot = slot;
                    break;
                }
            }

            if (freeBuildingSlot == null)
            {
                foreach (LandSlot slot in botCreatureSlots)
                {
                    if (slot != null && slot.IsBuildingSlotEmpty())
                    {
                        freeBuildingSlot = slot;
                        break;
                    }
                }
            }

            GameObject cardToPlay = null;
            CardDisplay cardComponent = null;

            foreach (GameObject cardObj in botCards)
            {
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

                bool isBuilding =
                cardComponent.cardData != null &&
                cardComponent.cardData.cardType == CardType.Building;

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

                else if (isBuilding && freeBuildingSlot != null)
                {
                    inputManager.MoveCardToSlot(
                        cardComponent,
                        freeBuildingSlot.transform
                    );
                }

                else if (freeSlot != null)
                {
                    inputManager.MoveCardToSlot(
                        cardComponent,
                        freeSlot.transform
                    );
                }

                botHandManager.UpdateCardPositions();
                SFXManager.Instance?.PlaySFX(SFXManager.Instance.cardPlayClip, SFXManager.Instance.cardPlayVolume);

                madeAction = true;

                yield return new WaitForSeconds(0.8f);
            }
        }

        yield return new WaitForSeconds(0.5f);

        if (isGameStarted)
            StartBattlePhase();
    }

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
            if (slot != null)
            {
                if (!slot.IsEmpty())
                {
                    Destroy(slot.currentCardOnSlot.gameObject);
                    slot.currentCardOnSlot = null;
                }
                
                if (!slot.IsBuildingSlotEmpty())
                {
                    Destroy(slot.currentBuildingOnSlot.gameObject);
                    slot.currentBuildingOnSlot = null;
                }
            }
        }
    }

    private void GameOver(bool victory)
    {
        isGameStarted = false;
        isGameOver = true;

        if (endTurnButton != null)
            endTurnButton.SetActive(false);

        if (crosshair != null)
            crosshair.SetActive(false);

        if (inGameUI != null)
            inGameUI.SetActive(false);

        ResolveGameOverReferences();
        EnsureGameOverButtons();

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        if (inputManager != null)
            inputManager.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        UpdateResultIcon(victory);

        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(true);

            if (victory)
            {
                SFXManager.Instance?.PlaySFX(SFXManager.Instance.victory, SFXManager.Instance.victoryVolume);
                gameOverText.text = "ПОБЕДА!";
                gameOverText.color =
                    new Color32(65, 107, 50, 255);
            }
            else
            {
                SFXManager.Instance?.PlaySFX(SFXManager.Instance.fail, SFXManager.Instance.failVolume);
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

        PlayBossReaction(victory);
    }

    /// <summary>
    /// Кнопка "Продолжить": закрывает окно результата и оставляет игрока за столом.
    /// Новый матч не начинается — можно встать со стула по Space или сыграть заново.
    /// </summary>
    public void ContinueGame()
    {
        if (!isGameOver) return;

        CloseGameOverUI();
        isGamePaused = true;

        // Игра окончена, но игрок ещё сидит: карточный ввод не нужен,
        // пока он не встанет (Space).
        if (inputManager != null)
            inputManager.enabled = false;
    }

    /// <summary>
    /// Кнопка "Сыграть снова": закрывает окно результата и запускает новый матч.
    /// </summary>
    public void PlayAgain()
    {
        if (!isGameOver) return;
        StartGame();
    }

    /// <summary>
    /// В окне результата одна кнопка сохранена в сцене (ContinueButton).
    /// Вторая — "Сыграть снова" — создаётся как копия первой, чтобы совпадать по стилю.
    /// </summary>
    private void EnsureGameOverButtons()
    {
        if (gameOverPanel == null) return;

        if (gameOverContinueButton == null)
        {
            Transform continueTransform = gameOverPanel.transform.Find("ContinueButton");
            if (continueTransform != null)
                gameOverContinueButton = continueTransform.GetComponent<Button>();
        }

        if (gameOverPlayAgainButton == null)
        {
            Transform existing = gameOverPanel.transform.Find("PlayAgainButton");
            if (existing != null)
            {
                gameOverPlayAgainButton = existing.GetComponent<Button>();
            }
            else if (gameOverContinueButton != null)
            {
                CreatePlayAgainButton();
            }
        }

        if (gameOverContinueButton != null && gameOverPlayAgainButton != null)
            LayoutGameOverButtons();
    }

    private void CreatePlayAgainButton()
    {
        GameObject copy = Instantiate(
            gameOverContinueButton.gameObject,
            gameOverContinueButton.transform.parent);

        copy.name = "PlayAgainButton";
        gameOverPlayAgainButton = copy.GetComponent<Button>();
        if (gameOverPlayAgainButton == null) return;

        // Сбрасываем унаследованный onClick (он вёл на ContinueGame).
        gameOverPlayAgainButton.onClick = new Button.ButtonClickedEvent();
        gameOverPlayAgainButton.onClick.AddListener(PlayAgain);

        TMP_Text label = copy.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.text = "Сыграть снова";
    }

    private void LayoutGameOverButtons()
    {
        RectTransform continueRect = gameOverContinueButton.GetComponent<RectTransform>();
        RectTransform playAgainRect = gameOverPlayAgainButton.GetComponent<RectTransform>();

        if (continueRect != null && playAgainRect != null)
        {
            float y = continueRect.anchoredPosition.y;
            continueRect.sizeDelta = new Vector2(280f, continueRect.sizeDelta.y);
            playAgainRect.sizeDelta = new Vector2(280f, playAgainRect.sizeDelta.y);
            continueRect.anchoredPosition = new Vector2(150f, y);
            playAgainRect.anchoredPosition = new Vector2(-150f, y);
        }

        TMP_Text continueLabel = gameOverContinueButton.GetComponentInChildren<TMP_Text>(true);
        if (continueLabel != null)
            continueLabel.fontSize = 28f;

        TMP_Text playAgainLabel = gameOverPlayAgainButton.GetComponentInChildren<TMP_Text>(true);
        if (playAgainLabel != null)
            playAgainLabel.fontSize = 28f;
    }

    /// <summary>
    /// Закрывает окно результата, возвращает курсор и управление.
    /// </summary>
    public void CloseGameOverUI()
    {
        ResolveGameOverReferences();
        isGameOver = false;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (inputManager != null)
            inputManager.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void ResolveGameOverReferences()
    {
        if (gameOverPanel == null && gameOverText != null)
        {
            Transform parent = gameOverText.transform.parent;
            if (parent != null)
                gameOverPanel = parent.gameObject;
        }

        if (resultIcon == null && gameOverPanel != null)
        {
            Transform iconTransform = gameOverPanel.transform.Find("ResultIcon");
            if (iconTransform != null)
                resultIcon = iconTransform.GetComponent<Image>();
        }
    }

    private void ResolveBossAnimator()
    {
        if (bossAnimator != null) return;

        foreach (Animator candidate in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude))
        {
            if (candidate.runtimeAnimatorController == null) continue;

            bool isBossController =
                candidate.runtimeAnimatorController.name == "BossSit" ||
                (HasTrigger(candidate, "Win") && HasTrigger(candidate, "Lose"));

            if (isBossController)
            {
                bossAnimator = candidate;
                return;
            }
        }
    }

    private void PlayBossReaction(bool playerVictory)
    {
        ResolveBossAnimator();
        if (bossAnimator == null) return;

        // The Boss — противник: если выиграл игрок, Boss проиграл.
        string triggerName = playerVictory ? "Lose" : "Win";
        if (HasTrigger(bossAnimator, triggerName))
            bossAnimator.SetTrigger(triggerName);
    }

    private void ResetBossAnimation()
    {
        ResolveBossAnimator();
        if (bossAnimator == null) return;

        bossAnimator.ResetTrigger("Win");
        bossAnimator.ResetTrigger("Lose");

        if (bossAnimator.runtimeAnimatorController != null &&
            bossAnimator.HasState(0, Animator.StringToHash("SitGun")))
        {
            bossAnimator.Play("SitGun", 0, 0f);
        }
    }

    private static bool HasTrigger(Animator animator, string triggerName)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger &&
                parameter.name == triggerName)
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateResultIcon(bool victory)
    {
        if (resultIcon == null) return;

        if (victoryIconSprite == null)
            victoryIconSprite = Resources.Load<Sprite>("GameOverIcons/VictoryIcon");
        if (defeatIconSprite == null)
            defeatIconSprite = Resources.Load<Sprite>("GameOverIcons/DefeatIcon");

        Sprite sprite = victory ? victoryIconSprite : defeatIconSprite;
        if (sprite != null)
            resultIcon.sprite = sprite;

        resultIcon.gameObject.SetActive(true);
    }

    public void DrawCardsForSide(bool isPlayer, int count)
    {
        bool drewAnyCard = false;

        for (int i = 0; i < count; i++)
        {
            if (isPlayer)
            {
                CardData drawnCard = playerDeck.DrawCard();

                if (drawnCard != null)
                {
                    drewAnyCard = true;
                    playerHand.Add(drawnCard);
                    playerHandManager.AddCardToHand(drawnCard);
                }
            }
            else
            {
                CardData drawnCard = botDeck.DrawCard();

                if (drawnCard != null)
                {
                    drewAnyCard = true;
                    botHand.Add(drawnCard);
                    botHandManager.AddCardToHand(drawnCard);
                }
            }
        }

        if (drewAnyCard)
        {
            SFXManager.Instance?.PlaySFX(SFXManager.Instance.cardDrawClip, SFXManager.Instance.cardDrawVolume);
        }
    }

    public List<LandSlot> GetSlotsForSide(bool isPlayer)
    {
        return isPlayer
            ? playerCreatureSlots
            : botCreatureSlots;
    }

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

            if (!slot.IsBuildingSlotEmpty())
            {
                CardDisplay building = slot.currentBuildingOnSlot;
                if (building != null && building.cardData != null && building.cardData.abilities != null)
                {
                    foreach (CardAbility ability in building.cardData.abilities)
                    {
                        if (ability != null)
                        {
                            ability.ApplyAura(building, slot, this);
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
