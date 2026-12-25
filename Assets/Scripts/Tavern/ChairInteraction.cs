using UnityEngine;

public class ChairInteraction : MonoBehaviour
{
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private Transform sitPlace;
    [SerializeField] private Transform standUpPlace;
    [SerializeField] private Light tipLite;

    public bool isOccupied = false;

    public void SitDown(Transform playerTransform, PlayerController movementScript)
    {
        if (isOccupied) return;
        isOccupied = true;

        if (tipLite != null)
        {
            tipLite.gameObject.SetActive(false);
        }

        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayBattleMusic();
        }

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

        if (tipLite != null)
        {
            tipLite.gameObject.SetActive(true);
        }

        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayTavernMusic();
        }

        if (turnManager != null)
        {
            turnManager.isGamePaused = true;
            turnManager.inGameUI.SetActive(false);
            turnManager.crosshair.SetActive(true);
            turnManager.endTurnButton.SetActive(false);
            turnManager.CloseGameOverUI();

            if (turnManager.playerHandManager != null)
            {
                turnManager.playerHandManager.HideHand();
                turnManager.botHandManager.HideHand();
            }
        }
    }
}
