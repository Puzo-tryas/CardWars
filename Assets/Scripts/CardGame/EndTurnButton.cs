using UnityEngine;

public class EndTurnButton : MonoBehaviour
{
    [SerializeField] private TurnManager turnManager;
    
    public void PressButton()
    {
        if (turnManager.isGamePaused) return;

        if (turnManager.turn)
        {
            turnManager.StartBattlePhase();
        }
    }
}
