using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New Building Line Attack Aura", menuName = "Card Abilities/Aura/Building Line Attack")]
public class BuildingLineAttackAura : CardAbility
{
    public int bonusAttack = 2;

    public override void ApplyAura(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager)
    {
        if (slot != null && !slot.IsEmpty())
        {
            slot.currentCardOnSlot.currentAttack += bonusAttack;
        }
    }
}