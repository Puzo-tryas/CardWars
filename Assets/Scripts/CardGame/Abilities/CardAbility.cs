using UnityEngine;

public abstract class CardAbility : ScriptableObject
{
    [TextArea] public string description;

    public virtual void OnPlay(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager) { }

    public virtual void OnDeath(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager) { }

    public virtual void ApplyAura(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager) { }
    public virtual void RemoveAura(CardDisplay sourceCard, LandSlot slot, TurnManager turnManager) { }
}