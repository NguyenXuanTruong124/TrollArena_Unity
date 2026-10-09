using UnityEngine;
using UnityEngine.InputSystem;

namespace Capstone.Gameplay
{
    /// <summary>
    /// Minimal third-person follow camera. No Cinemachine dependency — this is a
    /// deliberately small, readable rig for the vertical slice.
    ///
    /// ReinyController reads this camera's transform for camera-relative movement,
    /// so the yaw owned here is the same yaw that steers the character.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReinyFollowCamera : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Leave empty to auto-find the object tagged Player.")]
        [SerializeField] private Transform target;
        [Tooltip("Aim point height above the target's feet. Reiny is ~1.90 m tall.")]
        [SerializeField] private float aimHeight = 1.25f;

        [Header("Framing — party-game distance")]
        [SerializeField] private float distance = 6.5f;
        [SerializeField] private float height = 2.6f;

        [Header("Orbit")]
        [SerializeField] private float yawSensitivity = 0.12f;
        [SerializeField] private float pitchSensitivity = 0.08f;
        [SerializeField] private float minPitch = -5f;
        [SerializeField] private float maxPitch = 45f;
        [SerializeField] private float startPitch = 14f;

        [Header("Smoothing")]
        [SerializeField] private float followSmoothTime = 0.08f;

        [Header("Collision")]
        [Tooltip("Pull the camera in when geometry would come between it and Reiny.")]
        [SerializeField] private bool avoidClipping = true;
        [SerializeField] private float probeRadius = 0.28f;
        [SerializeField] private float minDistance = 1.6f;
        [SerializeField] private LayerMask blockingLayers = ~0;

        private float _yaw;
        private float _pitch;
        private Vector3 _vel;
        private InputAction _look;

        private void Awake()
        {
            _pitch = startPitch;
            _yaw = transform.eulerAngles.y;

            _look = new InputAction("Look", InputActionType.Value, expectedControlType: "Vector2");
            _look.AddBinding("<Mouse>/delta");
            _look.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=12,y=12)");
        }

        private void OnEnable() => _look.Enable();
        private void OnDisable() => _look.Disable();

        private void Start()
        {
            if (target == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) target = p.transform;
            }
            if (target != null) transform.position = DesiredPosition(out _);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector2 look = _look.ReadValue<Vector2>();
            _yaw += look.x * yawSensitivity;
            _pitch = Mathf.Clamp(_pitch - look.y * pitchSensitivity, minPitch, maxPitch);

            Vector3 desired = DesiredPosition(out Vector3 aim);
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _vel, followSmoothTime);
            transform.rotation = Quaternion.LookRotation(aim - transform.position, Vector3.up);
        }

        private Vector3 DesiredPosition(out Vector3 aim)
        {
            aim = target.position + Vector3.up * aimHeight;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 back = rot * Vector3.back;
            Vector3 desired = aim + back * distance + Vector3.up * (height - aimHeight);

            if (avoidClipping)
            {
                Vector3 dir = desired - aim;
                float len = dir.magnitude;
                if (len > 0.001f)
                {
                    dir /= len;
                    if (Physics.SphereCast(aim, probeRadius, dir, out RaycastHit hit, len,
                                           blockingLayers, QueryTriggerInteraction.Ignore))
                    {
                        desired = aim + dir * Mathf.Max(minDistance, hit.distance - probeRadius);
                    }
                }
            }
            return desired;
        }
    }
}
