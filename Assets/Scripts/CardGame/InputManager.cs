using System.Collections;
using UnityEngine;

public class InputManager : MonoBehaviour
{
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private HandManager playerHandManager;

    private CardDisplay selectedCard;
    private CardDisplay hoveredCard;

    [Header("Настройки выделения карт в руке")]
    [SerializeField] private float hoverLiftAmount = 0.25f; 
    [SerializeField] private float liftAmount = 0.5f;
    [SerializeField] private float hoverSpeed = 12f; 

    [Header("Настройки полёта карты на стол")]
    [SerializeField] private float playDuration = 0.35f;

    private void Update()
    {
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
        RaycastHit hit;
        bool hasHit = Physics.Raycast(ray, out hit, 100f);

        HandleHover(hasHit, hit);

        if (Input.GetMouseButtonDown(0))
        {
            if (hasHit)
            {
                CardDisplay clickedCard = hit.collider.GetComponentInParent<CardDisplay>();

                if (clickedCard != null)
                {
                    if (!clickedCard.isPlayerCard || clickedCard.isPlayedOnField) return;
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
                    if (selectedCard != null) CancelSelection();

                    EndTurnButton endTurnButton = hit.collider.GetComponent<EndTurnButton>();
                    if (endTurnButton != null) endTurnButton.PressButton();
                }
            }
            CancelSelection();
        }
    }

    private void HandleHover(bool hasHit, RaycastHit hit)
    {
        hoveredCard = null;

        if (hasHit)
        {
            CardDisplay card = hit.collider.GetComponentInParent<CardDisplay>();
            if (card != null && card.isPlayerCard && !card.isPlayedOnField)
            {
                hoveredCard = card;
            }
        }

        if (playerHandManager == null) return;

        foreach (GameObject cardObj in playerHandManager.GetCardsInHand())
        {
            if (cardObj == null) continue;
            CardDisplay cd = cardObj.GetComponent<CardDisplay>();
            if (cd == null || cd.isPlayedOnField) continue;

 
            Transform visual = cardObj.transform.Find("Visual");
            Transform targetTransform = visual != null ? visual : cardObj.transform;

            float targetY = 0f;
            if (cd == selectedCard) targetY = liftAmount;
            else if (cd == hoveredCard) targetY = hoverLiftAmount;

            Vector3 pos = targetTransform.localPosition;
            pos.y = Mathf.Lerp(pos.y, targetY, Time.deltaTime * hoverSpeed);
            targetTransform.localPosition = pos;
        }
    }

    private void PlayCard(CardDisplay card, Transform landTransform)
    {
        if (!turnManager.turn) return;

        if (playerHandManager.SpendMana(card.currentMana))
        {
            Transform visual = card.transform.Find("Visual");
            if (visual != null) visual.localPosition = Vector3.zero;

            if (hoveredCard == card) hoveredCard = null;
            selectedCard = null;

            playerHandManager.RemoveCardFromHand(card.gameObject);
            MoveCardToSlot(card, landTransform);
        }
        turnManager.UpdateInGameUI();
    }

    public void MoveCardToSlot(CardDisplay card, Transform landTransform)
    {
        card.transform.SetParent(null);

        LandSlot slot = landTransform.GetComponent<LandSlot>();
        if (slot != null)
        {
            slot.currentCardOnSlot = card;
            turnManager.RecalculateAuras();

            card.isPlayedOnField = true;
            card.currentSlot = slot;

            foreach (CardAbility ability in card.cardData.abilities)
            {
                if (ability != null)
                {
                    ability.OnPlay(card, slot, turnManager);
                    ability.ApplyAura(card, slot, turnManager);
                }
            }
        }

        Quaternion targetRotation = landTransform.rotation * Quaternion.Euler(90f, 0f, 0f);
        StartCoroutine(AnimateCardToSlot(card.transform, landTransform.position, targetRotation));
    }

    private IEnumerator AnimateCardToSlot(Transform cardTransform, Vector3 targetPos, Quaternion targetRot)
    {
        Vector3 startPos = cardTransform.position;
        Quaternion startRot = cardTransform.rotation;
        float elapsed = 0f;

        while (elapsed < playDuration)
        {
            if (cardTransform == null) yield break;

            elapsed += Time.deltaTime;
            float t = elapsed / playDuration;
            t = 1f - Mathf.Pow(1f - t, 3f);

            cardTransform.position = Vector3.Lerp(startPos, targetPos, t);
            cardTransform.rotation = Quaternion.Lerp(startRot, targetRot, t);

            yield return null;
        }

        if (cardTransform != null)
        {
            cardTransform.position = targetPos;
            cardTransform.rotation = targetRot;
        }
    }

    private void CancelSelection()
    {
        selectedCard = null;
    }

    private void SelectCard(CardDisplay card)
    {
        selectedCard = card;
    }
}
