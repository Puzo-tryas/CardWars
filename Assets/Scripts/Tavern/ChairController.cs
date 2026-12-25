using UnityEngine;
using TMPro;

public class ChairController : MonoBehaviour
{
    [SerializeField] private CameraControll cam;
    public enum ChairState
    {
        Normal,
        Falling,
        OnFloor
    }
    [SerializeField] private ChairInteraction chairInteraction;

    public ChairState currentState = ChairState.Normal;

    private float currentAngle = 0f;

    private Quaternion startRotation;
    [SerializeField] private float tiltSpeed = 30f;
    [SerializeField] private int maxQte = 5;
    [SerializeField] private float maxAngle = 25f;
    [SerializeField] private float fallSpeed = 120f;
    [SerializeField] private GameObject qteUI;
    [SerializeField] private GameObject inGameUI;
    [SerializeField] private GameObject crosshair;
    [SerializeField] private TMP_Text qteInstructionText;
    [SerializeField] private TMP_Text qteCountText;

    private int currentQte;

    private void Start()
    {
        startRotation = transform.localRotation;
    }

    private void Update()
    {
        if (chairInteraction == null || !chairInteraction.isOccupied) return;

        switch (currentState)
        {
            case ChairState.Normal:
                currentQte = 0;
                if (Input.GetKeyDown(KeyCode.S) && (cam == null || cam.isTopDownView == false)) SFXManager.Instance?.PlaySFX(SFXManager.Instance.chairSqueaky, SFXManager.Instance.chairSqueakyVolume);

                if (Input.GetKey(KeyCode.S) && (cam == null || cam.isTopDownView == false))
                {
                    currentAngle += tiltSpeed * Time.deltaTime;
                }
                else
                {
                    currentAngle -= tiltSpeed * Time.deltaTime;
                }

                currentAngle = Mathf.Clamp(currentAngle, 0f, 35f);

                if(currentAngle > maxAngle)
                {
                    currentState = ChairState.Falling;
                    inGameUI.SetActive(false);
                    crosshair.SetActive(false);
                }

                transform.localRotation = startRotation * Quaternion.Euler(-currentAngle, 0f, 0f);

                break;

            case ChairState.Falling:
                currentAngle = Mathf.MoveTowards(currentAngle, 90f, fallSpeed * Time.deltaTime);

                transform.localRotation = startRotation * Quaternion.Euler(-currentAngle, 0f, 0f);

                if(currentAngle >= 90)
                {
                    currentState = ChairState.OnFloor;
                    SFXManager.Instance?.PlaySFX(SFXManager.Instance.chairFallClip, SFXManager.Instance.chairFallVolume);
                    qteUI.SetActive(true);
                    if (qteCountText != null) qteCountText.text = $"{maxQte}";
                    if (qteInstructionText != null) qteInstructionText.text = "Нажимайте E";
                }

                break;

            case ChairState.OnFloor:
                if (Input.GetKeyDown(KeyCode.E))
                {
                    currentQte++;
                    qteCountText.text = $"{maxQte - currentQte}";
                }

                if(currentQte >= 5)
                {
                    currentAngle = 0;
                    transform.localRotation = startRotation;
                    currentState = ChairState.Normal;
                    qteUI.SetActive(false);
                    inGameUI.SetActive(true);
                    crosshair.SetActive(true);
                }

                break;
        }
    }
}
