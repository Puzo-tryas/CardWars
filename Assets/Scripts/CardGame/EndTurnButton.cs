using System.Collections;
using UnityEngine;

public class EndTurnButton : MonoBehaviour
{
    [SerializeField] private bool isPlayerHand = true;

    [SerializeField] private TurnManager turnManager;
    [SerializeField] private HandManager playerHandManager;

    [Header("Цвета состояния кнопки")]
    [SerializeField] private Color activeColor = new Color(0.18f, 0.55f, 0.25f, 1f);
    [SerializeField] private Color hoverColor = new Color(0.3f, 0.85f, 0.38f, 1f);
    [SerializeField] private Color inactiveColor = new Color(0.22f, 0.22f, 0.22f, 1f);

    [Header("Анимация нажатия и наведения")]
    [SerializeField] private float pressDepth = 0.015f;
    [SerializeField] private float pressDuration = 0.16f;
    [SerializeField] private float hoverScaleMultiplier = 1.06f; 

    private Renderer buttonRenderer;
    private Material buttonMaterial;
    private Vector3 initialLocalPos;
    private Vector3 initialLocalScale;
    private bool isAnimatingPress = false;

    private void Awake()
    {
        buttonRenderer = GetComponent<Renderer>();
        if (buttonRenderer != null)
        {
            buttonMaterial = buttonRenderer.material;
        }
        initialLocalPos = transform.localPosition;
        initialLocalScale = transform.localScale;
    }

    private void Update()
    {
        if (buttonMaterial == null || turnManager == null) return;

        bool canEndTurn = !turnManager.isGamePaused && turnManager.isGameStarted && turnManager.turn;

        if (!canEndTurn)
        {
            buttonMaterial.color = Color.Lerp(buttonMaterial.color, inactiveColor, Time.deltaTime * 10f);
            transform.localScale = Vector3.Lerp(transform.localScale, initialLocalScale, Time.deltaTime * 10f);
            SetEmission(Color.black);
            return;
        }


        bool isHovered = false;
        if (Camera.main != null)
        {
            Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider.gameObject == gameObject)
            {
                isHovered = true;
            }
        }


        Color targetColor = isHovered ? hoverColor : activeColor;
        buttonMaterial.color = Color.Lerp(buttonMaterial.color, targetColor, Time.deltaTime * 12f);


        float pulse = 0.4f;
        if (playerHandManager != null && playerHandManager.currentMana == 0)
        {
            pulse = 0.5f + Mathf.Sin(Time.time * 5f) * 0.4f;
        }
        SetEmission(targetColor * (isHovered ? 0.9f : pulse));


        Vector3 targetScale = isHovered ? initialLocalScale * hoverScaleMultiplier : initialLocalScale;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * 12f);
    }

    private void SetEmission(Color emissionColor)
    {
        if (buttonMaterial != null && buttonMaterial.HasProperty("_EmissionColor"))
        {
            if (emissionColor == Color.black)
            {
                buttonMaterial.DisableKeyword("_EMISSION");
            }
            else
            {
                buttonMaterial.EnableKeyword("_EMISSION");
                buttonMaterial.SetColor("_EmissionColor", emissionColor);
            }
        }
    }

    public void PressButton()
    {
        if (turnManager == null || turnManager.isGamePaused) return;
        SFXManager.Instance?.PlaySFX(SFXManager.Instance.endTurnBtnClip, SFXManager.Instance.endTurnBtnVolume);

        if (turnManager.turn)
        {
            if (!isAnimatingPress)
            {
                StartCoroutine(PressRoutine());
            }
            turnManager.StartBattlePhase();
        }
    }

    private IEnumerator PressRoutine()
    {
        isAnimatingPress = true;
        Vector3 pressedPos = initialLocalPos - new Vector3(0f, pressDepth, 0f);
            
        float halfTime = pressDuration * 0.5f;
        float elapsed = 0f;

        while (elapsed < halfTime)
        {
            elapsed += Time.deltaTime;
            transform.localPosition = Vector3.Lerp(initialLocalPos, pressedPos, elapsed / halfTime);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfTime)
        {
            elapsed += Time.deltaTime;
            transform.localPosition = Vector3.Lerp(pressedPos, initialLocalPos, elapsed / halfTime);
            yield return null;
        }

        transform.localPosition = initialLocalPos;
        isAnimatingPress = false;
    }
}
