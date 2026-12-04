using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Damage All Enemies On Death", menuName = "Card Abilities/Deathrattle/Damage All Enemies")]
public class DamageAllEnemiesOnDeath : CardAbility
{
    public int damageAmount = 1;

    public override void OnDeath(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager)
    {
        if (sourceCard == null || turnManager == null) return;

        List<LandSlot> enemySlots = turnManager.GetSlotsForSide(!sourceCard.isPlayerCard);
        if (enemySlots == null) return;

        List<CardDisplay> targets = new List<CardDisplay>();
        foreach (LandSlot enemySlot in enemySlots)
        {
            if (enemySlot != null && !enemySlot.IsEmpty())
            {
                targets.Add(enemySlot.currentCardOnSlot);
            }
        }

        foreach (CardDisplay target in targets)
        {
            if (target != null)
            {
                target.TakeDamage(damageAmount);
            }
        }
    }
}