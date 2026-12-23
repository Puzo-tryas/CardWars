using UnityEngine;
using UnityEngine.AI;

public class NPCAnimation : MonoBehaviour
{
    private NavMeshAgent agent;
    private Animator animator;

    [SerializeField] private float walkAnimationSpeed = 1.5f;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (agent == null || animator == null)
            return;

        float speed = agent.velocity.magnitude;

        animator.SetFloat("Speed", speed);

        if (speed > 0.1f)
        {
            animator.speed = Mathf.Clamp(
                speed / Mathf.Max(0.1f, walkAnimationSpeed),
                0.1f,
                2f
            );
        }
        else
        {
            animator.speed = 1f;
        }
    }
}