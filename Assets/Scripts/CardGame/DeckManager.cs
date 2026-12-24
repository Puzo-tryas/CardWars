
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class DeckManager : MonoBehaviour
{
    [Header("Настройки колоды")]
    [SerializeField] private List<CardData> allCardsInGame = new List<CardData>();

    private List<CardData> cardsInDeck = new List<CardData>();

    private DeckVisual deckVisual;

    private void ShuffleDeck()
    {
        SFXManager.Instance?.PlaySFX(SFXManager.Instance.deckShuffleClip, SFXManager.Instance.deckShuffleVolume);

        for (int i = 0; i < cardsInDeck.Count; i++)
        {
            CardData temp = cardsInDeck[i];
            int randomIndex = Random.Range(i, cardsInDeck.Count);

            cardsInDeck[i] = cardsInDeck[randomIndex];
            cardsInDeck[randomIndex] = temp;
        }
    }


    public CardData DrawCard()
        {
        if (cardsInDeck.Count <= 0)
        {
            return null;
        }

        CardData drawnCard = cardsInDeck[cardsInDeck.Count - 1];
        cardsInDeck.RemoveAt(cardsInDeck.Count - 1);

        DeckVisual visual = FindObjectsByType<DeckVisual>(
            FindObjectsSortMode.None
        ).FirstOrDefault(v => v.deckManager == this);

        if (visual != null)
        {
            visual.UpdateDeckHeight();
        }
        else
        {
            Debug.LogError(
                "Не найдена визуальная колода для " + gameObject.name
            );
        }

        return drawnCard;
    }


    public List<CardData> GetCardsInDeck()
    {
        return cardsInDeck;
    }

    public void ResetDeck()
    {
        cardsInDeck.Clear();
        cardsInDeck.AddRange(allCardsInGame);
        ShuffleDeck();

        DeckVisual visual = FindObjectsByType<DeckVisual>(FindObjectsSortMode.None)
            .FirstOrDefault(v => v.deckManager == this);

        if (visual != null)
        {
            visual.UpdateDeckHeight();
        }

    }
}
