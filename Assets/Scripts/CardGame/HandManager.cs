using System.Collections.Generic;
using UnityEngine;

public class HandManager : MonoBehaviour
{
    [Header("Настройки руки")]
    [SerializeField] private bool isPlayerHand = true;

    [SerializeField] private Transform handCenterPoint;
    [SerializeField] private float cardSpacing = 1.5f;

    [Header("Настройки анимации добора")]
    [SerializeField] private Transform deckPoint;
    [SerializeField] private float drawDuration = 0.75f;
    [SerializeField] private float arcHeight = 0.4f;

    [Header("Шаблон карты")]
    [SerializeField] private GameObject cardPrefab;

    private List<GameObject> cardsInHand = new List<GameObject>();

    private class CardMoveData
    {
        public Vector3 startLocalPos;
        public Quaternion startLocalRot;
        public Vector3 targetLocalPos;
        public Quaternion targetLocalRot;
        public float elapsed;
        public bool useArc;
    }


    private Dictionary<GameObject, CardMoveData> movingCards = new Dictionary<GameObject, CardMoveData>();

    [SerializeField] private int maxMana = 2;
    public int currentMana;

    private void Update()
    {
        if (movingCards.Count == 0) return;

        List<GameObject> finishedCards = null;

        foreach (var kvp in movingCards)
        {
            GameObject card = kvp.Key;
            CardMoveData data = kvp.Value;

            if (card == null || !cardsInHand.Contains(card))
            {
                if (finishedCards == null) finishedCards = new List<GameObject>();
                finishedCards.Add(card);
                continue;
            }

            data.elapsed += Time.deltaTime;
            float linearT = Mathf.Clamp01(data.elapsed / drawDuration);
            float t = 1f - Mathf.Pow(1f - linearT, 3f);

            Vector3 currentPos = Vector3.Lerp(data.startLocalPos, data.targetLocalPos, t);
            if (data.useArc)
            {
                currentPos.y += Mathf.Sin(linearT * Mathf.PI) * arcHeight;
            }

            card.transform.localPosition = currentPos;
            card.transform.localRotation = Quaternion.Lerp(data.startLocalRot, data.targetLocalRot, t);

            if (linearT >= 1f)
            {
                card.transform.localPosition = data.targetLocalPos;
                card.transform.localRotation = data.targetLocalRot;

                if (finishedCards == null) finishedCards = new List<GameObject>();
                finishedCards.Add(card);
            }
        }

        if (finishedCards != null)
        {
            foreach (GameObject c in finishedCards)
            {
                movingCards.Remove(c);
            }
        }
    }


    public List<GameObject> GetCardsInHand()
    {
        return cardsInHand;
    }

    public void AddCardToHand(CardData data)
    {
        Vector3 spawnPos = deckPoint != null ? deckPoint.position : handCenterPoint.position;
        Quaternion spawnRot = deckPoint != null
            ? handCenterPoint.rotation * Quaternion.Euler(70f, 180f, 0f)
            : handCenterPoint.rotation;

        GameObject newCard = Instantiate(cardPrefab, spawnPos, spawnRot);
        newCard.transform.SetParent(handCenterPoint);

        CardDisplay display = newCard.GetComponent<CardDisplay>();
        if (display != null)
        {
            display.isPlayerCard = isPlayerHand;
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
            GameObject card = cardsInHand[i];
            if (card == null) continue;

            float localX = startX + (i * cardSpacing);
            Vector3 localPosition = new Vector3(localX, 0f, 0f);

            Vector3 targetWorldPosition = handCenterPoint.TransformPoint(localPosition);

            bool isFromDeck = Vector3.Distance(card.transform.position, targetWorldPosition) > 0.8f;

            movingCards[card] = new CardMoveData
            {
                startLocalPos = card.transform.localPosition,
                startLocalRot = card.transform.localRotation,
                targetLocalPos = localPosition,
                targetLocalRot = Quaternion.identity,
                elapsed = 0f,
                useArc = isFromDeck
            };

        }
    }

    public void RemoveCardFromHand(GameObject card)
    {
        if (card == null) return;

        if (cardsInHand.Contains(card))
        {
            movingCards.Remove(card);
            cardsInHand.Remove(card);
            UpdateCardPositions();
        }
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
        movingCards.Clear();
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
        if (handCenterPoint != null)
        {
            handCenterPoint.gameObject.SetActive(false);
        }
    }

    public void ShowHand()
    {
        if (handCenterPoint != null)
        {
            handCenterPoint.gameObject.SetActive(true);
            movingCards.Clear(); 

            float totalWidth = (cardsInHand.Count - 1) * cardSpacing;
            float startX = -totalWidth / 2f;

            for (int i = 0; i < cardsInHand.Count; i++)
            {
                if (cardsInHand[i] == null) continue;
                cardsInHand[i].transform.localPosition = new Vector3(startX + (i * cardSpacing), 0f, 0f);
                cardsInHand[i].transform.localRotation = Quaternion.identity;
            }
        }
    }
}
