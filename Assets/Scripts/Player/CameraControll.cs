using TMPro;
using UnityEngine;

public class CameraControll : MonoBehaviour
{
    [Header("Настройки вида сверху")]
    [SerializeField] private Transform topDownPoint;
    [SerializeField] private KeyCode topDownKey = KeyCode.X;
    [SerializeField] private float cameraMoveSpeed = 10f;

    public bool isTopDownView = false;
    private Vector3 defaultCameraLocalPos;

    public GameObject mainCamera;
    public float sensivity = 2f;
    private float xRotation = 0f;
    private float yRotation = 0f;
    [SerializeField] private PlayerController playerController;

    [Header("Подсказки управления")]
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private float hintRaycastDistance = 3f;

    private RectTransform hintRect;
    private Vector2 hintDefaultAnchoredPosition;
    private Vector2 hintDefaultSize;
    private Vector2 hintDefaultAnchorMin;
    private Vector2 hintDefaultAnchorMax;
    private Vector2 hintDefaultPivot;
    private float hintDefaultFontSize;
    private TextAlignmentOptions hintDefaultAlignment;
    private TurnManager turnManager;
    private int hintMode = -1;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;

        if (mainCamera != null)
        {
            defaultCameraLocalPos = mainCamera.transform.localPosition;
        }

        if (hintText == null)
        {
            GameObject hintObject = GameObject.Find("SitHint");
            if (hintObject != null)
                hintText = hintObject.GetComponent<TMP_Text>();
        }

        if (hintText != null)
        {
            hintRect = hintText.rectTransform;
            hintDefaultAnchoredPosition = hintRect.anchoredPosition;
            hintDefaultSize = hintRect.sizeDelta;
            hintDefaultAnchorMin = hintRect.anchorMin;
            hintDefaultAnchorMax = hintRect.anchorMax;
            hintDefaultPivot = hintRect.pivot;
            hintDefaultFontSize = hintText.fontSize;
            hintDefaultAlignment = hintText.alignment;
            hintText.gameObject.SetActive(false);
        }

        TurnManager[] managers =
            UnityEngine.Object.FindObjectsByType<TurnManager>(FindObjectsInactive.Exclude);
        if (managers.Length > 0)
            turnManager = managers[0];
    }

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * sensivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensivity;

        bool sitting = (playerController != null) ? playerController.isSitting : true;

        if(sitting)
        {
            xRotation -= mouseY;
            yRotation += mouseX;

            ChairController chair = playerController.transform.GetComponentInParent<ChairController>();

            bool isOnFloor = (chair != null && chair.currentState == ChairController.ChairState.OnFloor);

            if (!isOnFloor && Input.GetKeyDown(topDownKey))
            {
                ToggleTopDownView();
            }

            if (isOnFloor && isTopDownView)
            {
                ResetTopDownView();
            }

            if (isOnFloor)
            {
                xRotation = Mathf.Clamp(xRotation, -90f, -30f);
                yRotation = Mathf.Clamp(yRotation, -60f, 60f);
            }
            else if (isTopDownView)
            {
                xRotation = Mathf.Clamp(xRotation, 35f, 90f);
                yRotation = Mathf.Clamp(yRotation, -180f, 180f);
            }
            else
            {
                xRotation = Mathf.Clamp(xRotation, -45f, 45f);
                yRotation = Mathf.Clamp(yRotation, -75f, 75f);
            }

            mainCamera.transform.rotation = Quaternion.Euler(xRotation, yRotation, 0f);

            if (isTopDownView && topDownPoint != null)
            {
                mainCamera.transform.position = Vector3.Lerp(
                    mainCamera.transform.position,
                    topDownPoint.position,
                    Time.deltaTime * cameraMoveSpeed
                );
            }
            else
            {
                mainCamera.transform.localPosition = Vector3.Lerp(
                    mainCamera.transform.localPosition,
                    defaultCameraLocalPos,
                    Time.deltaTime * cameraMoveSpeed
                );
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (isTopDownView) ResetTopDownView();
                ChairInteraction currentChair = playerController.transform.GetComponentInParent<ChairInteraction>();

                if (currentChair != null)
                {
                    currentChair.StandUp(playerController.transform, playerController);
                    return;
                }
            }

        }

        else
        {
            if (isTopDownView) ResetTopDownView();

            playerController.transform.Rotate(Vector3.up * mouseX);
            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -80f, 80f);

            mainCamera.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            yRotation = 0f;
        }

        
        if (Input.GetKeyDown(KeyCode.E))
        {
            Ray ray = new Ray(mainCamera.transform.position, mainCamera.transform.forward);
            RaycastHit hit;

            if(Physics.Raycast(ray, out hit, 3f))
            {
                ChairInteraction chairInteraction = hit.collider.GetComponent<ChairInteraction>();

                if (chairInteraction != null && playerController != null)
                {
                    chairInteraction.SitDown(playerController.transform, playerController);
                }
            }
        }

        UpdateHint(sitting);
    }

    private void UpdateHint(bool sitting)
    {
        if (hintText == null) return;

        int desiredMode = -1;

        // Во время окна результата подсказки не показываем.
        if (turnManager == null || !turnManager.IsGameOverScreenVisible)
        {
            if (sitting)
                desiredMode = 1;
            else
                desiredMode = IsLookingAtAvailableChair() ? 2 : 0;
        }

        if (desiredMode == hintMode) return;

        hintMode = desiredMode;
        ApplyHint(desiredMode);
    }

    private bool IsLookingAtAvailableChair()
    {
        if (mainCamera == null) return false;

        Ray ray = new Ray(mainCamera.transform.position, mainCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, hintRaycastDistance))
        {
            ChairInteraction chair = hit.collider.GetComponent<ChairInteraction>();
            return chair != null && !chair.isOccupied;
        }

        return false;
    }

    private void ApplyHint(int mode)
    {
        if (hintText == null) return;

        if (mode < 0)
        {
            hintText.gameObject.SetActive(false);
            return;
        }

        if (mode == 0)
        {
            // Обычная подсказка, пока игрок не сидит.
            hintText.text = "Сядьте на стул";
            hintText.fontSize = hintDefaultFontSize;
            hintText.alignment = hintDefaultAlignment;
            hintRect.anchorMin = hintDefaultAnchorMin;
            hintRect.anchorMax = hintDefaultAnchorMax;
            hintRect.pivot = hintDefaultPivot;
            hintRect.anchoredPosition = hintDefaultAnchoredPosition;
            hintRect.sizeDelta = hintDefaultSize;
        }
        else if (mode == 2)
        {
            // Наведение на стул: к подсказке добавляется E.
            hintText.text = "Сядьте на стул — E";
            hintText.fontSize = hintDefaultFontSize;
            hintText.alignment = hintDefaultAlignment;
            hintRect.anchorMin = hintDefaultAnchorMin;
            hintRect.anchorMax = hintDefaultAnchorMax;
            hintRect.pivot = hintDefaultPivot;
            hintRect.anchoredPosition = hintDefaultAnchoredPosition;
            hintRect.sizeDelta = hintDefaultSize;
        }
        else
        {
            // Сидим: управление наверху справа, чтобы не перекрывать карты.
            hintText.text = "X — вид сверху\nЗажмите S, чтобы качаться\nПробел — встать\nУдерживайте ПКМ, чтобы приблизить карту";
            hintText.fontSize = 28f;
            hintText.alignment = TextAlignmentOptions.TopRight;
            hintRect.anchorMin = new Vector2(1f, 1f);
            hintRect.anchorMax = new Vector2(1f, 1f);
            hintRect.pivot = new Vector2(1f, 1f);
            hintRect.anchoredPosition = new Vector2(-30f, -30f);
            hintRect.sizeDelta = new Vector2(520f, 130f);
        }

        hintText.gameObject.SetActive(true);
    }

    private void ToggleTopDownView()
    {
        if (topDownPoint == null) return;

        isTopDownView = !isTopDownView;

        if (isTopDownView)
        {
            xRotation = 75f;
            yRotation = 0f;
        }
        else
        {
            xRotation = 15f;
            yRotation = 0f;
        }
    }

    private void ResetTopDownView()
    {
        isTopDownView = false;
        if (mainCamera != null)
        {
            mainCamera.transform.localPosition = defaultCameraLocalPos;
        }
    }
}
