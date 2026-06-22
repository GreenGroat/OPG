using UnityEngine;

namespace ZeroMinute
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerStats))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float acceleration = 13f;
        [SerializeField] private float airControl = 0.55f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float coyoteTime = 0.14f;
        [SerializeField] private float jumpBuffer = 0.14f;

        [Header("Look")]
        [SerializeField] private float mouseSensitivity = 2.1f;
        [SerializeField] private float maxLookAngle = 86f;
        [SerializeField] private float interactDistance = 3.4f;

        private CharacterController controller;
        private PlayerStats stats;
        private Camera viewCamera;
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private float pitch;
        private float coyoteTimer;
        private float jumpBufferTimer;
        private bool movementEnabled = true;

        public Camera ViewCamera => viewCamera;
        public bool IsMoving => planarVelocity.sqrMagnitude > 0.25f;

        public void Configure(Camera camera)
        {
            viewCamera = camera;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            stats = GetComponent<PlayerStats>();
        }

        private void Start()
        {
            LockCursor(true);
        }

        private void Update()
        {
            if (!movementEnabled || Time.timeScale <= 0f || ZeroMinuteGame.Instance == null ||
                ZeroMinuteGame.Instance.InputLocked)
            {
                return;
            }

            UpdateLook();
            UpdateMovement();
            UpdateInteraction();
        }

        private void UpdateLook()
        {
            float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;
            transform.Rotate(Vector3.up, mouseX, Space.World);
            pitch = Mathf.Clamp(pitch - mouseY, -maxLookAngle, maxLookAngle);
            if (viewCamera != null)
            {
                viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        private void UpdateMovement()
        {
            bool grounded = controller.isGrounded;
            coyoteTimer = grounded ? coyoteTime : coyoteTimer - Time.deltaTime;
            jumpBufferTimer = Input.GetButtonDown("Jump") ? jumpBuffer : jumpBufferTimer - Time.deltaTime;

            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1f);

            bool sprinting = Input.GetKey(KeyCode.LeftShift) && input.y > 0.1f;
            float speed = sprinting ? stats.SprintSpeed : stats.WalkSpeed;
            Vector3 desired = (transform.right * input.x + transform.forward * input.y) * speed;
            float response = grounded ? acceleration : acceleration * airControl;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, response * Time.deltaTime);

            if (jumpBufferTimer > 0f && coyoteTimer > 0f)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                AudioSynth.Play(transform.position, AudioSynth.Tone.Jump, 0.28f);
            }

            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);

            if (transform.position.y < -12f)
            {
                GetComponent<PlayerHealth>()?.TakeDamage(999, transform.position);
            }
        }

        private void UpdateInteraction()
        {
            if (viewCamera == null) return;

            Ray ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, ~0, QueryTriggerInteraction.Ignore) &&
                hit.collider.TryGetComponent(out Interactable interactable) && interactable.Enabled)
            {
                UIController.Instance?.SetPrompt($"[E] {interactable.Prompt}");
                if (Input.GetKeyDown(KeyCode.E))
                {
                    interactable.Interact(this);
                }
            }
            else
            {
                UIController.Instance?.SetPrompt(string.Empty);
            }
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            controller.enabled = true;
        }

        public void SetMovementEnabled(bool enabled)
        {
            movementEnabled = enabled;
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
