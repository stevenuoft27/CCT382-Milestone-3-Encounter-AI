using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target & Offset")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.6f, 0f);
    [SerializeField] private float distance = 4.5f;

    [Header("Mouse Look Settings")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minPitch = -35f;
    [SerializeField] private float maxPitch = 65f;
    [SerializeField] private bool lockCursorOnStart = true;

    [Header("Camera Collision")]
    [SerializeField] private LayerMask collisionMask = ~0;
    [SerializeField] private float collisionRadius = 0.2f;

    private float yaw;
    private float pitch = 15f;
    private bool gameplayInputEnabled = true;

    private void Start()
    {
        if (lockCursorOnStart)
        {
            LockCursor(true);
        }

        if (target != null)
        {
            yaw = target.eulerAngles.y;
        }
    }

    private void Update()
    {
        if (!gameplayInputEnabled) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            LockCursor(false);
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            LockCursor(true);
        }

        if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
        {
            // Pointer delta is already per-frame movement in pixels; do not multiply by Time.deltaTime
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            yaw += mouseDelta.x * mouseSensitivity;
            pitch -= mouseDelta.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivotPosition = target.position + pivotOffset;
        Vector3 desiredCameraPos = pivotPosition - (rotation * Vector3.forward * distance);

        Vector3 direction = desiredCameraPos - pivotPosition;
        if (Physics.SphereCast(pivotPosition, collisionRadius, direction.normalized, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            desiredCameraPos = pivotPosition + direction.normalized * Mathf.Max(hit.distance - 0.1f, 0.5f);
        }

        transform.position = desiredCameraPos;
        transform.rotation = rotation;
    }

    public void SetGameplayInputEnabled(bool enabled)
    {
        gameplayInputEnabled = enabled;
        if (!enabled)
        {
            LockCursor(false);
        }
    }

    public void LockCursor(bool isLocked)
    {
        Cursor.lockState = isLocked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !isLocked;
    }
}