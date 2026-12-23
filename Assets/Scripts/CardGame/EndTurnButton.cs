using UnityEngine;

public class EndTurnButton : MonoBehaviour
{
    [SerializeField] private TurnManager turnManager;
    
    public void PressButton()
    {
        if (turnManager.isGamePaused) return;

        if (turnManager.turn)
        {
            Debug.Log("Кнопка нажата");
            turnManager.StartBattlePhase();
        }
        else
        {
            Debug.Log("Сейчас ход бота!");
        }
    }
}
