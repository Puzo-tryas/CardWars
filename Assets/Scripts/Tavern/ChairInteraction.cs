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

        SetSitHintVisible(false);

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

        SetSitHintVisible(true);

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
            turnManager.CloseGameOverUI();

            if (turnManager.playerHandManager != null)
            {
                turnManager.playerHandManager.HideHand();
                turnManager.botHandManager.HideHand();
            }
        }
    }

    /// <summary>
    /// В сцене ссылка sitHint могла потеряться — тогда ищем подсказку по имени.
    /// </summary>
    private void SetSitHintVisible(bool visible)
    {
        if (sitHint == null)
        {
            GameObject hint = GameObject.Find("SitHint");
            if (hint != null)
                sitHint = hint;
        }

        if (sitHint != null)
            sitHint.SetActive(visible);
    }
}
