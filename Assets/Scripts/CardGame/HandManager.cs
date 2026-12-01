using System.Collections.Generic;
using UnityEngine;

public class HandManager : MonoBehaviour
{
    [Header("Настройки руки")]
    [SerializeField] private Transform handCenterPoint;

    [SerializeField] private float cardSpacing = 1.5f;

    [Header("Шаблон карты")]
    [SerializeField] private GameObject cardPrefab;

    private List<GameObject> cardsInHand = new List<GameObject>();

    [SerializeField] private int maxMana = 2;
    public int currentMana;

    public List<GameObject> GetCardsInHand()
    {
        return cardsInHand;
    }

    public void AddCardToHand(CardData data)
    {
        GameObject newCard = Instantiate(cardPrefab, handCenterPoint.position, Quaternion.identity);

        newCard.transform.SetParent(handCenterPoint);

        CardDisplay display = newCard.GetComponent<CardDisplay>();

        if (display != null)
        {
            display.ApplyCardData(data);
        }

        cardsInHand.Add(newCard);

        UpdateCardPositions();
    }

    public void UpdateCardPositions()
    {
        if (cardsInHand.Count == 0) return;

        float totalWidth = (cardsInHand.Count - 1) * cardSpacing;
        float startX = -totalWidth / 2f;

        for (int i = 0; i < cardsInHand.Count; i++)
        {
            float localX = startX + (i * cardSpacing);
            Vector3 localPosition = new Vector3(localX, 0f, 0f);
            Vector3 worldPosition = handCenterPoint.TransformPoint(localPosition);

            cardsInHand[i].transform.position = worldPosition;
            cardsInHand[i].transform.rotation = handCenterPoint.rotation;
        }
    }

    public void RemoveCardFromHand(GameObject card)
    {
        if(card == null) return;

        if (cardsInHand.Contains(card))
        {
            cardsInHand.Remove(card);

            UpdateCardPositions();
        }
    }

    public bool SpendMana(int amount)
    {
        if (currentMana >= amount)
        {
            currentMana -= amount;
            return true;
        }
        return false;
    }
    public void RefreshMana()
    {
        currentMana = maxMana;
    }

    public void HideHand()
    {
        gameObject.SetActive(false);
    }
    public void ShowHand()
    {
        gameObject.SetActive(true);
        UpdateCardPositions();
    }

    public void ClearHand()
    {
        foreach (GameObject card in cardsInHand)
        {
            if (card != null)
            {
                Destroy(card);
            }
        }

        cardsInHand.Clear();
    }
}
