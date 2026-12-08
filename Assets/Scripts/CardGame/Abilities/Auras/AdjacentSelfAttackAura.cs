using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Adjacent Self Attack Aura", menuName = "Card Abilities/Aura/Adjacent Self Attack")]
public class AdjacentSelfAttackAura : CardAbility
{
    public int attackPerNeighbor = 1;

    public override void ApplyAura(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager)
    {
        List<LandSlot> mySlots = turnManager.GetSlotsForSide(sourceCard.isPlayerCard);
        int myIndex = mySlots.IndexOf(slot);

        if (myIndex == -1) return;

        int neighborsCount = 0;

        if (myIndex - 1 >= 0 && !mySlots[myIndex - 1].IsEmpty())
        {
            neighborsCount++;
        }

        if (myIndex + 1 < mySlots.Count && !mySlots[myIndex + 1].IsEmpty())
        {
            neighborsCount++;
        }

        sourceCard.currentAttack += neighborsCount * attackPerNeighbor;
    }
}
