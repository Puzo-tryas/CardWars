using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandManager : MonoBehaviour
{
    [Header("Настройки руки")]
    [SerializeField] private Transform handCenterPoint;
    [SerializeField] private float cardSpacing = 1.5f;

    [Header("Настройки анимации добора")]
    [SerializeField] private Transform deckPoint;
    [SerializeField] private float drawDuration = 0.45f;

    [Header("Шаблон карты")]
    [SerializeField] private GameObject cardPrefab;

    private List<GameObject> cardsInHand = new List<GameObject>();
    private Dictionary<GameObject, Coroutine> activeMoveCoroutines = new Dictionary<GameObject, Coroutine>();

    [SerializeField] private int maxMana = 2;
    public int currentMana;

    public List<GameObject> GetCardsInHand()
    {
        return cardsInHand;
    }

    public void AddCardToHand(CardData data)
    {
        Vector3 spawnPos = deckPoint != null ? deckPoint.position : handCenterPoint.position;
        Quaternion spawnRot = deckPoint != null ? deckPoint.rotation : handCenterPoint.rotation;

        GameObject newCard = Instantiate(cardPrefab, spawnPos, spawnRot);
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
            GameObject card = cardsInHand[i];
            if (card == null) continue;

            float localX = startX + (i * cardSpacing);
            Vector3 localPosition = new Vector3(localX, 0f, 0f);

            Vector3 targetWorldPosition = handCenterPoint.TransformPoint(localPosition);
            Quaternion targetWorldRotation = handCenterPoint.rotation;

            if (activeMoveCoroutines.TryGetValue(card, out Coroutine runningCoroutine) && runningCoroutine != null)
            {
                StopCoroutine(runningCoroutine);
            }

            activeMoveCoroutines[card] = StartCoroutine(AnimateCardMove(card, targetWorldPosition, targetWorldRotation));
        }
    }

    private IEnumerator AnimateCardMove(GameObject card, Vector3 targetPos, Quaternion targetRot)
    {
        Vector3 startPos = card.transform.position;
        Quaternion startRot = card.transform.rotation;
        float elapsed = 0f;

        while (elapsed < drawDuration)
        {
            if (card == null || !cardsInHand.Contains(card)) yield break;

            elapsed += Time.deltaTime;
            float t = elapsed / drawDuration;
            t = 1f - Mathf.Pow(1f - t, 3f);

            card.transform.position = Vector3.Lerp(startPos, targetPos, t);
            card.transform.rotation = Quaternion.Lerp(startRot, targetRot, t);

            yield return null;
        }

        if (card != null && cardsInHand.Contains(card))
        {
            card.transform.position = targetPos;
            card.transform.rotation = targetRot;
        }

        activeMoveCoroutines.Remove(card);
    }

    public void RemoveCardFromHand(GameObject card)
    {
        if (card == null) return;

        if (cardsInHand.Contains(card))
        {
            if (activeMoveCoroutines.TryGetValue(card, out Coroutine runningCoroutine) && runningCoroutine != null)
            {
                StopCoroutine(runningCoroutine);
                activeMoveCoroutines.Remove(card);
            }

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
        activeMoveCoroutines.Clear();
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
