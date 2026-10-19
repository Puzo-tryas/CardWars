using System.Collections.Generic;
using UnityEngine;

public class TurnManager : MonoBehaviour
{
    [SerializeField] private DeckManager playerDeck;
    [SerializeField] private HandManager playerHandManager;
    [SerializeField] private DeckManager botDeck;
    [SerializeField] private HandManager botHandManager;

    private List<CardData> playerHand = new List<CardData>();
    private List<CardData> botHand = new List<CardData>();

    private void Start()
    {
        StartGame();
    }

    void StartGame()
    {
        for (int i = 0; i <4; i++)
        {
            CardData playerCard = playerDeck.DrawCard();
            if (playerCard != null)
            {
                playerHand.Add(playerCard);
                playerHandManager.AddCardToHand(playerCard);
                Debug.Log($"Игрок взял карту: {playerCard.cardName}");
            }

            CardData botCard = botDeck.DrawCard();
            if (botCard != null)
            {
                botHand.Add(botCard);
                botHandManager.AddCardToHand(botCard);
                Debug.Log($"Бот взял карту: {botCard.cardName}");
            }
        }
    }
}
