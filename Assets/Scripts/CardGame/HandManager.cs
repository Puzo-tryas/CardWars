using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Управляет рукой одной стороны: создаёт объекты карт по префабу, хранит их список,
/// анимирует расположение карт и ведёт запас маны.
/// </summary>
/// <remarks>
/// На сцене используются отдельные экземпляры для игрока и бота. Вызывается из
/// <see cref="TurnManager"/>, <see cref="InputManager"/>, <see cref="ChairInteraction"/>
/// и способностей карт через <see cref="TurnManager"/>.
/// </remarks>
public class HandManager : MonoBehaviour
{
    [Header("Настройки руки")]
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
        public Vector3 startPos;
        public Quaternion startRot;
        public Vector3 targetPos;
        public Quaternion targetRot;
        public float elapsed;
        public bool useArc;
    }

    private Dictionary<GameObject, CardMoveData> movingCards = new Dictionary<GameObject, CardMoveData>();

    [SerializeField] private int maxMana = 2;
    /// <summary>Текущий запас маны стороны; изменяется методами <see cref="SpendMana"/> и <see cref="RefreshMana"/>.</summary>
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

            Vector3 currentPos = Vector3.Lerp(data.startPos, data.targetPos, t);
            if (data.useArc)
            {
                currentPos.y += Mathf.Sin(linearT * Mathf.PI) * arcHeight;
            }

            card.transform.position = currentPos;
            card.transform.rotation = Quaternion.Lerp(data.startRot, data.targetRot, t);

            if (linearT >= 1f)
            {
                card.transform.position = data.targetPos;
                card.transform.rotation = data.targetRot;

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

    /// <summary>
    /// Возвращает список объектов карт, которые сейчас находятся в руке.
    /// </summary>
    /// <returns>Внутренний список <see cref="List{GameObject}"/>, а не его копия.</returns>
    /// <remarks>
    /// Изменение возвращённого списка напрямую обходит анимацию и служебные словари
    /// менеджера. Для изменения состава руки используйте <see cref="AddCardToHand"/>,
    /// <see cref="RemoveCardFromHand"/> и <see cref="ClearHand"/>.
    /// </remarks>
    public List<GameObject> GetCardsInHand()
    {
        return cardsInHand;
    }

    /// <summary>
    /// Создаёт экземпляр карты по префабу, применяет к нему данные <see cref="CardData"/>,
    /// добавляет карту в руку и запускает перерасчёт её позиции.
    /// </summary>
    /// <param name="data">Данные создаваемой карты; должны быть не null.</param>
    /// <remarks>
    /// Требует назначенных <c>cardPrefab</c> и <c>handCenterPoint</c>; при отсутствии
    /// <c>deckPoint</c> карта появляется в центре руки. Ошибки назначения ссылок
    /// проявляются как исключения Unity при обращении к отсутствующим объектам.
    /// </remarks>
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
            display.ApplyCardData(data);
        }

        cardsInHand.Add(newCard);
        UpdateCardPositions();
    }

    /// <summary>
    /// Пересчитывает целевые позиции и повороты карт в руке и запускает их анимацию.
    /// </summary>
    /// <remarks>
    /// При пустой руке ничего не делает. Карты, находящиеся дальше 0.8 единицы
    /// от целевой позиции, перемещаются по дуге. Фактическое перемещение выполняет
    /// <c>Update</c> в течение <c>drawDuration</c> секунд.
    /// </remarks>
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

            bool isFromDeck = Vector3.Distance(card.transform.position, targetWorldPosition) > 0.8f;

            movingCards[card] = new CardMoveData
            {
                startPos = card.transform.position,
                startRot = card.transform.rotation,
                targetPos = targetWorldPosition,
                targetRot = targetWorldRotation,
                elapsed = 0f,
                useArc = isFromDeck
            };
        }
    }

    /// <summary>
    /// Удаляет объект карты из списка руки и из активных анимаций, не уничтожая сам объект.
    /// </summary>
    /// <param name="card">Объект карты; при null или отсутствии в руке вызов игнорируется.</param>
    /// <remarks>
    /// После удаления пересчитывает позиции оставшихся карт. Уничтожение объекта —
    /// обязанность вызывающей стороны (например, <see cref="InputManager"/>).
    /// </remarks>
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

    /// <summary>
    /// Уничтожает все объекты карт в руке и очищает список карт и активных анимаций.
    /// </summary>
    /// <remarks>Вызывается при сбросе партии в <see cref="TurnManager.StartGame"/> и <see cref="TurnManager.ContinueGame"/>.</remarks>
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

    /// <summary>
    /// Проверяет достаточность маны и списывает указанное количество при успехе.
    /// </summary>
    /// <param name="amount">Стоимость действия; отрицательное значение кодом не запрещено.</param>
    /// <returns>true, если мана списана; false, если <see cref="currentMana"/> меньше amount.</returns>
    /// <remarks>
    /// При false состояние маны не меняется. Отрицательное значение увеличит запас маны,
    /// поэтому вызывающая сторона должна передавать неотрицательную стоимость.
    /// </remarks>
    public bool SpendMana(int amount)
    {
        if (currentMana >= amount)
        {
            currentMana -= amount;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Восстанавливает текущую ману до значения <c>maxMana</c>.
    /// </summary>
    /// <remarks>Вызывается в начале хода стороны.</remarks>
    public void RefreshMana()
    {
        currentMana = maxMana;
    }

    /// <summary>
    /// Деактивирует объект центра руки, скрывая все карты на столе-руке.
    /// </summary>
    /// <remarks>Если <c>handCenterPoint</c> не назначен, ничего не делает.</remarks>
    public void HideHand()
    {
        if (handCenterPoint != null)
        {
            handCenterPoint.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Активирует объект центра руки и пересчитывает позиции карт.
    /// </summary>
    /// <remarks>Если <c>handCenterPoint</c> не назначен, ничего не делает.</remarks>
    public void ShowHand()
    {
        if (handCenterPoint != null)
        {
            handCenterPoint.gameObject.SetActive(true);
            UpdateCardPositions();
        }
    }
}
