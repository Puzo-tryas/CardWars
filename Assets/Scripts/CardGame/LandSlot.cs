using UnityEngine;

public class LandSlot : MonoBehaviour
{
    public CardDisplay currentCardOnSlot;

    public bool IsEmpty()
    {
        return currentCardOnSlot == null;
    }
}
