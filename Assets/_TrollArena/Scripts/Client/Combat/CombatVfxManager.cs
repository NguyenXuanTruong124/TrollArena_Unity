using TrollArena.Shared.Combat;
using UnityEngine;

namespace TrollArena.Client.Combat
{
    public class CombatVfxManager : MonoBehaviour
    {
        public static CombatVfxManager Instance { get; private set; }

        [Header("VFX Prefabs")]
        [SerializeField] private GameObject bombExplosionPrefab;
        [SerializeField] private GameObject playerHitPrefab;

        [Header("Lifetime")]
        [SerializeField] private float bombVfxLifetime = 3f;
        [SerializeField] private float hitVfxLifetime = 1.5f;
        private void OnEnable()
        {
            CombatVfxEvents.BombExploded += PlayBombExplosion;
            CombatVfxEvents.PlayerHit += PlayPlayerHit;
            Debug.Log("[VFX MANAGER] Enabled and listening.");
        }

        private void OnDisable()
        {
            CombatVfxEvents.BombExploded -= PlayBombExplosion;
            CombatVfxEvents.PlayerHit -= PlayPlayerHit;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void PlayBombExplosion(Vector3 position)
        {
            Debug.Log(
        $"[VFX CALL] Manager={GetInstanceID()} | Frame={Time.frameCount}"
    );
            SpawnVfx(
                bombExplosionPrefab,
                position,
                Quaternion.identity,
                bombVfxLifetime
            );
        }

        public void PlayPlayerHit(Vector3 position)
        {
            SpawnVfx(
                playerHitPrefab,
                position,
                Quaternion.identity,
                hitVfxLifetime
            );
        }

        private void SpawnVfx(
    GameObject prefab,
    Vector3 position,
    Quaternion rotation,
    float lifetime)
        {
            if (prefab == null)
            {
                Debug.LogError("[VFX] Prefab is NULL!");
                return;
            }

            GameObject instance = Instantiate(
                prefab,
                position,
                rotation
            );

            Debug.Log(
                $"[VFX] Created {instance.name} | ID={instance.GetInstanceID()}"
            );

            Destroy(instance, lifetime);
        }

        private void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current == null ||
                !UnityEngine.InputSystem.Keyboard.current.f8Key.wasPressedThisFrame)
                return;

            UnityEngine.Camera mainCamera = UnityEngine.Camera.main;

            if (mainCamera == null)
            {
                Debug.LogError("[VFX TEST] Main Camera not found!");
                return;
            }

            Vector3 spawnPosition =
                mainCamera.transform.position +
                mainCamera.transform.forward * 3f;

            PlayBombExplosion(spawnPosition);

            Debug.Log("[VFX TEST] F8 pressed - spawning explosion.");
        }
    }
}