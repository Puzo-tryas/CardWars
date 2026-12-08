using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewCardData", menuName = "New Card Data")]
public class CardData : ScriptableObject
{
    public enum CardType
    {
        Creature,
        Spell,
        Building
    }

    public enum FactionType
    {
        Neutral,
        Corn,
        Plains
    }

    [Header("Общая информация")]
    public string cardName;
    public CardType cardType = CardType.Creature;
    public FactionType faction = FactionType.Neutral;

    [Header("Характеристики")]
    public int manaCost;
    public int attack;
    public int health;

    [Header("Визуал")]
    public Sprite cardArt;

    [Header("Способности")]
    public List<CardAbility> abilities = new List<CardAbility>();
}
