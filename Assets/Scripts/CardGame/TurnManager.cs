    using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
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
    [SerializeField] private float attackStrikeDuration = 0.3f; // Скорость выпада вперёд
    [SerializeField] private float attackReturnDuration = 0.3f;  // Скорость возврата в слот
    [SerializeField] private float attackJumpHeight = 0.3f;     // Небольшой подскок при атаке
    [SerializeField] private float delayBetweenAttacks = 0.2f;  // Пауза между ударами разных существ

    [Header("UI")]
    [SerializeField] private TMP_Text playerHPText;
    [SerializeField] private TMP_Text botHPText;
    [SerializeField] private TMP_Text turnStatusText;
    [SerializeField] private TMP_Text playerManaText;
    public TMP_Text gameOverText;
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

    public void StartGame()
    {
        if (isGameStarted) return;

        gameThings.SetActive(true);
        playerHP = 25;
        botHP = 25;
        isBattling = false;

        ClearAllCardsOnField();

        if (playerHandManager != null) playerHandManager.ClearHand();
        if (botHandManager != null) botHandManager.ClearHand();
        playerHand.Clear();
        botHand.Clear();

        if (playerDeck != null) playerDeck.ResetDeck();
        if (botDeck != null) botDeck.ResetDeck();

        isGameStarted = true;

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
            playerHandManager.RefreshMana();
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
            playerHandManager.RefreshMana();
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

    public void StartBattlePhase()
    {
        // Не даём запустить бой повторно, если существа уже дерутся
        if (isBattling || !isGameStarted) return;
        StartCoroutine(BattlePhaseRoutine());
    }

    private IEnumerator BattlePhaseRoutine()
    {
        isBattling = true;

        List<LandSlot> attackingSlots = turn ? playerCreatureSlots : botCreatureSlots;
        List<LandSlot> defendingSlots = turn ? botCreatureSlots : playerCreatureSlots;

        for (int i = 0; i < 4; i++)
        {
            if (!isGameStarted) break;

            LandSlot attackerSlot = attackingSlots[i];
            LandSlot defenderSlot = defendingSlots[i];

            if (attackerSlot == null || attackerSlot.IsEmpty()) continue;

            CardDisplay attackingCard = attackerSlot.currentCardOnSlot;
            if (attackingCard == null) continue;

            int attackDamage = attackingCard.currentAttack;
            if (attackDamage <= 0) continue; // Существа с 0 атаки не делают выпад

            // Определяем цель для анимации удара (либо вражеская карта, либо немного за слот противника)
            Vector3 startPos = attackerSlot.transform.position;
            Vector3 targetPos;

            if (defenderSlot != null && !defenderSlot.IsEmpty() && defenderSlot.currentCardOnSlot != null)
            {
                // Бьём чуть ближе центра вражеской карты, чтобы красиво столкнуться краями
                targetPos = Vector3.Lerp(startPos, defenderSlot.transform.position, 0.8f);
            }
            else
            {
                // Если напротив пусто — бьём вперёд в сторону вражеского героя
                Vector3 direction = (defenderSlot.transform.position - startPos).normalized;
                targetPos = defenderSlot.transform.position + direction * 0.25f;
            }

            // 1. Анимация резкого выпада вперёд
            float elapsed = 0f;
            while (elapsed < attackStrikeDuration)
            {
                if (attackingCard == null) break;

                elapsed += Time.deltaTime;
                float t = elapsed / attackStrikeDuration;
                // Ускорение перед ударом (Ease-In)
                t = t * t;

                Vector3 pos = Vector3.Lerp(startPos, targetPos, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * attackJumpHeight;
                attackingCard.transform.position = pos;

                yield return null;
            }

            // 2. Момент столкновения — наносим урон!
            if (defenderSlot != null && !defenderSlot.IsEmpty() && defenderSlot.currentCardOnSlot != null)
            {
                CardDisplay defendingCard = defenderSlot.currentCardOnSlot;
                defendingCard.TakeDamage(attackDamage);
                if (attackingCard != null)
                {
                    attackingCard.TakeDamage(defendingCard.currentAttack);
                }
            }
            else
            {
                if (turn)
                {
                    botHP -= attackDamage;
                    CheckGameOver();
                }
                else
                {
                    playerHP -= attackDamage;
                    CheckGameOver();
                }
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.25f, 0.012f);

                UpdateInGameUI();
            }

            // 3. Анимация возврата атакующей карты в свой слот (если она выжила)
            if (attackingCard != null)
            {
                Vector3 strikePos = attackingCard.transform.position;
                elapsed = 0f;

                while (elapsed < attackReturnDuration)
                {
                    if (attackingCard == null) break;

                    elapsed += Time.deltaTime;
                    float t = elapsed / attackReturnDuration;
                    t = 1f - Mathf.Pow(1f - t, 2f);

                    attackingCard.transform.position = Vector3.Lerp(strikePos, startPos, t);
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
        if (playerHP <= 0)
        {
            GameOver();
            gameOverText.text = "Вы проиграли!";
            gameOverText.color = Color.red;
        }

        if (botHP <= 0)
        {
            GameOver();
            gameOverText.text = "Вы Победили!";
            gameOverText.color = Color.green;
        }
    }

    [SerializeField] private float waitingTime = 1f;
    private IEnumerator BotTurnRoutine()
    {
        yield return new WaitForSeconds(2.0f);

        bool madeAction = true;

        while (madeAction)
        {
            while (isGamePaused)
            {
                yield return null;
            }

            madeAction = false;
            List<GameObject> botCards = botHandManager.GetCardsInHand();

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
                CardDisplay cd = cardObj.GetComponent<CardDisplay>();
                if (cd == null) continue;

                cd.isPlayerCard = false;

                // Проверяем ману
                if (cd.currentMana > botHandManager.currentMana) continue;

                bool isSpell = cd.cardData != null && cd.cardData.cardType == CardType.Spell;

                // --- НАЧАЛО НОВОГО БЛОКА ---
                if (isSpell)
                {
                    bool isUseful = true;
                    if (cd.cardData.abilities != null)
                    {
                        foreach (CardAbility ability in cd.cardData.abilities)
                        {
                            if (ability != null && !ability.CanBotPlay(cd, this))
                            {
                                isUseful = false;
                                break;
                            }
                        }
                    }

                    // Если заклинание сейчас бесполезно (например, стол пустой), пропускаем карту
                    if (!isUseful) continue;
                }
                // --- КОНЕЦ НОВОГО БЛОКА ---

                if (isSpell || freeSlot != null)
                {
                    cardToPlay = cardObj;
                    cardComponent = cd;
                    break;
                }
            }

            if (cardToPlay != null && cardComponent != null)
            {
                botHandManager.SpendMana(cardComponent.currentMana);
                botHandManager.RemoveCardFromHand(cardToPlay);

                bool isSpell = cardComponent.cardData != null && cardComponent.cardData.cardType == CardType.Spell;

                if (isSpell)
                {
                    // Активируем способности заклинания
                    if (cardComponent.cardData.abilities != null)
                    {
                        foreach (CardAbility ability in cardComponent.cardData.abilities)
                        {
                            if (ability != null)
                            {
                                ability.OnPlay(cardComponent, null, this);
                            }
                        }
                    }

                    Destroy(cardToPlay);
                }
                else if (freeSlot != null)
                {
                    inputManager.MoveCardToSlot(cardComponent, freeSlot.transform);
                }

                botHandManager.UpdateCardPositions();

                madeAction = true;
                yield return new WaitForSeconds(0.8f);
            }
        }

        yield return new WaitForSeconds(0.5f);

        StartBattlePhase();
    }

    public void ClearSlotForCard(CardDisplay deadCard)
    {
        foreach (LandSlot slot in botCreatureSlots)
        {
            if (slot != null && slot.currentCardOnSlot == deadCard)
            {
                slot.currentCardOnSlot = null;
                return;
            }
        }

        foreach (LandSlot slot in playerCreatureSlots)
        {
            if (slot != null && slot.currentCardOnSlot == deadCard)
            {
                slot.currentCardOnSlot = null;
                return;
            }
        }
    }

    public void UpdateInGameUI()
    {
        if (!isGameStarted) return;

        if (playerHPText != null) playerHPText.text = $"Ваше HP: {playerHP}";
        if (botHPText != null) botHPText.text = $"Бот HP: {botHP}";

        if (playerManaText != null && playerHandManager != null)
        {
            playerManaText.text = $"Мана: {playerHandManager.currentMana}";
        }

        if (turnStatusText != null)
        {
            turnStatusText.text = turn ? "ВАШ ХОД" : "ХОД БОТА";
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

    private void GameOver()
    {
        endTurnButton.SetActive(false);
        crosshair.SetActive(false);
        inGameUI.SetActive(false);
        isGameStarted = false;
        gameOverText.gameObject.SetActive(true);
    }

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

    public List<LandSlot> GetSlotsForSide(bool isPlayer)
    {
        return isPlayer ? playerCreatureSlots : botCreatureSlots;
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
                if (card.cardData != null)
                {
                    foreach (CardAbility ability in card.cardData.abilities)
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
