using TrollArena.Client.Player;
using TrollArena.Shared.Combat;
using Unity.Cinemachine;
using UnityEngine;

namespace TrollArena.Client.Camera
{
    public class ClientCameraController : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private float sensitivity = 0.1f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 60f;
        [SerializeField] private float targetHeight = 1.5f;

        [Header("Camera Shake")]
        [SerializeField]
        private CinemachineBasicMultiChannelPerlin cameraNoise;

        [SerializeField] private float defaultShakeIntensity = 2f;
        [SerializeField] private float defaultShakeDuration = 0.35f;

        private TrollArenaInputActions inputActions;

        private float yaw;
        private float pitch;
        private bool hasInitializedAngles;

        private float shakeTimer;
        private float shakeDuration;
        private float shakeIntensity;

        private void Awake()
        {
            inputActions = new TrollArenaInputActions();

            if (cameraNoise == null && cinemachineCamera != null)
            {
                cameraNoise =
                    cinemachineCamera.GetComponent<
                        CinemachineBasicMultiChannelPerlin>();
            }

            if (cameraNoise != null)
                cameraNoise.AmplitudeGain = 0f;
        }

        private void OnEnable()
        {
            inputActions.Player.Enable();
            BombCameraShakeReceiver.CameraShakeRequested += Shake;
            hasInitializedAngles = false;
        }

        private void OnDisable()
        {
            inputActions.Player.Disable();
            BombCameraShakeReceiver.CameraShakeRequested -= Shake;
            shakeTimer = 0f;
            hasInitializedAngles = false;

            if (cameraNoise != null)
                cameraNoise.AmplitudeGain = 0f;
        }

        private void Update()
        {
            if (shakeTimer <= 0f)
                return;

            shakeTimer = Mathf.Max(
                0f,
                shakeTimer - Time.deltaTime
            );

            float normalizedTime =
                shakeDuration > 0f
                    ? shakeTimer / shakeDuration
                    : 0f;

            // Rung mạnh lúc đầu, giảm dần về 0.
            float strength = normalizedTime * normalizedTime;

            if (cameraNoise != null)
            {
                cameraNoise.AmplitudeGain =
                    shakeIntensity * strength;
            }
        }

        public bool ReconcileReconnectOwner(ClientPlayerSetup player)
        {
            if (!isActiveAndEnabled || player == null || !player.IsOwner || !player.IsSpawned ||
                LocalPlayerProvider.LocalPlayer != player || player.VisualTarget == null ||
                cameraTarget == null || cinemachineCamera == null) { DiagnosticCamera(player, "MissingOwnerProviderOrCameraDependency"); return false; }
            cameraTarget.position = player.VisualTarget.position + Vector3.up * targetHeight;
            cinemachineCamera.Target.TrackingTarget = cameraTarget;
            DiagnosticCamera(player, "BindingAssigned");
            return cinemachineCamera.Target.TrackingTarget == cameraTarget &&
                cameraTarget.position == player.VisualTarget.position + Vector3.up * targetHeight;
        }
        private string diagnosticCameraKey;
        private void DiagnosticCamera(ClientPlayerSetup player, string reason)
        {
            string key = $"{TrollArena.Client.Network.ClientReconnectManager.DiagnosticExpectedCharacter}:{reason}:{player?.NetworkObjectId}:{cinemachineCamera?.Target.TrackingTarget?.GetInstanceID()}";
            if (diagnosticCameraKey == key) return;
            diagnosticCameraKey = key;
            var brain = FindFirstObjectByType<CinemachineBrain>();
            TrollArena.Client.Network.ClientReconnectManager.DiagnosticEvent("CAMERA_BIND", $"Reason={reason} | OwnerClientId={player?.OwnerClientId} | Visual={player?.VisualTarget?.name}:{player?.VisualTarget?.GetInstanceID()}:{player?.VisualTarget?.position.ToString("F3")} | SceneTarget={cameraTarget?.name}:{cameraTarget?.GetInstanceID()}:{cameraTarget?.position.ToString("F3")} | TrackingTarget={cinemachineCamera?.Target.TrackingTarget?.name}:{cinemachineCamera?.Target.TrackingTarget?.GetInstanceID()} | LookAt={cinemachineCamera?.Target.LookAtTarget?.name} | BrainEnabled={brain?.isActiveAndEnabled} | ActiveVirtualCamera={brain?.ActiveVirtualCamera?.Name} | CameraPosition={brain?.transform.position.ToString("F3")} | ControllerEnabled={isActiveAndEnabled} | ProviderMatches={LocalPlayerProvider.LocalPlayer == player}");
        }
        private void LateUpdate()
        {
            ClientPlayerSetup localPlayer =
                LocalPlayerProvider.LocalPlayer;

            if (localPlayer == null ||
                cameraTarget == null ||
                cinemachineCamera == null)
            {
                return;
            }

            Transform visualTarget = localPlayer.VisualTarget;

            if (visualTarget == null)
                return;

            // Đồng bộ góc nhìn ban đầu theo hướng mặt nhân vật khi bắt đầu trận
            if (!hasInitializedAngles)
            {
                yaw = visualTarget.eulerAngles.y;
                pitch = 10f; // Góc nhìn nhẹ từ trên xuống bao quát
                hasInitializedAngles = true;
            }

            cameraTarget.position =
                visualTarget.position +
                Vector3.up * targetHeight;

            Vector2 lookInput =
                inputActions.Player.Look.ReadValue<Vector2>();

            yaw += lookInput.x * sensitivity;
            pitch -= lookInput.y * sensitivity;

            pitch = Mathf.Clamp(
                pitch,
                minPitch,
                maxPitch
            );

            cameraTarget.rotation =
                Quaternion.Euler(pitch, yaw, 0f);

            if (cinemachineCamera.Target.TrackingTarget != cameraTarget)
            {
                cinemachineCamera.Target.TrackingTarget =
                    cameraTarget;

                Debug.Log("[CAMERA] Following local player.");
            }
        }

        public void Shake()
        {
            Shake(
                defaultShakeIntensity,
                defaultShakeDuration
            );
        }

        public void Shake(float intensity, float duration)
        {
            if (cameraNoise == null ||
                intensity <= 0f ||
                duration <= 0f)
            {
                return;
            }

            if (shakeTimer > 0f)
            {
                float currentIntensity =
                    shakeIntensity *
                    Mathf.Pow(shakeTimer / shakeDuration, 2f);

                intensity = Mathf.Max(
                    intensity,
                    currentIntensity
                );
            }

            shakeIntensity = intensity;
            shakeDuration = duration;
            shakeTimer = duration;

            cameraNoise.AmplitudeGain = intensity;

            Debug.Log(
                $"[CAMERA SHAKE] Started | " +
                $"Intensity={intensity:F2} | " +
                $"Duration={duration:F2}"
            );
        }
    }
}
