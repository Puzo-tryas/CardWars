using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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

    [SerializeField] private InputManager inputManager;

    private List<CardData> playerHand = new List<CardData>();
    private List<CardData> botHand = new List<CardData>();

    public bool turn;
    public bool isGameStarted = false;
    public bool isGamePaused = false;

    private void Start()
    {
    }

    public void StartGame()
    {
        if (isGameStarted) return;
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

        for (int i = 0; i <4; i++)
        {
            CardData playerCard = playerDeck.DrawCard();
            if (playerCard != null)
            {
                playerHand.Add(playerCard);
                playerHandManager.AddCardToHand(playerCard);
            }

            CardData botCard = botDeck.DrawCard();
            if (botCard != null)
            {
                botHand.Add(botCard);
                botHandManager.AddCardToHand(botCard);
            }
        }
    }

    public void EndTurn()
    {
        if (isGamePaused) return;

        turn = !turn;
        if (turn)
        {
            playerHandManager.RefreshMana();
            CardData drawnCard = playerDeck.DrawCard();
            if (drawnCard != null)
            {
                playerHand.Add(drawnCard);
                playerHandManager.AddCardToHand(drawnCard);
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
    }

    public void StartBattlePhase()
    {
        if (isGamePaused) return;

        List<LandSlot> attackingSlots = turn ? playerCreatureSlots : botCreatureSlots;
        List<LandSlot> defendingSlots = turn ? botCreatureSlots : playerCreatureSlots;

        for (int i = 0; i < 4; i++)
        {
            LandSlot attackerSlot = attackingSlots[i];
            LandSlot defenderSlot = defendingSlots[i];

            if (attackerSlot.IsEmpty()) continue;

            CardDisplay attackingCard = attackerSlot.currentCardOnSlot;
            int attackDamage = attackingCard.currentAttack;

            if (!defenderSlot.IsEmpty())
            {
                CardDisplay defendingCard = defenderSlot.currentCardOnSlot;
                defendingCard.TakeDamage(attackDamage);
                attackingCard.TakeDamage(defendingCard.currentAttack);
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
                    playerHP -= attackDamage;;
                    CheckGameOver();
                }
            }
        }

        EndTurn();
    }

    private void CheckGameOver()
    {
        if (playerHP <= 0) Debug.Log("ИГРОК ПРОИГРАЛ (HP <= 0)!");
        if (botHP <= 0) Debug.Log("БОТ ПРОИГРАЛ (HP <= 0)!");
    }

    private IEnumerator BotTurnRoutine()
    {
        if (!isGamePaused) yield return null;

        Debug.Log("=== ХОД БОТА НАЧАЛСЯ ===");
        yield return new WaitForSeconds(1.0f);

        bool madeAction = true;

        while (madeAction)
        {
            madeAction = false;
            List<GameObject> botCards = botHandManager.GetCardsInHand();

            GameObject cardToPlay = null;
            CardDisplay cardComponent = null;

            foreach (GameObject cardObj in botCards)
            {
                CardDisplay cd = cardObj.GetComponent<CardDisplay>();
                if (cd != null && cd.currentMana <= botHandManager.currentMana)
                {
                    cardToPlay = cardObj;
                    cardComponent = cd;
                    break;
                }
            }

            if (cardToPlay != null)
            {
                LandSlot freeSlot = null;
                foreach (LandSlot slot in botCreatureSlots)
                {
                    if (slot.IsEmpty())
                    {
                        freeSlot = slot;
                        break;
                    }
                }

                if (freeSlot != null)
                {
                    Debug.Log($"Бот разыгрывает {cardToPlay.name} в слот {freeSlot.gameObject.name}");

                    botHandManager.SpendMana(cardComponent.currentMana);
                    botHandManager.RemoveCardFromHand(cardToPlay);

                    inputManager.MoveCardToSlot(cardComponent, freeSlot.transform);

                    botHandManager.UpdateCardPositions();

                    madeAction = true;
                    yield return new WaitForSeconds(0.8f);
                }
            }
        }

        Debug.Log("=== БОТ ЗАВЕРШИЛ РОЗЫГРЫШ И ПЕРЕДАЕТ ХОД ===");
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
}
