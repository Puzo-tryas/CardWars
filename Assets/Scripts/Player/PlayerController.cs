using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public bool isSitting = false;
    [SerializeField] private float moveSpeed = 10f;
    public Transform cameraTransform;
    private Rigidbody rb;
    private Animator animator;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();
    }

    void FixedUpdate()
    {
        if (isSitting)
        {
            if (rb != null) rb.isKinematic = true;
            if (animator != null) animator.SetFloat("Speed", 0f);
            return;
        }
        else
        {
            if (rb != null) rb.isKinematic = false;
        }

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 moveDirection = (forward * vertical + right * horizontal).normalized;

        if (rb != null)
        {
            rb.linearVelocity = new Vector3(moveDirection.x * moveSpeed, rb.linearVelocity.y, moveDirection.z * moveSpeed);
        }

        if (animator != null)
        {
            animator.SetFloat("Speed", moveDirection.magnitude * moveSpeed);
        }
    }
}
