using System.Collections.Generic;
using System;
using UnityEngine;

public class TurnManager : MonoBehaviour
{
    [SerializeField] private DeckManager playerDeck;
    [SerializeField] private HandManager playerHandManager;
    [SerializeField] private DeckManager botDeck;
    [SerializeField] private HandManager botHandManager;

    private List<CardData> playerHand = new List<CardData>();
    private List<CardData> botHand = new List<CardData>();

    public Boolean turn;

    private void Start()
    {
        StartGame();
    }

    void StartGame()
    {
        int randomTurn = UnityEngine.Random.Range(0, 2);
        if (randomTurn == 0)
        {
            turn = false;
            botHandManager.RefreshMana();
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
                playerHand.Add(drawnCard);
                playerHandManager.AddCardToHand(drawnCard);
            }
        }
    }

}
