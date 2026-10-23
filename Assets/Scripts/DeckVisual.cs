
using UnityEngine;

public class DeckVisual : MonoBehaviour
{
    public DeckManager deckManager;

    public float cardThickness = 0.003f;
    public float smoothSpeed = 5f;

    private Vector3 initialScale;
    private Vector3 initialPosition;

    private float targetHeight;
    private float targetPositionY;

    private void Start()
    {
        initialScale = transform.localScale;
        initialPosition = transform.localPosition;

        if (deckManager == null)
        {
            Debug.LogError("DeckVisual: DeckManager не назначен!", this);
            return;
        }

        UpdateDeckHeight();

        Debug.Log(
            "DeckVisual запущен. Карт в колоде: "
            + deckManager.GetCardsInDeck().Count,
            this
        );
    }

    private void Update()
    {
        if (deckManager == null)
        {
            return;
        }

        Vector3 scale = transform.localScale;

        scale.y = Mathf.Lerp(
            scale.y,
            targetHeight,
            Time.deltaTime * smoothSpeed
        );

        transform.localScale = scale;

        Vector3 position = transform.localPosition;

        position.y = Mathf.Lerp(
            position.y,
            targetPositionY,
            Time.deltaTime * smoothSpeed
        );

        transform.localPosition = position;
    }

    public void UpdateDeckHeight()
    {
        if (deckManager == null)
        {
            Debug.LogError("DeckVisual: невозможно обновить высоту — DeckManager не назначен!", this);
            return;
        }

        int cardCount = deckManager.GetCardsInDeck().Count;

        targetHeight = cardCount > 0
        ? cardCount * cardThickness
        : 0.001f;

        targetPositionY = initialPosition.y
            + (targetHeight - initialScale.y) / 2f;

        Debug.Log(
            "Обновление колоды. Осталось карт: "
            + cardCount
            + ". Целевая высота: "
            + targetHeight,
            this
        );
    }
}
