using UnityEngine;
using TMPro;

public class CardDisplay : MonoBehaviour
{
    public CardData cardData;
    private HandManager myHandManager;

    [Header("Ссылки на цифры")]
    public TMP_Text manaText;
    public TMP_Text attackText;
    public TMP_Text healthText;

    [Header("Текущие характеристики на столе (динамические)")]
    [SerializeField] private int currentMana;
    [SerializeField] private int currentAttack;
    [SerializeField] private int currentHealth;

    [Header("Ссылка на картинку всей карты")]
    public UnityEngine.UI.Image cardArtImage;

    void Start()
    {
        if (cardData != null)
        {
            ApplyCardData(cardData);
        }
    }

    public void ApplyCardData(CardData newData, HandManager manager = null)
    {
        myHandManager = manager;
        cardData = newData;

        currentMana = cardData.manaCost;
        currentAttack = cardData.attack;
        currentHealth = cardData.health;

        if (cardData.cardArt != null && cardArtImage != null)
        {
            cardArtImage.sprite = cardData.cardArt;
        }

        RefreshVisuals();
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;

        if(currentHealth <= 0)
        {
            if (myHandManager != null)
            {
                myHandManager.RemoveCardFromHand(gameObject); 
            }
            Destroy(gameObject);
            return;
        }

        RefreshVisuals();
    }

    public void RefreshVisuals()
    {
        manaText.text = currentMana.ToString();
        attackText.text = currentAttack.ToString();
        healthText.text = currentHealth.ToString();

        if (cardData != null && currentHealth < cardData.health)
        {
            healthText.color = Color.red;
        }
        else
        {
            healthText.color = Color.white;
        }
    }
}
