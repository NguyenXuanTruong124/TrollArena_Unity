using TrollArena.Shared.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrollArena.Client.Camera
{
    public class TpsCameraController : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float distance = 5f;
        [SerializeField] private float height = 1.5f;
        [SerializeField] private float sensitivity = 0.15f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 60f;

        [Header("Camera Shake")]
        [SerializeField] private float shakeDuration = 0.3f;
        [SerializeField] private float shakeIntensity = 0.2f;

        private float yaw;
        private float pitch;

        private float shakeTimer;
        private float currentShakeDuration;
        private float currentShakeIntensity;

        private void OnEnable()
        {
            BombCameraShakeReceiver.CameraShakeRequested += Shake;
        }

        private void OnDisable()
        {
            BombCameraShakeReceiver.CameraShakeRequested -= Shake;
        }

        private void LateUpdate()
        {
            Transform target = Player.LocalPlayerCameraTarget.Current;

            if (target == null || Mouse.current == null) return;
            if (Mouse.current != null)
            {
                Vector2 mouseDelta = Mouse.current.delta.ReadValue();

                yaw += mouseDelta.x * sensitivity;
                pitch -= mouseDelta.y * sensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }


            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = rotation * new Vector3(0f, height, -distance);
            Vector3 cameraPosition = target.position + offset;
            Quaternion cameraRotation = Quaternion.LookRotation(
                target.position + Vector3.up * height - cameraPosition
            );

            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - Time.deltaTime);

                float strength = currentShakeDuration > 0f ? shakeTimer / currentShakeDuration : 0f;

                Vector3 shakeOffset = Random.insideUnitSphere * currentShakeIntensity * strength;
                cameraPosition += cameraRotation * shakeOffset;
            }

            cameraTransform.SetPositionAndRotation(cameraPosition, cameraRotation);
        }

        public void Shake()
        {
            Shake(shakeIntensity, shakeDuration);
        }

        public void Shake(float intensity, float duration)
        {
            Debug.Log(
        $"[CAMERA SHAKE] Shake called | " +
        $"Intensity={intensity} | Duration={duration}"
    );

            if (intensity <= 0f || duration <= 0f) return;

            shakeTimer = duration;
            currentShakeDuration = duration;
            currentShakeIntensity = intensity;
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current != null &&
                Keyboard.current.f9Key.wasPressedThisFrame)
            {
                Shake(0.5f, 0.5f);
            }
#endif
        }
    }
}

