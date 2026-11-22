using UnityEngine;

namespace TrollArena.Shared.Map
{
    /// <summary>
    /// Classifies a 3D map region for gameplay rules, gift spawn eligibility, and safe drop validation.
    /// Gizmos are Editor-only and stripped from production builds.
    /// </summary>
    public class MapRegionVolume : MonoBehaviour
    {
        [Header("Classification")]
        [SerializeField] private string regionName = "Region";
        [SerializeField] private PlayableRegionType regionType = PlayableRegionType.SAFE_PLAYABLE;
        [SerializeField] private Vector3 size = new Vector3(10f, 6f, 10f);
        [SerializeField] private Vector3 centerOffset = Vector3.zero;

        [Header("Spawn & Drop Rules")]
        [SerializeField] private bool allowCommonGifts = true;
        [SerializeField] private bool allowValuableGifts = false;
        [SerializeField] private bool allowSpecialGift = false;
        [SerializeField] private bool allowDroppedGifts = true;
        [TextArea(1, 3)]
        [SerializeField] private string notes;

        public string RegionName => regionName;
        public PlayableRegionType RegionType => regionType;
        public Vector3 Size => size;
        public Vector3 CenterOffset => centerOffset;
        public bool AllowCommonGifts => allowCommonGifts;
        public bool AllowValuableGifts => allowValuableGifts;
        public bool AllowSpecialGift => allowSpecialGift;
        public bool AllowDroppedGifts => allowDroppedGifts;
        public string Notes => notes;

        public Bounds WorldBounds => new Bounds(transform.TransformPoint(centerOffset), Vector3.Scale(size, transform.lossyScale));

        public bool ContainsPoint(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint) - centerOffset;
            Vector3 half = size * 0.5f;
            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z;
        }

        public void Configure(
            string name,
            PlayableRegionType type,
            Vector3 boxSize,
            bool common,
            bool valuable,
            bool special,
            bool drops,
            string regionNotes = "")
        {
            regionName = name;
            regionType = type;
            size = boxSize;
            allowCommonGifts = common;
            allowValuableGifts = valuable;
            allowSpecialGift = special;
            allowDroppedGifts = drops;
            notes = regionNotes;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Color c = regionType switch
            {
                PlayableRegionType.SAFE_PLAYABLE => new Color(0.2f, 0.85f, 0.35f, 0.25f),
                PlayableRegionType.CONTESTED_PLAYABLE => new Color(1.0f, 0.75f, 0.1f, 0.25f),
                PlayableRegionType.HIGH_RISK_PLAYABLE => new Color(1.0f, 0.35f, 0.1f, 0.28f),
                PlayableRegionType.TRANSIT_ONLY => new Color(0.2f, 0.65f, 1.0f, 0.22f),
                PlayableRegionType.NON_PLAYABLE => new Color(0.5f, 0.5f, 0.5f, 0.22f),
                PlayableRegionType.HAZARD => new Color(0.95f, 0.1f, 0.15f, 0.30f),
                _ => new Color(1f, 1f, 1f, 0.2f)
            };

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = c;
            Gizmos.DrawCube(centerOffset, size);
            Gizmos.color = new Color(c.r, c.g, c.b, 0.9f);
            Gizmos.DrawWireCube(centerOffset, size);
        }
#endif
    }
}
