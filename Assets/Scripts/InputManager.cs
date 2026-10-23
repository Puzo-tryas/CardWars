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
                Debug.DrawLine(ray.origin, hit.point, Color.green);

                CardDisplay clickedCard = hit.collider.GetComponent<CardDisplay>();


                if (clickedCard != null)
                {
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

                            slot.currentCardOnSlot = selectedCard;
                            return;
                        }
                    }
                    return;
                }
            }
            CancelSelection();
        }
    }

    private void PlayCard(CardDisplay card, Transform landTransform)
    {
        if(!turnManager.turn)
        {
            return;
        }
        if (playerHandManager.SpendMana(card.currentMana))
        {
            CancelSelection();

            playerHandManager.RemoveCardFromHand(card.gameObject);
            card.transform.SetParent(null);

            card.transform.position = landTransform.position;
            card.transform.rotation = landTransform.rotation * Quaternion.Euler(90f, 0f, 0f);
        }
        else return;
    }

    private void CancelSelection()
    {
        if (selectedCard != null)
        {
            playerHandManager.UpdateCardPositions();

            //SetCardOutline(selectedCard, false);

            selectedCard = null;
        }
    }

    private void SelectCard(CardDisplay card)
    {
        CancelSelection();

        selectedCard = card;
        selectedCard.transform.localPosition += new Vector3(0f, liftAmount, 0f);

        //SetCardOutline(selectedCard, true);
    }

    /*private void SetCardOutline(CardDisplay card, bool turnOn)
    {
        // Логика включения эффекта. Например, если у вас на префабе карты настроен
        // URP Outline Shader, включать его можно так:
        // Renderer r = card.GetComponent<Renderer>();
        // r.material.SetFloat("_OutlineWidth", turnOn ? 0.05f : 0f);
    }*/
}
