using UnityEngine;
using TMPro;

public class CardDisplay : MonoBehaviour
{
    public CardData cardData;
    public bool isPlayerCard = true;
    public bool isPlayedOnField = false;
    public int baseAttack;
    public int baseHP;
    public LandSlot currentSlot;

    [Header("Ссылки на UI")]
    public TMP_Text manaText;
    public TMP_Text attackText;
    public TMP_Text healthText;
    public TMP_Text nameText;

    [Header("Текущие характеристики на столе (динамические)")]
    public int currentMana;
    public int currentAttack;
    public int currentHealth;

    [Header("Ссылка на картинку всей карты")]
    public UnityEngine.UI.Image cardArtImage;

    void Start()
    {
        if (cardData != null)
        {
            ApplyCardData(cardData);
        }
    }

    public void ApplyCardData(CardData newData)
    {
        cardData = newData;

        currentMana = cardData.manaCost;
        nameText.text = cardData.cardName;

        baseAttack = cardData.attack;
        currentAttack = baseAttack;

        baseHP = cardData.health;
        currentHealth = baseHP;

        if (cardData.cardArt != null && cardArtImage != null)
        {
            cardArtImage.sprite = cardData.cardArt;
        }

        RefreshVisuals();
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            TurnManager turnManager = Object.FindFirstObjectByType<TurnManager>();
            if (turnManager != null)
            {
                turnManager.ClearSlotForCard(this);
            }
            
            foreach(CardAbility ability in cardData.abilities)
            {
                if(ability != null)
                {
                    ability.OnDeath(this, currentSlot, turnManager);
                    ability.RemoveAura(this, currentSlot, turnManager);
                }
            }

            turnManager.RecalculateAuras();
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

        if (cardData != null)
        {
            if(currentHealth < cardData.health)
            {
                healthText.color = Color.red;
            }
            else if (currentHealth > cardData.health)
            {
                healthText.color = Color.green;
            }
            else
            {
                healthText.color = Color.white;
            }

            if(currentAttack > cardData.attack)
            {
                attackText.color = Color.green;
            }
            else
            {
                attackText.color = Color.white;

            }
        } 
        
    }
    public void UpdatePlayableHighlight(bool canPlay)
    {
        if (manaText == null) return;

        if (isPlayedOnField)
        {
            manaText.color = Color.white;
            return;
        }

        manaText.color = canPlay ? Color.green : new Color(0.65f, 0.65f, 0.65f, 1f);
    }

}
