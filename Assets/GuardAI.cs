using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class GuardAI : MonoBehaviour
{
    public enum GuardState
    {
        Patrol,
        Chase
    }

    [Header("FSM State")]
    [SerializeField] private GuardState currentState = GuardState.Patrol;

    [Header("Patrol Settings")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float waypointWaitTime = 1.0f;
    [SerializeField] private float waypointArriveThreshold = 0.5f;
    [SerializeField] private float patrolSpeed = 3.5f;

    [Header("Chase & Target Settings")]
    [SerializeField] private Transform playerTarget;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float chaseSpeed = 6.0f;
    [SerializeField] private float loseSightGraceTime = 2.0f;
    [SerializeField] private float repathInterval = 0.1f;

    [Header("Attack / Damage Settings")]
    [SerializeField] private bool canDamagePlayer = true;
    [SerializeField] private float attackRange = 2.0f;
    [SerializeField] private float attackCooldown = 1.25f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float facePlayerTurnSpeed = 12f;
    [SerializeField] private FloatVariableSO playerHealthValue;
    [SerializeField] private GameEventSO onPlayerHealthChanged;
    [SerializeField] private Health legacyPlayerHealthSO;

    [Header("Vision Cone & Raycast")]
    [SerializeField] private float viewDistance = 12f;
    [SerializeField, Range(0f, 180f)] private float viewAngle = 70f;
    [SerializeField] private float eyeHeight = 1.5f;
    [SerializeField] private LayerMask obstructionMask = ~0;

    [Header("Visual Feedback (Material Swap)")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Material alertMaterial;
    [SerializeField] private bool restorePatrolMaterialOnLoseSight = true;

    private NavMeshAgent agent;
    private Material defaultMaterial;

    private int currentWaypointIndex = 0;
    private float waitTimer = 0f;
    private float loseSightTimer = 0f;
    private float repathTimer = 0f;
    private float attackTimer = 0f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (targetRenderer == null)
        {
            targetRenderer = GetComponentInChildren<Renderer>();
        }

        if (targetRenderer != null)
        {
            defaultMaterial = targetRenderer.sharedMaterial;
        }

        if (playerTarget == null && !string.IsNullOrEmpty(playerTag))
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
            {
                playerTarget = playerObj.transform;
            }
        }
    }

    private void Start()
    {
        EnterState(currentState);
    }

    private void Update()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            return;
        }

        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;
        }

        bool canSeePlayer = CanSeePlayer();

        switch (currentState)
        {
            case GuardState.Patrol:
                UpdatePatrolState(canSeePlayer);
                break;

            case GuardState.Chase:
                UpdateChaseState(canSeePlayer);
                break;
        }
    }

    private void EnterState(GuardState nextState)
    {
        currentState = nextState;

        if (currentState == GuardState.Patrol)
        {
            agent.speed = patrolSpeed;
            agent.stoppingDistance = 0f;
            waitTimer = 0f;
            loseSightTimer = 0f;

            if (restorePatrolMaterialOnLoseSight && targetRenderer != null && defaultMaterial != null)
            {
                targetRenderer.sharedMaterial = defaultMaterial;
            }

            MoveToCurrentWaypoint();
        }
        else if (currentState == GuardState.Chase)
        {
            agent.speed = chaseSpeed;
            agent.stoppingDistance = canDamagePlayer ? Mathf.Max(attackRange * 0.75f, 0.5f) : 0f;
            loseSightTimer = 0f;
            repathTimer = 0f;

            if (targetRenderer != null && alertMaterial != null)
            {
                targetRenderer.sharedMaterial = alertMaterial;
            }

            if (playerTarget != null)
            {
                agent.SetDestination(playerTarget.position);
            }
        }
    }

    private void UpdatePatrolState(bool canSeePlayer)
    {
        if (canSeePlayer)
        {
            EnterState(GuardState.Chase);
            return;
        }

        if (waypoints == null || waypoints.Length == 0)
        {
            return;
        }

        Transform targetWaypoint = waypoints[currentWaypointIndex];
        if (targetWaypoint == null)
        {
            AdvanceWaypointIndex();
            MoveToCurrentWaypoint();
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= waypointArriveThreshold)
        {
            waitTimer += Time.deltaTime;
            if (waitTimer >= waypointWaitTime)
            {
                waitTimer = 0f;
                AdvanceWaypointIndex();
                MoveToCurrentWaypoint();
            }
        }
    }

    private void UpdateChaseState(bool canSeePlayer)
    {
        if (playerTarget == null)
        {
            EnterState(GuardState.Patrol);
            return;
        }

        if (canSeePlayer)
        {
            loseSightTimer = 0f;
        }
        else
        {
            loseSightTimer += Time.deltaTime;
            if (loseSightTimer >= loseSightGraceTime)
            {
                EnterState(GuardState.Patrol);
                return;
            }
        }

        float distanceToPlayer = Vector3.Distance(transform.position, playerTarget.position);
        if (canDamagePlayer && distanceToPlayer <= attackRange)
        {
            FacePlayerSmoothly();

            if (attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                DealDamageToPlayer();
            }
        }

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            agent.SetDestination(playerTarget.position);
        }
    }

    private void FacePlayerSmoothly()
    {
        if (playerTarget == null) return;

        Vector3 dirToPlayer = playerTarget.position - transform.position;
        dirToPlayer.y = 0f;

        if (dirToPlayer.sqrMagnitude > 0.0001f)
        {
            Quaternion lookRot = Quaternion.LookRotation(dirToPlayer.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, facePlayerTurnSpeed * Time.deltaTime);
        }
    }

    private void DealDamageToPlayer()
    {
        Debug.Log($"[GuardAI] {name} dealt {attackDamage} damage to player.");

        if (playerHealthValue != null)
        {
            playerHealthValue.value = Mathf.Max(playerHealthValue.value - attackDamage, 0f);
            onPlayerHealthChanged?.Raise();
        }
        else if (legacyPlayerHealthSO != null)
        {
            legacyPlayerHealthSO.Subtract(attackDamage);
        }
        else
        {
            Debug.LogWarning($"[GuardAI] {name} has no health reference assigned (Player Health Value or Legacy Player Health SO).");
        }
    }

    private void MoveToCurrentWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Transform wp = waypoints[currentWaypointIndex];
        if (wp != null && agent.isOnNavMesh)
        {
            agent.SetDestination(wp.position);
        }
    }

    private void AdvanceWaypointIndex()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
    }

    private bool CanSeePlayer()
    {
        if (playerTarget == null) return false;

        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        Vector3 playerCenter = playerTarget.position + Vector3.up * 1.0f;
        Vector3 toPlayer = playerCenter - eyePosition;

        float distanceToPlayer = toPlayer.magnitude;
        if (distanceToPlayer > viewDistance)
        {
            return false;
        }

        Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
        Vector3 flatDirection = new Vector3(toPlayer.x, 0f, toPlayer.z).normalized;

        if (flatForward.sqrMagnitude < 0.0001f || flatDirection.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        float angleToPlayer = Vector3.Angle(flatForward, flatDirection);
        if (angleToPlayer > viewAngle * 0.5f)
        {
            return false;
        }

        if (Physics.Raycast(eyePosition, toPlayer.normalized, out RaycastHit hit, distanceToPlayer, obstructionMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == playerTarget || hit.transform.IsChildOf(playerTarget))
            {
                return true;
            }

            return false;
        }

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;

        Gizmos.color = currentState == GuardState.Chase ? Color.red : Color.yellow;
        Gizmos.DrawWireSphere(eyePosition, viewDistance);

        if (canDamagePlayer)
        {
            Gizmos.color = new Color(1f, 0.35f, 0f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, attackRange);
        }

        float halfAngle = viewAngle * 0.5f;
        Vector3 forwardFlat = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
        if (forwardFlat.sqrMagnitude > 0.0001f)
        {
            Vector3 leftBoundary = Quaternion.Euler(0f, -halfAngle, 0f) * forwardFlat * viewDistance;
            Vector3 rightBoundary = Quaternion.Euler(0f, halfAngle, 0f) * forwardFlat * viewDistance;

            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(eyePosition, leftBoundary);
            Gizmos.DrawRay(eyePosition, rightBoundary);
        }

        if (playerTarget != null)
        {
            Vector3 playerCenter = playerTarget.position + Vector3.up * 1.0f;
            Gizmos.color = CanSeePlayer() ? Color.red : Color.gray;
            Gizmos.DrawLine(eyePosition, playerCenter);
        }
    }
}