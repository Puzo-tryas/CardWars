using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static CardData;

public class InputManager : MonoBehaviour
{
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private HandManager playerHandManager;
    [SerializeField] private DeckManager botDeckManager;
    [SerializeField] private DeckManager playerDeckManager;
    [SerializeField] private GameObject cardPrefab;

    private CardDisplay selectedCard;
    private CardDisplay hoveredCard;
    private LandSlot hoveredLandSlot;
    private GameObject inspectPreviewObj;

    [Header("Настройки выделения карт в руке")]
    [SerializeField] private float hoverLiftAmount = 0.25f;
    [SerializeField] private float liftAmount = 0.5f;
    [SerializeField] private float hoverSpeed = 12f;

    [Header("Настройки крупного осмотра карты (ПКМ)")]
    [SerializeField] private Vector3 inspectOffset = new Vector3(-0.2f, 0f, 0.65f);
    [SerializeField] private float inspectScale = 1.3f;

    [Header("Настройки полёта карты на стол")]
    [SerializeField] private float playDuration = 0.35f;

    [Header("Подсказка статов при наведении на карту на столе")]
    [SerializeField] private GameObject tooltipPanel;
    [SerializeField] private TMP_Text tooltipText;

    private void Update()
    {
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
        RaycastHit hit;
        bool hasHit = Physics.Raycast(ray, out hit, 100f);

        HandleInspection(hasHit, hit);
        UpdateFieldCardTooltip(hasHit, hit);

        if (inspectPreviewObj != null) return;

        HandleHover(hasHit, hit);
        UpdateHandPlayableVisuals();
        UpdateLandSlotsHighlight(hasHit, hit);

        if (Input.GetMouseButtonDown(0))
        {
            if (hasHit)
            {
                CardDisplay clickedCard = hit.collider.GetComponentInParent<CardDisplay>();
                if (clickedCard != null)
                {
                    // Если кликнули по своей карте в руке — переключаем выбор на неё
                    if (clickedCard.isPlayerCard && !clickedCard.isPlayedOnField)
                    {
                        SelectCard(clickedCard);
                        return;
                    }

                    // Если в руках выбрано заклинание и мы кликнули по карте на столе — применяем заклинание!
                    if (selectedCard != null && selectedCard.cardData != null && selectedCard.cardData.cardType == CardType.Spell)
                    {
                        PlayCard(selectedCard, null);
                        return;
                    }

                    return;
                }

                // Если в руках выбрано заклинание и кликнули по любому слоту (своему или вражескому)
                if (selectedCard != null && selectedCard.cardData != null && selectedCard.cardData.cardType == CardType.Spell)
                {
                    if (hit.collider.CompareTag("PlayerLandSlot") || hit.collider.CompareTag("BotLandSlot"))
                    {
                        PlayCard(selectedCard, null);
                        return;
                    }
                }

                // Обычная выкладка существа/здания на свой пустой слот
                if (hit.collider.CompareTag("PlayerLandSlot"))
                {
                    Transform creatureSlotTransform = hit.collider.transform.Find("Creature_Slot");
                    if (creatureSlotTransform != null)
                    {
                        LandSlot slot = creatureSlotTransform.GetComponent<LandSlot>();
                        if(selectedCard != null && slot != null)
                    {
                            bool isBuilding = selectedCard.cardData != null && selectedCard.cardData.cardType == CardType.Building;

                            if ((isBuilding && slot.IsBuildingSlotEmpty()) || (!isBuilding && slot.IsEmpty()))
                            {
                                PlayCard(selectedCard, creatureSlotTransform);
                                return;
                            }
                        }
                    }
                    return;
                }
                else if (hit.collider.CompareTag("EndTurnButton"))
                {
                    if (selectedCard != null) CancelSelection();
                    EndTurnButton btn = hit.collider.GetComponent<EndTurnButton>();
                    if (btn != null) btn.PressButton();
                }
            }
            CancelSelection();
        }
    }

    private void UpdateFieldCardTooltip(bool hasHit, RaycastHit hit)
    {
        if (tooltipPanel == null || tooltipText == null) return;

        if (hasHit && inspectPreviewObj == null)
        {
            CardDisplay card = hit.collider.GetComponentInParent<CardDisplay>();
            
            // Если это колода бота
            if (hit.collider.tag == "botDeck")
            {
                if (botDeckManager != null)
                {
                    tooltipPanel.SetActive(true);
                    tooltipText.text = $"Карт в колоде: {botDeckManager.GetCardsInDeck().Count}";
                }
                return;
            }
            if(hit.collider.tag == "playerDeck")
            {
                if (playerDeckManager != null)
                {
                    tooltipPanel.SetActive(true);
                    tooltipText.text = $"Карт в колоде: {playerDeckManager.GetCardsInDeck().Count}";
                }
                return;
            }

            if (card != null && card.isPlayedOnField && card.cardData != null)
            {
                tooltipPanel.SetActive(true);

                // Если это строение (Building) — не показываем атаку и HP, выводим описание
                if (card.cardData.cardType == CardType.Building)
                {
                    string desc = card.descriptionText != null ? card.descriptionText.text.Trim() : "";
                    tooltipText.text = string.IsNullOrEmpty(desc)
                        ? $"<b>{card.cardData.cardName}</b>\n<color=#FFD166>Строение</color>"
                        : $"<b>{card.cardData.cardName}</b>\n<color=#E0E0E0>{desc}</color>";
                }
                else
                {
                    tooltipText.text = $"<b>{card.cardData.cardName}</b>\n" +
                                       $"<color=#FF6B6B>Атака: {card.currentAttack}</color>  |  " +
                                       $"<color=#6BCB77>HP: {card.currentHealth}</color>";
                }
                return;
            }
        }

        tooltipPanel.SetActive(false);
    }


    private void HandleInspection(bool hasHit, RaycastHit hit)
    {
        if (Input.GetMouseButtonDown(1) && hasHit)
        {
            CardDisplay targetCard = hit.collider.GetComponentInParent<CardDisplay>();
            if (targetCard != null && (targetCard.isPlayerCard || targetCard.isPlayedOnField))
            {
                CreateInspectPreview(targetCard);
            }
        }

        if (Input.GetMouseButtonUp(1) && inspectPreviewObj != null)
        {
            Destroy(inspectPreviewObj);
            inspectPreviewObj = null;
        }
    }

    private void CreateInspectPreview(CardDisplay sourceCard)
    {
        if (inspectPreviewObj != null) Destroy(inspectPreviewObj);
        if (cardPrefab == null || sourceCard.cardData == null) return;

        Transform camTransform = Camera.main.transform;
        inspectPreviewObj = Instantiate(cardPrefab, camTransform);
        inspectPreviewObj.transform.localPosition = inspectOffset;
        inspectPreviewObj.transform.localRotation = Quaternion.identity;
        inspectPreviewObj.transform.localScale = cardPrefab.transform.localScale * inspectScale;

        Collider col = inspectPreviewObj.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = inspectPreviewObj.GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        CardDisplay previewDisplay = inspectPreviewObj.GetComponent<CardDisplay>();
        if (previewDisplay != null)
        {
            previewDisplay.ApplyCardData(sourceCard.cardData);
            previewDisplay.currentMana = sourceCard.currentMana;
            previewDisplay.currentAttack = sourceCard.currentAttack;
            previewDisplay.currentHealth = sourceCard.currentHealth;
            previewDisplay.RefreshVisuals();
        }
    }

    private void UpdateHandPlayableVisuals()
    {
        if (playerHandManager == null || turnManager == null) return;
        bool isPlayerTurn = turnManager.turn && turnManager.isGameStarted;

        foreach (GameObject cardObj in playerHandManager.GetCardsInHand())
        {
            if (cardObj == null) continue;
            CardDisplay cd = cardObj.GetComponent<CardDisplay>();
            if (cd != null)
            {
                cd.UpdatePlayableHighlight(isPlayerTurn && playerHandManager.currentMana >= cd.currentMana);
            }
        }
    }

    private void UpdateLandSlotsHighlight(bool hasHit, RaycastHit hit)
    {
        if (turnManager == null) return;
        hoveredLandSlot = null;

        // Определяем, на какой слот сейчас смотрит игрок (включая слоты бота, если в руке заклинание, или если прицел попал в карту на слоте)
        if (hasHit)
        {
            if (hit.collider.CompareTag("PlayerLandSlot") || hit.collider.CompareTag("BotLandSlot"))
            {
                Transform creatureSlot = hit.collider.transform.Find("Creature_Slot");
                if (creatureSlot != null) hoveredLandSlot = creatureSlot.GetComponent<LandSlot>();
            }
            else
            {
                CardDisplay hitCard = hit.collider.GetComponentInParent<CardDisplay>();
                if (hitCard != null && hitCard.isPlayedOnField)
                {
                    hoveredLandSlot = hitCard.currentSlot;
                }
            }
        }

        List<LandSlot> playerSlots = turnManager.GetSlotsForSide(true);
        List<LandSlot> botSlots = turnManager.GetSlotsForSide(false);

        bool canCast = selectedCard != null && selectedCard.cardData != null
                       && turnManager.turn && playerHandManager != null
                       && playerHandManager.currentMana >= selectedCard.currentMana;

        CardType selectedType = canCast ? selectedCard.cardData.cardType : CardType.Creature;


        if (playerSlots != null)
        {
            foreach (LandSlot slot in playerSlots)
            {
                if (slot == null) continue;

                bool isValidTarget = false;
                if (canCast)
                {
                    if (selectedType == CardType.Spell) isValidTarget = true;
                    else if (selectedType == CardType.Building) isValidTarget = slot.IsBuildingSlotEmpty();
                    else isValidTarget = slot.IsEmpty(); 
                }

                if (!isValidTarget) slot.SetHighlightState(0);
                else if (slot == hoveredLandSlot) slot.SetHighlightState(2);
                else slot.SetHighlightState(1);
            }
        }
        if (botSlots != null)
        {
            foreach (LandSlot slot in botSlots)
            {
                if (slot == null) continue;

                bool isValidTarget = canCast && selectedType == CardType.Spell;

                if (!isValidTarget) slot.SetHighlightState(0);
                else if (slot == hoveredLandSlot) slot.SetHighlightState(2);
                else slot.SetHighlightState(1);
            }
        }
    }


    private void HandleHover(bool hasHit, RaycastHit hit)
    {
        hoveredCard = null;
        if (hasHit)
        {
            CardDisplay card = hit.collider.GetComponentInParent<CardDisplay>();
            if (card != null && card.isPlayerCard && !card.isPlayedOnField) hoveredCard = card;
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

            if(card.cardData != null && card.cardData.cardType == CardData.CardType.Spell)
            {
                CastSpell(card);
            }
            else
            {
                MoveCardToSlot(card, landTransform);
            }
        }
        SFXManager.Instance?.PlaySFX(SFXManager.Instance.cardPlayClip, SFXManager.Instance.cardPlayVolume);
        turnManager.UpdateInGameUI();
    }

    public void MoveCardToSlot(CardDisplay card, Transform landTransform)
    {
        card.transform.SetParent(null);
        LandSlot slot = landTransform.GetComponent<LandSlot>();
        bool isBuilding = card.cardData != null && card.cardData.cardType == CardType.Building;

        Transform targetAnchor = landTransform;

        if (slot != null)
        {
            if (isBuilding)
            {
                slot.currentBuildingOnSlot = card;

                if (landTransform.parent != null)
                {
                    Transform buildingSlot = landTransform.parent.Find("Building_Slot");
                    if (buildingSlot != null) targetAnchor = buildingSlot;
                }
            }
            else
            {
                slot.currentCardOnSlot = card;
            }

            turnManager.RecalculateAuras();
            card.isPlayedOnField = true;
            card.currentSlot = slot;
            card.UpdatePlayableHighlight(false);

            foreach (CardAbility ability in card.cardData.abilities)
            {
                if (ability != null)
                {
                    ability.OnPlay(card, slot, turnManager);
                    ability.ApplyAura(card, slot, turnManager);
                }
            }
        }

        Quaternion targetRotation = targetAnchor.rotation * Quaternion.Euler(90f, 0f, 0f);
        StartCoroutine(AnimateCardToSlot(card.transform, targetAnchor.position + Vector3.up * 0.015f, targetRotation));
    }
    public void CastSpell(CardDisplay spellCard)
    {
        if (spellCard.cardData.abilities != null)
        {
            foreach (CardAbility ability in spellCard.cardData.abilities)
            {
                if (ability != null)
                {
                    ability.OnPlay(spellCard, null, turnManager);
                }
            }
        }

        Destroy(spellCard.gameObject);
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
            float t = 1f - Mathf.Pow(1f - (elapsed / playDuration), 3f);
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
    private void CancelSelection() => selectedCard = null;
    private void SelectCard(CardDisplay card) => selectedCard = card;
}
