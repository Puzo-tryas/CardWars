using TMPro;
using UnityEngine;

public class ChairInteraction : MonoBehaviour
{
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private Transform sitPlace;
    [SerializeField] private GameObject inGameUI;

    public bool isOccupied = false;

    public void SitDown(Transform playerTransform, PlayerController movementScript)
    {
        if (isOccupied) return;
        isOccupied = true;

        movementScript.isSitting = true;

        playerTransform.SetParent(transform);

        if(sitPlace != null)
        {
            playerTransform.position = sitPlace.position;
            playerTransform.rotation = sitPlace.rotation;
        }

        if(turnManager != null)
        {
            if (!turnManager.isGameStarted)
            {
                turnManager.StartGame();
            }

            turnManager.isGamePaused = false;

            if (turnManager.playerHandManager != null)
            {
                turnManager.playerHandManager.ShowHand();
                turnManager.botHandManager.ShowHand();
                inGameUI.SetActive(true);
            }
        }
    }

    public void StandUp(Transform playerTransform, PlayerController movementScript)
    {
        playerTransform.SetParent(null);
        movementScript.isSitting = false;
        isOccupied = false;

        if(turnManager != null)
        {
            turnManager.isGamePaused = true;

            if (turnManager.playerHandManager != null)
            {
                turnManager.playerHandManager.HideHand();
                turnManager.botHandManager.HideHand();
                inGameUI.SetActive(false);
            }
        }
    }
}
