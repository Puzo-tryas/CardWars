using System.Collections.Generic;
using UnityEngine;

public class DeckVisual : MonoBehaviour
{
    [Header("Динамический список карт в колоде")]
    public List<CardData> cardsInDeck = new List<CardData>();

    [Header("Физическая толщина ОДНОЙ карты")]
    public float oneCardThickness = 0.003f; // Твоя толщина под Scale Y = 0.09

    // Unity сама вызовет этот метод ОДИН РАЗ при старте игры
    void Start()
    {
        UpdateDeckHeight();
    }

    // Этот метод теперь работает только во время игры при изменении списка
    void Update()
    {
        UpdateDeckHeight();
    }

    // Метод для напарника-программиста, чтобы забирать карту
    public void RemoveCard()
    {
        if (cardsInDeck.Count > 0)
        {
            cardsInDeck.RemoveAt(0);
            UpdateDeckHeight();
        }
    }

    private void UpdateDeckHeight()
    {
        int currentCardsCount = cardsInDeck.Count;

        // Если карт нет или список пустой — ставим минимальную толщину, чтобы куб не исчезал совсем
        if (currentCardsCount <= 0)
        {
            // Вместо полного исчезновения оставляем едва заметную картонку-дно колоды
            transform.localScale = new Vector3(0.15f, 0.001f, 0.09f);
            return;
        }

        // Считаем новую высоту: количество карт умножаем на толщину одной карты
        float newScaleY = currentCardsCount * oneCardThickness;

        // Намертво вшиваем твои проверенные размеры по X (0.15) и Z (0.09)
        transform.localScale = new Vector3(0.15f, newScaleY, 0.09f);
    }
}
