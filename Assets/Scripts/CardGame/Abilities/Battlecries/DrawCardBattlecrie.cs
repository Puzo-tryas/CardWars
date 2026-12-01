using UnityEngine;

[CreateAssetMenu(fileName = "New Draw Card Battlecry", menuName = "Card Abilities/Battlecry/Draw Cards")]
public class DrawCardBattlecrie : CardAbility
{
    [Header("Настройки добора")]
    public int cardsToDraw = 1;

    public override void OnPlay(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager)
    {
        turnManager.DrawCardsForSide(sourceCard.isPlayerCard, cardsToDraw);
    }
}
