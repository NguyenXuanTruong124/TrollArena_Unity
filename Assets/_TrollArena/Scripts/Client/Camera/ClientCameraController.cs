using TrollArena.Client.Player;
using TrollArena.Shared.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace TrollArena.Client.Camera
{
    public class ClientCameraController : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera cinemachineCamera;

        [SerializeField] private Transform cameraTarget;
        [SerializeField] private float sensitivity = 0.1f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 60f;
        [SerializeField]private float targetHeight = 1.5f;
        private TrollArenaInputActions inputActions;

        private float yaw;
        private float pitch;

        private void Awake()
        {
            inputActions = new TrollArenaInputActions();
        }

        private void OnEnable()
        {
            inputActions.Player.Enable();
        }

        private void OnDisable()
        {
            inputActions.Player.Disable();
        }
        private void LateUpdate()
        {
            ClientPlayerSetup localPlayer = LocalPlayerProvider.LocalPlayer;

            if (localPlayer == null) return;
            //Transform playerTransform = localPlayer.transform;
            Transform visualTarget = localPlayer.VisualTarget;
            if (visualTarget == null) return;
            cameraTarget.position = visualTarget.position + Vector3.up * targetHeight;
            Vector2 lookInput = inputActions.Player.Look.ReadValue<Vector2>();
            yaw += lookInput.x * sensitivity;
            pitch -= lookInput.y * sensitivity;

            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0f);
            if (cinemachineCamera.Target.TrackingTarget != cameraTarget)
            {
                cinemachineCamera.Target.TrackingTarget = cameraTarget;
                Debug.Log("[CAMERA] Following local player.");
            }
        }
    }
}
