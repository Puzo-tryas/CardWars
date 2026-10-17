using UnityEngine;

public class CameraControll : MonoBehaviour
{
    public GameObject mainCamera;
    public float sensivity = 2f;
    private float xRotation = 0f;
    private float yRotation = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * sensivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensivity;

        xRotation -= mouseY;
        yRotation += mouseX;

        xRotation = Mathf.Clamp(xRotation, -45f, 45f);
        yRotation = Mathf.Clamp(yRotation, -45f, 45f);

        mainCamera.transform.rotation = Quaternion.Euler(xRotation, yRotation, 0f);
    }
}
