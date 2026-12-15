using UnityEngine;
using UnityEngine.InputSystem;

namespace UponHeavyTides.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        public static PlayerMovement Instance { get; private set; }

        [Header("Movement")]
        [SerializeField] private float movingSpeed = 7.0f;
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float rotationSpeed = 12f;

        [Header("Jump")]
        [SerializeField] private float jumpHeight = 1.3f;
        [SerializeField] private float gravity = -20f;

        [Header("Camera Reference")]
        [SerializeField] private Camera playerCamera;

        [Header("Animation")]
        [SerializeField] private Animator animator;

        private CharacterController characterController;
        private PlayerInputReader input;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private Vector3 spawnPosition;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            characterController = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (playerCamera == null) playerCamera = Camera.main;
            spawnPosition = transform.position;

            if (GetComponent<UponHeavyTides.Interaction.ObjectiveGuidePointer>() == null)
            {
                gameObject.AddComponent<UponHeavyTides.Interaction.ObjectiveGuidePointer>();
            }
            if (GetComponent<UponHeavyTides.Interaction.ControlsHUD>() == null)
            {
                gameObject.AddComponent<UponHeavyTides.Interaction.ControlsHUD>();
            }
        }

        private void Start()
        {
            spawnPosition = transform.position;
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }
        }

        private void Update()
        {
            if (characterController == null) return;

            if (UponHeavyTides.Level0.DialogueManager.Instance != null &&
                UponHeavyTides.Level0.DialogueManager.Instance.IsCharacterDialogueActive)
            {
                horizontalVelocity = Vector3.zero;
                verticalVelocity = 0f;
                if (animator != null)
                {
                    animator.SetFloat("Speed", 0f);
                }
                return;
            }

            if (transform.position.y < -15f)
            {
                characterController.enabled = false;
                transform.position = spawnPosition;
                verticalVelocity = 0f;
                horizontalVelocity = Vector3.zero;
                characterController.enabled = true;
                return;
            }

            ApplyHorizontalMovement();
            ApplyVerticalMovement();
            characterController.Move((horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            RotateTowardsMovement();

            if (animator != null)
            {
                animator.SetFloat("Speed", horizontalVelocity.magnitude);
                animator.SetBool("IsGrounded", characterController.isGrounded);
            }
        }

        private void ApplyHorizontalMovement()
        {
            float horizontal = 0f;
            float vertical = 0f;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;

                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
            }

            if (input != null)
            {
                try
                {
                    Vector2 moveInput = input.Move;
                    if (Mathf.Abs(moveInput.x) > 0.05f || Mathf.Abs(moveInput.y) > 0.05f)
                    {
                        horizontal += moveInput.x;
                        vertical += moveInput.y;
                    }
                }
                catch
                {
                }
            }

            Vector2 inputDir = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);

            Vector3 camForward = Vector3.forward;
            Vector3 camRight = Vector3.right;

            if (playerCamera == null) playerCamera = Camera.main;
            if (playerCamera != null)
            {
                camForward = playerCamera.transform.forward;
                camRight = playerCamera.transform.right;
                camForward.y = 0f;
                camRight.y = 0f;
                camForward.Normalize();
                camRight.Normalize();
            }

            Vector3 desired = (camForward * inputDir.y + camRight * inputDir.x) * movingSpeed;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, acceleration * Time.deltaTime);
        }

        private void ApplyVerticalMovement()
        {
            bool jumpPressed = false;
            bool shieldUsesSpace = UponHeavyTides.Level2.PlayerCombat.Instance != null &&
                                   UponHeavyTides.Core.GameState.HasShellShield &&
                                   !UponHeavyTides.Core.GameState.ShellShieldBroken;
            var keyboard = Keyboard.current;
            if (!shieldUsesSpace && keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                jumpPressed = true;
            }

            if (!shieldUsesSpace && input != null)
            {
                try
                {
                    if (input.JumpPressed) jumpPressed = true;
                }
                catch
                {
                }
            }

            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (characterController.isGrounded && jumpPressed)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                if (animator != null) animator.SetTrigger("Jump");
                UponHeavyTides.Core.GameAudioManager.Instance?.PlayJumpSFX();
            }

            verticalVelocity += gravity * Time.deltaTime;
        }

        private void RotateTowardsMovement()
        {
            if (horizontalVelocity.sqrMagnitude <= 0.05f) return;
            Quaternion target = Quaternion.LookRotation(horizontalVelocity);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.deltaTime);
        }
    }
}
