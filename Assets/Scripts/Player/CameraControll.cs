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

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;

        if (mainCamera != null)
        {
            defaultCameraLocalPos = mainCamera.transform.localPosition;
        }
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
                yRotation = Mathf.Clamp(yRotation, -45f, 45f);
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
