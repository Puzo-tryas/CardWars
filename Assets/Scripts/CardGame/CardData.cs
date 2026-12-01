using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewCardData", menuName = "New Card Data")]
public class CardData : ScriptableObject
{
    [Header("Общая информация")]
    public string cardName;

    [Header("Характеристики")]
    public int manaCost;
    public int attack;
    public int health;

    [Header("Визуал")]
    public Sprite cardArt;

    [Header("Способности")]
    public List<CardAbility> abilities = new List<CardAbility>();
}
