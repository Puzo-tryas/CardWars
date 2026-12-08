using UnityEngine;

public class CameraControll : MonoBehaviour
{
    public GameObject mainCamera;
    public float sensivity = 2f;

    private float xRotation = 0f;
    private float yRotation = 0f;
    private bool resultMenuOpen = false;

    [SerializeField] private PlayerController playerController;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (resultMenuOpen) return;

        if (playerController == null || mainCamera == null)
            return;

        float mouseX = Input.GetAxis("Mouse X") * sensivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensivity;

        bool sitting = playerController.isSitting;

        if (sitting)
        {
            xRotation -= mouseY;
            yRotation += mouseX;

            ChairController chair = playerController.transform
                .GetComponentInParent<ChairController>();

            if (chair != null &&
                chair.currentState == ChairController.ChairState.OnFloor)
            {
                xRotation = Mathf.Clamp(xRotation, -90f, -30f);
                yRotation = Mathf.Clamp(yRotation, -60f, 60f);
            }
            else
            {
                xRotation = Mathf.Clamp(xRotation, -45f, 45f);
                yRotation = Mathf.Clamp(yRotation, -45f, 45f);
            }

            mainCamera.transform.rotation =
                Quaternion.Euler(xRotation, yRotation, 0f);

            if (Input.GetKeyDown(KeyCode.Space))
            {
                LeaveTable();
                return;
            }
        }
        else
        {
            playerController.transform.Rotate(Vector3.up * mouseX);

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -80f, 80f);

            mainCamera.transform.localRotation =
                Quaternion.Euler(xRotation, 0f, 0f);

            yRotation = 0f;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            Ray ray = new Ray(
                mainCamera.transform.position,
                mainCamera.transform.forward
            );

            RaycastHit hit;

            if (Physics.Raycast(ray, out hit, 3f))
            {
                ChairInteraction chairInteraction =
                    hit.collider.GetComponent<ChairInteraction>();

                if (chairInteraction != null)
                {
                    chairInteraction.SitDown(
                        playerController.transform,
                        playerController
                    );
                }
            }
        }
    }

    public void SetResultMenu(bool open)
    {
        resultMenuOpen = open;

        Cursor.lockState = open
            ? CursorLockMode.None
            : CursorLockMode.Locked;

        Cursor.visible = open;
    }

    public bool LeaveTable()
    {
        if (playerController == null)
            return false;

        if (!playerController.isSitting)
            return true;

        ChairInteraction chair = playerController.transform
            .GetComponentInParent<ChairInteraction>();

        if (chair == null)
            return false;

        chair.StandUp(
            playerController.transform,
            playerController
        );

        return true;
    }
}