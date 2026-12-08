using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Damage All Enemies On Play", menuName = "Card Abilities/Battlecries/Damage All Enemies")]
public class DamageAllEnemiesOnPlay : CardAbility
{
    public int damageAmount = 1;

    public override void OnPlay(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager)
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

    public override bool CanBotPlay(CardDisplay sourceCard, TurnManager turnManager)
    {
        if (sourceCard == null || turnManager == null) return false;

        List<LandSlot> enemySlots = turnManager.GetSlotsForSide(!sourceCard.isPlayerCard);
        if (enemySlots == null) return false;

        // Проверяем, есть ли хотя бы одно вражеское существо на столе
        foreach (LandSlot enemySlot in enemySlots)
        {
            if (enemySlot != null && !enemySlot.IsEmpty())
            {
                return true; // Есть кого бить — бот может играть карту
            }
        }

        return false; // Стол пустой — бережём заклинание
    }
}