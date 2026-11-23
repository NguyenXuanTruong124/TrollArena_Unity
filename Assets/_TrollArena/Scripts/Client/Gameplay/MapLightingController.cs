
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TrollArena.Client.Gameplay
{
    public class MapLightingController : MonoBehaviour
    {
        [System.Serializable]
        public class MapLightingSettings
        {
            [Header("Skybox")]
            public Material skybox;

            [Header("Ambient Lighting")]
            public AmbientMode ambientMode = AmbientMode.Trilight;

            public Color ambientSkyColor = Color.gray;
            public Color ambientEquatorColor = Color.gray;
            public Color ambientGroundColor = Color.gray;
            public Color ambientFlatColor = Color.gray;

            [Min(0f)]
            public float ambientIntensity = 1f;

            [Header("Fog")]
            public bool enableFog = true;
            public FogMode fogMode = FogMode.Linear;
            public Color fogColor = Color.gray;

            [Min(0f)]
            public float fogDensity = 0.01f;

            public float fogStartDistance = 0f;
            public float fogEndDistance = 100f;

            [Header("Map Lighting Objects")]
            public GameObject lightingRoot;
            public Volume globalVolume;
        }

        [Header("Winter - MapId 1")]
        [SerializeField]
        private MapLightingSettings winter =
            new MapLightingSettings
            {
                ambientMode = AmbientMode.Trilight,
                fogMode = FogMode.Linear
            };

        [Header("Fire - MapId 2")]
        [SerializeField]
        private MapLightingSettings fire =
            new MapLightingSettings
            {
                ambientMode = AmbientMode.Flat,
                fogMode = FogMode.ExponentialSquared
            };

        [Header("Gameplay Camera")]
        [SerializeField] private UnityEngine.Camera gameplayCamera;

        [Header("Options")]
        [SerializeField] private bool updateEnvironment = true;

        public int ActiveMapId { get; private set; } = -1;

        private void Awake()
        {
            if (gameplayCamera == null)
                gameplayCamera = UnityEngine.Camera.main;
        }

        public void ApplyMapLighting(int mapId)
        {
            MapLightingSettings settings;

            switch (mapId)
            {
                case 1:
                    settings = winter;
                    break;

                case 2:
                    settings = fire;
                    break;

                default:
                    Debug.LogWarning(
                        $"[MapLighting] Invalid MapId: {mapId}"
                    );
                    return;
            }

            ApplyEnvironment(settings);
            ApplyMapObjects(mapId);
            EnableCameraPostProcessing();

            ActiveMapId = mapId;

            if (updateEnvironment)
                DynamicGI.UpdateEnvironment();

            Debug.Log(
                $"[MapLighting] Applied lighting for MapId={mapId}"
            );
        }

        private void ApplyEnvironment(MapLightingSettings settings)
        {
            // Skybox
            if (settings.skybox != null)
            {
                RenderSettings.skybox = settings.skybox;
            }
            else
            {
                Debug.LogWarning(
                    "[MapLighting] Skybox material is missing."
                );
            }

            // Ambient Lighting
            RenderSettings.ambientMode = settings.ambientMode;
            RenderSettings.ambientIntensity =
                settings.ambientIntensity;

            if (settings.ambientMode == AmbientMode.Trilight)
            {
                RenderSettings.ambientSkyColor =
                    settings.ambientSkyColor;

                RenderSettings.ambientEquatorColor =
                    settings.ambientEquatorColor;

                RenderSettings.ambientGroundColor =
                    settings.ambientGroundColor;
            }
            else if (settings.ambientMode == AmbientMode.Flat)
            {
                RenderSettings.ambientLight =
                    settings.ambientFlatColor;
            }

            // Fog
            RenderSettings.fog = settings.enableFog;
            RenderSettings.fogMode = settings.fogMode;
            RenderSettings.fogColor = settings.fogColor;

            if (settings.fogMode == FogMode.Linear)
            {
                RenderSettings.fogStartDistance =
                    settings.fogStartDistance;

                RenderSettings.fogEndDistance =
                    Mathf.Max(
                        settings.fogStartDistance + 0.01f,
                        settings.fogEndDistance
                    );
            }
            else
            {
                RenderSettings.fogDensity =
                    settings.fogDensity;
            }
        }

        private void ApplyMapObjects(int mapId)
        {
            bool isWinter = mapId == 1;

            SetLightingRoot(winter, isWinter);
            SetLightingRoot(fire, !isWinter);

            SetVolume(winter, isWinter);
            SetVolume(fire, !isWinter);
        }

        private void SetLightingRoot(
            MapLightingSettings settings,
            bool active)
        {
            if (settings.lightingRoot != null)
                settings.lightingRoot.SetActive(active);
        }

        private void SetVolume(
            MapLightingSettings settings,
            bool active)
        {
            if (settings.globalVolume != null)
                settings.globalVolume.enabled = active;
        }

        private void EnableCameraPostProcessing()
        {
            if (gameplayCamera == null)
                gameplayCamera = UnityEngine.Camera.main;

            if (gameplayCamera == null)
            {
                Debug.LogWarning(
                    "[MapLighting] Gameplay Camera not found."
                );
                return;
            }

            var cameraData =
                gameplayCamera.GetUniversalAdditionalCameraData();

            if (cameraData != null)
                cameraData.renderPostProcessing = true;
        }
    }
}
