using UnityEngine;

public class LandSlot : MonoBehaviour
{
    public CardDisplay currentCardOnSlot;
    public CardDisplay currentBuildingOnSlot;

    [Header("Настройки подсветки слота")]
    [SerializeField] private Color availableGlowColor = new Color(0.15f, 0.55f, 0.2f, 1f); // Мягкий зелёный
    [SerializeField] private Color hoverGlowColor = new Color(0.3f, 1f, 0.4f, 1f);       // Яркий зелёный при наведении

    private Renderer slotRenderer;
    private Material slotMaterial;
    private Color originalEmissionColor;
    private bool hadEmissionEnabled;

    private void Awake()
    {
        // Ищем Renderer либо на самом слоте, либо на родительской плитке земли
        slotRenderer = GetComponent<Renderer>();
        if (slotRenderer == null && transform.parent != null)
        {
            slotRenderer = transform.parent.GetComponent<Renderer>();
        }

        if (slotRenderer != null)
        {
            slotMaterial = slotRenderer.material;
            hadEmissionEnabled = slotMaterial.IsKeywordEnabled("_EMISSION");
            if (slotMaterial.HasProperty("_EmissionColor"))
            {
                originalEmissionColor = slotMaterial.GetColor("_EmissionColor");
            }
        }
    }

    public bool IsEmpty()
    {
        return currentCardOnSlot == null;
    }
    public bool IsBuildingSlotEmpty()
    {
        return currentBuildingOnSlot == null;
    }

    // 0 = выкл, 1 = слот свободен (мягкая подсветка), 2 = прицел наведён на этот слот (яркая подсветка)
    public void SetHighlightState(int state)
    {
        if (slotMaterial == null || !slotMaterial.HasProperty("_EmissionColor")) return;

        if (state == 0 || !IsEmpty())
        {
            slotMaterial.SetColor("_EmissionColor", originalEmissionColor);
            if (!hadEmissionEnabled)
            {
                slotMaterial.DisableKeyword("_EMISSION");
            }
        }
        else if (state == 1)
        {
            slotMaterial.EnableKeyword("_EMISSION");
            slotMaterial.SetColor("_EmissionColor", availableGlowColor);
        }
        else if (state == 2)
        {
            slotMaterial.EnableKeyword("_EMISSION");
            slotMaterial.SetColor("_EmissionColor", hoverGlowColor);
        }
    }
}
