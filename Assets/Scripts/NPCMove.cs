
using UnityEngine;
using UnityEngine.AI;

public class NPCMove : MonoBehaviour
{
    public float radius = 5f;
    public float minWait = 2f;
    public float maxWait = 5f;

    private NavMeshAgent agent;
    private float waitTime;
    private bool waiting;
    private float turnSpeed;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent.isOnNavMesh)
        {
            GoRandom();
        }
    }

    void Update()
    {
        if (!agent.isOnNavMesh)
            return;

        if (waiting)
        {
            waitTime -= Time.deltaTime;

            transform.Rotate(0, turnSpeed * Time.deltaTime, 0);

            if (waitTime <= 0)
            {
                waiting = false;
                agent.isStopped = false;
                GoRandom();
            }
        }
        else
        {
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                StopNPC();
            }
        }
    }

    void GoRandom()
    {
        for (int i = 0; i < 20; i++)
        {
            Vector3 random = Random.insideUnitSphere * radius;
            random += transform.position;

            NavMeshHit hit;

            if (NavMesh.SamplePosition(random, out hit, 2f, agent.areaMask))
            {
                NavMeshPath path = new NavMeshPath();

                agent.CalculatePath(hit.position, path);

                if (path.status == NavMeshPathStatus.PathComplete &&
                    Vector3.Distance(transform.position, hit.position) > 1f)
                {
                    agent.SetDestination(hit.position);
                    return;
                }
            }
        }

        StopNPC();
    }

    void StopNPC()
    {
        agent.isStopped = true;
        waiting = true;

        waitTime = Random.Range(minWait, maxWait);
        turnSpeed = Random.Range(-50f, 50f);
    }
}
