using UnityEngine;
using UnityEngine.InputSystem;
using UponHeavyTides.Player;

public class CameraTracker : MonoBehaviour
{
    [Header("Third-Person Action Camera (Close Behind Head/Shoulders)")]
    [SerializeField] public Transform target;
    [Tooltip("Distance directly behind character")]
    [SerializeField] public float distance = 2.2f;
    [Tooltip("Height of camera (just above the player's head)")]
    [SerializeField] public float height = 0.65f;
    [Tooltip("Horizontal shoulder offset")]
    [SerializeField] public float shoulderOffset = 0.15f;
    [SerializeField] public float followSharpness = 14.0f;

    [Header("Mouse Orbit & Pitch Controls")]
    [Tooltip("Horizontal mouse sensitivity")]
    [SerializeField] public float mouseSensitivityX = 0.16f;
    [Tooltip("Vertical mouse sensitivity")]
    [SerializeField] public float mouseSensitivityY = 0.13f;
    [Tooltip("Horizontal look speed with the controller's right stick (degrees per second)")]
    [SerializeField] public float stickSensitivityX = 150f;
    [Tooltip("Vertical look speed with the controller's right stick (degrees per second)")]
    [SerializeField] public float stickSensitivityY = 100f;
    [Tooltip("Invert vertical look axis")]
    [SerializeField] public bool invertY = false;
    [Tooltip("Minimum vertical angle (looking up)")]
    [SerializeField] public float minPitch = -25f;
    [Tooltip("Maximum vertical angle (looking down)")]
    [SerializeField] public float maxPitch = 50f;

    [Header("Collision Avoidance")]
    [SerializeField] private float collisionRadius = 0.20f;
    [SerializeField] private float minDistanceFromTarget = 0.6f;
    [SerializeField] private LayerMask collisionLayers = ~0;

    private float currentYaw = 0f;
    private float currentPitch = 6f;
    private bool isCursorLocked = true;

    private void Start()
    {
        FindPlayerTarget();
        if (target != null)
        {
            Vector3 dir = (transform.position - target.position);
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f)
            {
                currentYaw = Quaternion.LookRotation(-dir).eulerAngles.y;
            }
        }

        LockCursor(true);
    }

    private void FindPlayerTarget()
    {
        if (target != null) return;

        if (PlayerMovement.Instance != null)
        {
            target = PlayerMovement.Instance.transform;
            return;
        }

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            target = player.transform;
        }
    }

    private void Update()
    {
        if (UponHeavyTides.Core.PauseMenu.Instance != null && UponHeavyTides.Core.PauseMenu.Instance.IsPaused)
        {
            isCursorLocked = false;
            return;
        }
        if (UponHeavyTides.Level0.DialogueManager.Instance != null && UponHeavyTides.Level0.DialogueManager.Instance.IsCharacterDialogueActive)
        {
            return;
        }
        HandleCursorLockToggle();
        HandleMouseLook();
        HandleStickLook();
    }

    private void HandleStickLook()
    {
        Vector2 look = UponHeavyTides.Core.GameInput.Look;
        if (look.sqrMagnitude <= 0f) return;

        currentYaw += look.x * stickSensitivityX * Time.deltaTime;
        currentPitch -= look.y * stickSensitivityY * Time.deltaTime * (invertY ? -1f : 1f);
        currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);

        if (currentYaw < 0f) currentYaw += 360f;
        if (currentYaw >= 360f) currentYaw -= 360f;
    }

    private void HandleCursorLockToggle()
    {
        var mouse = Mouse.current;

        if (!isCursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            LockCursor(true);
        }
    }

    private void LockCursor(bool locked)
    {
        isCursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void HandleMouseLook()
    {
        if (!isCursorLocked) return;

        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 delta = mouse.delta.ReadValue();

        currentYaw += delta.x * mouseSensitivityX;
        currentPitch -= delta.y * mouseSensitivityY * (invertY ? -1f : 1f);
        currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);

        if (currentYaw < 0f) currentYaw += 360f;
        if (currentYaw >= 360f) currentYaw -= 360f;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            FindPlayerTarget();
            if (target == null) return;
        }

        Quaternion orbitRotation = Quaternion.Euler(currentPitch, currentYaw, 0f);

        Vector3 targetFocus = target.position + Vector3.up * height;

        Vector3 localOffset = new Vector3(shoulderOffset, 0f, -distance);
        Vector3 desiredPosition = targetFocus + orbitRotation * localOffset;

        Vector3 camRay = desiredPosition - targetFocus;
        float rayLen = camRay.magnitude;
        if (rayLen > 0.1f && Physics.SphereCast(targetFocus, collisionRadius, camRay.normalized, out RaycastHit hit, rayLen, collisionLayers, QueryTriggerInteraction.Ignore))
        {
            desiredPosition = targetFocus + camRay.normalized * Mathf.Max(hit.distance - 0.1f, minDistanceFromTarget);
        }

        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSharpness * Time.deltaTime);

        Vector3 lookTarget = targetFocus + orbitRotation * new Vector3(shoulderOffset * 0.4f, 0f, 1.5f);
        transform.LookAt(lookTarget);
    }

    public Quaternion GetCameraYawRotation()
    {
        return Quaternion.Euler(0f, currentYaw, 0f);
    }
}
