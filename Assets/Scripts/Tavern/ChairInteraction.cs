using TMPro;
using UnityEngine;

public class ChairInteraction : MonoBehaviour
{
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private Transform sitPlace;
    [SerializeField] private Transform standUpPlace;
    [SerializeField] private GameObject sitHint;

    public bool isOccupied = false;

    public void SitDown(Transform playerTransform, PlayerController movementScript)
    {
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayBattleMusic();
        }

        if (isOccupied) return;
        isOccupied = true;

        if (sitHint != null) sitHint.SetActive(false);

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
            turnManager.inGameUI.SetActive(true);
            turnManager.endTurnButton.SetActive(true);

            if (turnManager.playerHandManager != null)
            {
                turnManager.playerHandManager.ShowHand();
                turnManager.botHandManager.ShowHand();
            }
        }
    }

    public void StandUp(Transform playerTransform, PlayerController movementScript)
    {
        playerTransform.SetParent(null);
        playerTransform.position = standUpPlace.position;
        playerTransform.rotation = standUpPlace.rotation;
        movementScript.isSitting = false;
        isOccupied = false;

        if (sitHint != null) sitHint.SetActive(true);

        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayTavernMusic();
        }

        if (turnManager != null)
        {
            turnManager.isGamePaused = true;
            turnManager.gameOverText.gameObject.SetActive(false);
            turnManager.inGameUI.SetActive(false);
            turnManager.crosshair.SetActive(true);
            turnManager.endTurnButton.SetActive(false);

            if (turnManager.playerHandManager != null)
            {
                turnManager.playerHandManager.HideHand();
                turnManager.botHandManager.HideHand();
            }
        }
    }
}
