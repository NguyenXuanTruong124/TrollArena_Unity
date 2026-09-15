using UnityEngine;

namespace TrollArena.Client.Camera
{
    public class ClientCameraLook : MonoBehaviour
    {
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private float sensitivity = 0.1f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 60f;

        private TrollArenaInputActions inputActions;

        private float yaw;
        private float pitch;
        private bool isLocalPlayer;

        private void Awake()
        {
            inputActions = new TrollArenaInputActions();
        }

        public void EnableLocalControl()
        {
            isLocalPlayer = true;
            Vector3 angles = cameraTarget.eulerAngles;
            yaw = angles.y;
            pitch = NormalizeAngle(angles.x);
            inputActions.Player.Look.Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (!isLocalPlayer) return;
            Vector2 lookInput = inputActions.Player.Look.ReadValue<Vector2>();

            yaw += lookInput.x * sensitivity;
            pitch -= lookInput.y * sensitivity;

            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        private float NormalizeAngle(float angle)
        {
            if (angle > 180f)
                angle -= 360f;

            return angle;
        }
    }
}
