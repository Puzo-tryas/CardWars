using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Включает Idle/Walking по скорости NavMeshAgent и добавляет процедурное
/// «оглядывание» (поворот корпуса и головы) пока NPC стоит на месте.
/// Ожидает в Animator float-параметр "Speed" (Greater 0.1 -> Walking).
/// </summary>
public class NPCAnimation : MonoBehaviour
{
    private NavMeshAgent agent;
    private Animator animator;
    private Transform headBone;
    private Transform chestBone;
    private bool hasSpeedParameter;

    [Header("Движение")]
    [Tooltip("Скорость, при которой клип ходьбы проигрывается с обычной скоростью.")]
    [SerializeField] private float walkAnimationSpeed = 1f;
    [SerializeField] private float movingThreshold = 0.1f;

    [Header("Оглядывание (в покое)")]
    [SerializeField] private bool lookAround = true;
    [Tooltip("Максимальный угол поворота в каждую сторону, градусы.")]
    [SerializeField] private float lookYaw = 50f;
    [Tooltip("Скорость поворота головы, градусы в секунду.")]
    [SerializeField] private float lookTurnSpeed = 110f;
    [Tooltip("Пауза перед началом оглядывания, сек.")]
    [SerializeField] private float lookDelayMin = 1f;
    [SerializeField] private float lookDelayMax = 2.5f;
    [Tooltip("Какая часть поворота приходится на корпус, остальное — на голову.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float lookTorsoShare = 0.25f;

    // Ключевые кадры одного цикла: влево -> пауза -> центр -> вправо -> пауза -> центр.
    private static readonly float[] LookTimes = { 0f, 0.5f, 1.8f, 2.2f, 2.7f, 4.0f, 4.5f };
    private static readonly float[] LookValues = { 0f, 0.9f, 0.9f, 0f, -0.9f, -0.9f, 0f };

    private bool wasMoving;
    private bool isLooking;
    private float lookTime;
    private float lookDelay;
    private float currentYaw;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            // NavMeshAgent сам двигает NPC, root motion из клипов нужно отключить.
            animator.applyRootMotion = false;
            hasSpeedParameter = HasParameter(animator, "Speed");

            headBone = animator.GetBoneTransform(HumanBodyBones.Head);
            chestBone = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (chestBone == null)
                chestBone = animator.GetBoneTransform(HumanBodyBones.Chest);

            // Фолбэк для не-Humanoid ригов.
            if (headBone == null)
            {
                foreach (var t in animator.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "mixamorig:Head" || t.name == "Head")
                    {
                        headBone = t;
                        break;
                    }
                }
            }

            if (headBone == null)
                Debug.LogWarning($"[NPCAnimation] У {name} не найдена кость головы — оглядывание отключено.", this);
        }

        lookDelay = Random.Range(lookDelayMin, lookDelayMax);
    }

    private void Update()
    {
        if (agent == null || animator == null)
            return;

        float speed = agent.velocity.magnitude;
        bool moving = speed > movingThreshold;

        if (hasSpeedParameter)
            animator.SetFloat("Speed", speed);

        if (moving)
        {
            // Темп ходьбы подстраиваем под реальную скорость, чтобы не скользить.
            animator.speed = Mathf.Clamp(
                speed / Mathf.Max(0.1f, walkAnimationSpeed),
                0.1f,
                2f
            );

            if (!wasMoving)
            {
                isLooking = false;
                lookTime = 0f;
                lookDelay = Random.Range(lookDelayMin, lookDelayMax);
            }
        }
        else
        {
            animator.speed = 1f;

            if (lookAround && headBone != null)
            {
                if (isLooking)
                {
                    lookTime += Time.deltaTime;
                    if (lookTime >= LookTimes[LookTimes.Length - 1])
                    {
                        isLooking = false;
                        lookTime = 0f;
                        lookDelay = Random.Range(lookDelayMin, lookDelayMax);
                    }
                }
                else
                {
                    lookDelay -= Time.deltaTime;
                    if (lookDelay <= 0f)
                    {
                        isLooking = true;
                        lookTime = 0f;
                    }
                }
            }
        }

        wasMoving = moving;
    }

    private void LateUpdate()
    {
        if (animator == null)
            return;

        float targetYaw = 0f;
        if (isLooking && lookAround && !wasMoving)
            targetYaw = lookYaw * SampleLook(lookTime);

        currentYaw = Mathf.MoveTowards(currentYaw, targetYaw, lookTurnSpeed * Time.deltaTime);

        if (Mathf.Abs(currentYaw) < 0.01f || headBone == null)
            return;

        // Применяем поверх анимации, в мире, вокруг вертикальной оси.
        if (chestBone != null)
            chestBone.rotation = Quaternion.AngleAxis(currentYaw * lookTorsoShare, Vector3.up) * chestBone.rotation;

        headBone.rotation = Quaternion.AngleAxis(currentYaw * (1f - lookTorsoShare), Vector3.up) * headBone.rotation;
    }

    private static float SampleLook(float t)
    {
        for (int i = 1; i < LookTimes.Length; i++)
        {
            if (t <= LookTimes[i])
            {
                float k = (t - LookTimes[i - 1]) / (LookTimes[i] - LookTimes[i - 1]);
                return Mathf.Lerp(LookValues[i - 1], LookValues[i], Mathf.SmoothStep(0f, 1f, k));
            }
        }
        return LookValues[LookValues.Length - 1];
    }

    private static bool HasParameter(Animator a, string parameterName)
    {
        foreach (var p in a.parameters)
        {
            if (p.name == parameterName)
                return true;
        }
        return false;
    }
}
