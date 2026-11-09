using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public bool isSitting = false;
    [SerializeField] private float moveSpeed = 10f;
    public Transform cameraTransform;





    void Start()
    {
        
    }

    void Update()
    {
        if (isSitting) return;

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 moveDirection = forward * vertical + right * horizontal;

        transform.Translate(moveDirection * moveSpeed * Time.deltaTime, Space.World);
    }
}
