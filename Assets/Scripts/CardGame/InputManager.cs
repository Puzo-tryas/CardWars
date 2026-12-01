using UnityEngine;

public class InputManager : MonoBehaviour
{
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private HandManager playerHandManager;

    private CardDisplay selectedCard;
    [SerializeField] private float liftAmount = 0.5f;

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 100f))
            {
                CardDisplay clickedCard = hit.collider.GetComponent<CardDisplay>();


                if (clickedCard != null)
                {
                    if (!clickedCard.isPlayerCard)
                    {
                        return;
                    }
                    if (clickedCard.isPlayedOnField)
                    {
                        // В будущем сюда можно будет дописать: "если выбрано заклинание -> нанести урон этой карте"
                        return;
                    }

                    SelectCard(clickedCard);
                    return;
                }

                if (hit.collider.CompareTag("PlayerLandSlot"))
                {
                    Transform creatureSlotTransform = hit.collider.transform.Find("Creature_Slot");

                    if (creatureSlotTransform != null)
                    {
                        LandSlot slot = creatureSlotTransform.GetComponent<LandSlot>();

                        if (selectedCard != null && slot != null && slot.IsEmpty())
                        {
                            PlayCard(selectedCard, creatureSlotTransform);
                            return;
                        }
                    }
                    return;
                }

                else if (hit.collider.CompareTag("EndTurnButton"))
                {
                    if(selectedCard != null)
                    {
                        CancelSelection();
                    }

                    EndTurnButton endTurnButton = hit.collider.GetComponent<EndTurnButton>();
                    if (endTurnButton != null)
                    {
                        endTurnButton.PressButton();
                    }
                }
            }
            CancelSelection();
        }
    }

    private void PlayCard(CardDisplay card, Transform landTransform)
    {
        if (!turnManager.turn) return;

        if (playerHandManager.SpendMana(card.currentMana))
        {
            CancelSelection();
            playerHandManager.RemoveCardFromHand(card.gameObject);

            MoveCardToSlot(card, landTransform);
        }
        turnManager.UpdateInGameUI();
    }

    public void MoveCardToSlot(CardDisplay card, Transform landTransform)
    {
        card.transform.SetParent(null);
        card.transform.position = landTransform.position;
        card.transform.rotation = landTransform.rotation * Quaternion.Euler(90f, 0f, 0f);

        LandSlot slot = landTransform.GetComponent<LandSlot>();
        if (slot != null)
        {
            slot.currentCardOnSlot = card;
            turnManager.RecalculateAuras();

            card.isPlayedOnField = true;
            card.currentSlot = slot;

            foreach(CardAbility ability in card.cardData.abilities)
            {
                if (ability != null)
                {
                    ability.OnPlay(card, slot, turnManager);
                    ability.ApplyAura(card, slot, turnManager);
                }
            }
        }
    }

    private void CancelSelection()
    {
        if (selectedCard != null)
        {
            playerHandManager.UpdateCardPositions();

            selectedCard = null;
        }
    }

    private void SelectCard(CardDisplay card)
    {
        CancelSelection();

        selectedCard = card;

        if (selectedCard.isPlayerCard)
        {
            selectedCard.transform.localPosition += new Vector3(0f, liftAmount, 0f);
        }
    }
}
