using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionRange = 4.5f;
    [SerializeField, Range(0f, 35f)] private float raySpreadAngle = 12f;
    [SerializeField] private float punchDamage = 25f;
    [SerializeField] private LayerMask targetLayerMask;
    [SerializeField] private float attackCooldown = 0.45f;

    [Header("Animation Settings")]
    [SerializeField] private string leftPunchTrigger = "Attack";
    [SerializeField] private string rightPunchTrigger = "AttackRight";

    [Header("Audio Settings")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hitSound;

    [Header("Stamina & Barrage Settings")]
    [Tooltip("Optional shared FloatVariableSO for stamina. Leave empty to use local stamina below.")]
    [SerializeField] private FloatVariableSO staminaVariable;
    [Tooltip("Optional event raised whenever stamina changes (e.g., to update a UI bar).")]
    [SerializeField] private GameEventSO onStaminaChanged;
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float currentStamina = 100f;
    [SerializeField] private float staminaRegenRate = 15f;
    [SerializeField] private float staminaRegenDelay = 1.0f;
    [SerializeField] private float barrageStaminaCostPerPunch = 12f;
    [SerializeField] private float barragePunchInterval = 0.14f;
    [SerializeField] private int maxBarragePunches = 8;

    [Header("Input Settings")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string attackActionName = "Attack";
    [SerializeField] private string barrageActionName = "Barrage";
    private InputAction attackAction;
    private InputAction barrageAction;

    private Animator anim;
    private Coroutine barrageCoroutine;
    private float regenCooldownTimer;
    private float nextAttackTime;
    private bool useRightPunch = false;

    private float CurrentStaminaValue
    {
        get => staminaVariable != null ? staminaVariable.value : currentStamina;
        set
        {
            float clamped = Mathf.Clamp(value, 0f, maxStamina);
            if (staminaVariable != null)
            {
                staminaVariable.value = clamped;
            }
            else
            {
                currentStamina = clamped;
            }
            onStaminaChanged?.Raise();
        }
    }

    void Awake()
    {
        anim = GetComponent<Animator>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (staminaVariable != null)
        {
            staminaVariable.value = Mathf.Clamp(staminaVariable.value, 0f, maxStamina);
        }
        else
        {
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        }

        if (inputActions != null)
        {
            var actionMap = inputActions.FindActionMap(actionMapName, false);
            if (actionMap != null)
            {
                attackAction = actionMap.FindAction(attackActionName, false);
                barrageAction = actionMap.FindAction(barrageActionName, false);
            }
            else
            {
                Debug.LogWarning($"[PlayerInteraction] Could not find Action Map '{actionMapName}'.");
            }
        }
    }

    void OnEnable()
    {
        attackAction?.Enable();
        barrageAction?.Enable();
    }

    void OnDisable()
    {
        attackAction?.Disable();
        barrageAction?.Disable();
    }

    void Update()
    {
        HandleStaminaRegen();

        bool attackPressed = (attackAction != null && attackAction.WasPressedThisFrame()) ||
                             (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        bool barragePressed = (barrageAction != null && barrageAction.WasPressedThisFrame()) ||
                              (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame);

        if (barragePressed && barrageCoroutine == null && CurrentStaminaValue >= barrageStaminaCostPerPunch)
        {
            barrageCoroutine = StartCoroutine(PunchBarrageRoutine());
        }
        else if (attackPressed && barrageCoroutine == null && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            ExecuteSinglePunch(leftPunchTrigger);
        }
    }

    private void HandleStaminaRegen()
    {
        if (barrageCoroutine != null)
        {
            return;
        }

        if (regenCooldownTimer > 0f)
        {
            regenCooldownTimer -= Time.deltaTime;
            return;
        }

        if (CurrentStaminaValue < maxStamina)
        {
            CurrentStaminaValue += staminaRegenRate * Time.deltaTime;
        }
    }

    private IEnumerator PunchBarrageRoutine()
    {
        int punchesThrown = 0;
        useRightPunch = false;
        regenCooldownTimer = staminaRegenDelay;

        while (punchesThrown < maxBarragePunches && CurrentStaminaValue >= barrageStaminaCostPerPunch)
        {
            CurrentStaminaValue -= barrageStaminaCostPerPunch;
            regenCooldownTimer = staminaRegenDelay;

            string triggerToFire = useRightPunch ? rightPunchTrigger : leftPunchTrigger;
            useRightPunch = !useRightPunch;

            ExecuteSinglePunch(triggerToFire);
            punchesThrown++;

            yield return new WaitForSeconds(barragePunchInterval);
        }

        nextAttackTime = Time.time + attackCooldown;
        barrageCoroutine = null;
    }

    private void ExecuteSinglePunch(string triggerName)
    {
        if (anim != null && !string.IsNullOrEmpty(triggerName))
        {
            anim.ResetTrigger(leftPunchTrigger);
            anim.ResetTrigger(rightPunchTrigger);
            anim.SetTrigger(triggerName);
        }

        PerformRaycastInteraction();
    }

    private void PerformRaycastInteraction()
    {
        Vector3 rayOrigin = transform.position + Vector3.up * 1f;
        Vector3[] directions = GetRaycastDirections();

        foreach (Vector3 dir in directions)
        {
            if (Physics.Raycast(rayOrigin, dir, out RaycastHit hit, interactionRange, targetLayerMask))
            {
                Debug.Log($"[Interaction] Successfully hit target: {hit.collider.gameObject.name}", hit.collider.gameObject);

                if (audioSource != null && hitSound != null)
                {
                    audioSource.PlayOneShot(hitSound);
                }

                GuardHealth guardHealth = hit.collider.GetComponentInParent<GuardHealth>();
                if (guardHealth != null)
                {
                    guardHealth.TakeDamage(punchDamage);
                }
                else
                {
                    HitFlashController flashController = hit.collider.GetComponent<HitFlashController>();
                    if (flashController != null)
                    {
                        flashController.TriggerFlash();
                    }
                }

                ComboManager comboManager = GetComponent<ComboManager>();
                if (comboManager != null)
                {
                    comboManager.AddHit();
                }

                return;
            }
        }

        Debug.Log("[Interaction] Raycast fired, but hit nothing within range.");
    }

    private Vector3[] GetRaycastDirections()
    {
        if (raySpreadAngle <= 0.01f)
        {
            return new[] { transform.forward };
        }

        Vector3 leftDir = Quaternion.Euler(0f, -raySpreadAngle, 0f) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0f, raySpreadAngle, 0f) * transform.forward;
        return new[] { transform.forward, leftDir, rightDir };
    }

    private void OnDrawGizmos()
    {
        Vector3 rayOrigin = transform.position + Vector3.up * 1f;
        Gizmos.color = Color.red;

        foreach (Vector3 dir in GetRaycastDirections())
        {
            Gizmos.DrawRay(rayOrigin, dir * interactionRange);
        }
    }
}