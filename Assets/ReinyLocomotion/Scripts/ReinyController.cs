using UnityEngine;
using UnityEngine.InputSystem;

namespace Reiny.Gameplay
{
    /// <summary>
    /// First playable Reiny. Code-driven locomotion for a GENERIC rig with
    /// fully in-place animation clips. Root motion is never enabled: this
    /// component owns all translation, the Animator only plays poses.
    ///
    /// Input actions are declared in code so the component is self-contained
    /// and does not depend on a .inputactions asset existing.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class ReinyController : MonoBehaviour
    {
        [Header("Speeds (m/s)")]
        [Tooltip("Measured animation stride implies only ~0.17 m/s. These are " +
                 "gameplay speeds chosen for responsiveness; foot sliding is expected and documented.")]
        [SerializeField] private float walkSpeed = 1.8f;
        [SerializeField] private float runSpeed = 4.0f;

        [Header("Turning")]
        [SerializeField] private float turnSmoothTime = 0.10f;

        [Header("Jump / gravity")]
        [SerializeField] private float jumpHeight = 1.0f;
        [SerializeField] private float gravity = -22f;
        [Tooltip("Small constant downward push so isGrounded stays stable on slopes/seams.")]
        [SerializeField] private float groundedStick = -2f;
        [Tooltip("Grace window after leaving ground where a jump is still allowed.")]
        [SerializeField] private float coyoteTime = 0.12f;

        [Header("Animator damping")]
        [SerializeField] private float speedDamp = 0.10f;

        [Header("References")]
        [Tooltip("Camera used for movement orientation. Falls back to Camera.main.")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController _cc;
        private Animator _animator;
        private Capstone.Gameplay.PlayerState _playerState;   // optional: gates sprint on stamina

        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _sprintAction;

        private Vector3 _velocity;          // vertical only; horizontal is applied directly
        private float _turnVelocity;
        private float _timeSinceGrounded;

        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashGrounded = Animator.StringToHash("Grounded");
        private static readonly int HashJump = Animator.StringToHash("Jump");

        // Exposed for the test HUD / debugging.
        public float CurrentPlanarSpeed { get; private set; }
        public bool IsGrounded { get; private set; }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _animator = GetComponentInChildren<Animator>();
            _playerState = GetComponent<Capstone.Gameplay.PlayerState>();

            if (_animator != null)
            {
                // Hard guarantee: this controller owns translation, never the clips.
                _animator.applyRootMotion = false;
            }

            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;

            BuildInputActions();
        }

        private void BuildInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _jumpAction = new InputAction("Jump", InputActionType.Button);
            _jumpAction.AddBinding("<Keyboard>/space");
            _jumpAction.AddBinding("<Gamepad>/buttonSouth");

            _sprintAction = new InputAction("Sprint", InputActionType.Button);
            _sprintAction.AddBinding("<Keyboard>/leftShift");
            _sprintAction.AddBinding("<Gamepad>/leftStickPress");
        }

        private void OnEnable()
        {
            _moveAction.Enable();
            _jumpAction.Enable();
            _sprintAction.Enable();
        }

        private void OnDisable()
        {
            _moveAction.Disable();
            _jumpAction.Disable();
            _sprintAction.Disable();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // ---- grounded ------------------------------------------------
            IsGrounded = _cc.isGrounded;
            if (IsGrounded)
            {
                _timeSinceGrounded = 0f;
                if (_velocity.y < 0f) _velocity.y = groundedStick;
            }
            else
            {
                _timeSinceGrounded += dt;
            }

            // ---- read input ----------------------------------------------
            Vector2 raw = _moveAction.ReadValue<Vector2>();
            if (raw.sqrMagnitude > 1f) raw.Normalize();

            // Stamina gates sprint. PlayerState is the authority on whether the
            // request is granted; it also handles drain, regen delay and the
            // exhausted-until-recovered rule. Absent PlayerState => always allowed.
            bool wantsSprint = _sprintAction.IsPressed();
            bool moving = raw.sqrMagnitude > 0.0001f;
            bool sprinting = _playerState != null
                ? _playerState.TickStamina(wantsSprint, moving, dt)
                : wantsSprint;

            // camera-relative, flattened
            Vector3 fwd = Vector3.forward, right = Vector3.right;
            if (cameraTransform != null)
            {
                fwd = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
                if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            }
            Vector3 wish = (fwd * raw.y + right * raw.x);
            float input = Mathf.Clamp01(wish.magnitude);
            if (input > 0.001f) wish /= input; else wish = Vector3.zero;

            float targetSpeed = (sprinting ? runSpeed : walkSpeed) * input;

            // ---- turn toward movement direction ---------------------------
            if (input > 0.01f)
            {
                float targetYaw = Mathf.Atan2(wish.x, wish.z) * Mathf.Rad2Deg;
                float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw,
                                                  ref _turnVelocity, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            // ---- jump -----------------------------------------------------
            bool canJump = IsGrounded || _timeSinceGrounded <= coyoteTime;
            if (_jumpAction.WasPressedThisFrame() && canJump)
            {
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _timeSinceGrounded = coyoteTime + 1f;   // consume the coyote window
                if (_animator != null) _animator.SetTrigger(HashJump);
            }

            // ---- gravity + move -------------------------------------------
            if (!IsGrounded) _velocity.y += gravity * dt;

            Vector3 motion = wish * targetSpeed;
            CurrentPlanarSpeed = motion.magnitude;
            motion.y = _velocity.y;
            _cc.Move(motion * dt);

            // ---- drive the animator ---------------------------------------
            if (_animator != null)
            {
                // 0 = idle, 0.5 = walk, 1 = run  (matches the blend tree thresholds)
                float norm;
                if (CurrentPlanarSpeed <= walkSpeed)
                    norm = Mathf.InverseLerp(0f, walkSpeed, CurrentPlanarSpeed) * 0.5f;
                else
                    norm = 0.5f + Mathf.InverseLerp(walkSpeed, runSpeed, CurrentPlanarSpeed) * 0.5f;

                _animator.SetFloat(HashSpeed, norm, speedDamp, dt);
                _animator.SetBool(HashGrounded, IsGrounded);
            }
        }
    }
}
