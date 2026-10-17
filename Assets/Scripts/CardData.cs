using UnityEngine;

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
}
