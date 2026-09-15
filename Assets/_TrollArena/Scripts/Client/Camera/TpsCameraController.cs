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

        private float yaw;
        private float pitch;

        private void LateUpdate()
        {
            Transform target = Player.LocalPlayerCameraTarget.Current;

            if (target == null || Mouse.current == null) return;
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            yaw += mouseDelta.x * sensitivity;
            pitch -= mouseDelta.y * sensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 offset = rotation * new Vector3(0f, height, -distance);
            cameraTransform.position = target.position + offset;
            cameraTransform.LookAt(target.position + Vector3.up * height);
        }
    }
}

