using System;
using System.Collections.Generic;
using TrollArena.Shared.Map;
using UnityEngine;

namespace TrollArena.Shared.Gift
{
    public struct SafeDropResult
    {
        public bool UsedFallbackAnchor;
        public Vector3 Position;
        public Vector3 SurfaceNormal;
        public string ResolvedSource;
    }

    /// <summary>
    /// Server-side placement resolver for dropped Gifts (from combat hits or hazard falls).
    /// Ensures dropped Gifts always land on a walkable, non-hazard, reachable surface
    /// within the active map's playable bounds and never clip into obstacles or lava.
    /// </summary>
    public static class SafeGiftDropResolver
    {
        private const float MaxWalkableSlopeDegrees = 45f;
        private const float RaycastStartHeight = 4.0f;
        private const float RaycastDistance = 14.0f;
        private const float SupportCornerOffset = 0.35f;
        private const float MaxCornerHeightDelta = 0.65f;
        private const float GiftGroundOffset = 0.15f;
        private const float MinGiftSpacing = 0.75f;

        private static readonly float[] SearchRadii = { 1.25f, 2.25f, 3.5f, 5.0f, 7.0f };
        private static readonly string[] BlockedColliderKeywords =
        {
            "lava", "liquid", "water", "outofbounds", "fall_reset", "hazard", "trigger", "kill"
        };

        public static SafeDropResult ResolveSafeDropPosition(
            Vector3 origin,
            MapGameplayMetadata metadata,
            IReadOnlyList<Vector3> occupiedPositions = null,
            int seed = 0)
        {
            // 1. Try radial rings around the drop origin
            float baseAngleOffset = (Mathf.Abs(seed) % 12) * 30f;

            for (int r = 0; r < SearchRadii.Length; r++)
            {
                float radius = SearchRadii[r];
                int angleSteps = r < 2 ? 8 : 12;

                for (int i = 0; i < angleSteps; i++)
                {
                    float angleRad = (baseAngleOffset + i * (360f / angleSteps)) * Mathf.Deg2Rad;
                    Vector3 candidateXZ = new Vector3(
                        origin.x + Mathf.Cos(angleRad) * radius,
                        origin.y,
                        origin.z + Mathf.Sin(angleRad) * radius);

                    if (TryValidateSurface(candidateXZ, metadata, occupiedPositions, out Vector3 safePos, out Vector3 normal))
                    {
                        return new SafeDropResult
                        {
                            UsedFallbackAnchor = false,
                            Position = safePos,
                            SurfaceNormal = normal,
                            ResolvedSource = $"RadialRing(r={radius:F2})"
                        };
                    }
                }
            }

            // 2. Fallback: nearest valid SAFE/CONTESTED gift anchor on the active map
            if (metadata != null)
            {
                metadata.EnsureInitialized();
                Transform bestFallback = null;
                float bestDistSq = float.MaxValue;
                string bestName = "MapFallback";

                foreach (GiftAnchorEntry anchor in metadata.GiftAnchors)
                {
                    if (anchor.Transform == null) continue;
                    if (anchor.Tier == GiftSpawnTier.Special) continue;

                    Vector3 pos = anchor.Transform.position;
                    if (metadata.IsPointInHazard(pos)) continue;

                    float distSq = (pos - origin).sqrMagnitude;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestFallback = anchor.Transform;
                        bestName = anchor.AnchorId;
                    }
                }

                if (bestFallback != null)
                {
                    Vector3 p = bestFallback.position;
                    if (TryRaycastWalkable(p, out RaycastHit hit))
                    {
                        return new SafeDropResult
                        {
                            UsedFallbackAnchor = true,
                            Position = hit.point + Vector3.up * GiftGroundOffset,
                            SurfaceNormal = hit.normal,
                            ResolvedSource = $"FallbackAnchor({bestName})"
                        };
                    }

                    return new SafeDropResult
                    {
                        UsedFallbackAnchor = true,
                        Position = p + Vector3.up * GiftGroundOffset,
                        SurfaceNormal = Vector3.up,
                        ResolvedSource = $"FallbackAnchorDirect({bestName})"
                    };
                }

                // 3. Final fallback: nearest player spawn
                if (metadata.PlayerSpawns != null && metadata.PlayerSpawns.Count > 0)
                {
                    Transform bestSpawn = metadata.PlayerSpawns[0];
                    float spawnDistSq = float.MaxValue;
                    for (int i = 0; i < metadata.PlayerSpawns.Count; i++)
                    {
                        Transform sp = metadata.PlayerSpawns[i];
                        if (sp == null) continue;
                        float d = (sp.position - origin).sqrMagnitude;
                        if (d < spawnDistSq)
                        {
                            spawnDistSq = d;
                            bestSpawn = sp;
                        }
                    }

                    if (bestSpawn != null)
                    {
                        return new SafeDropResult
                        {
                            UsedFallbackAnchor = true,
                            Position = bestSpawn.position + Vector3.up * GiftGroundOffset,
                            SurfaceNormal = Vector3.up,
                            ResolvedSource = $"FallbackSpawn({bestSpawn.name})"
                        };
                    }
                }
            }

            return new SafeDropResult
            {
                UsedFallbackAnchor = true,
                Position = origin + Vector3.up * GiftGroundOffset,
                SurfaceNormal = Vector3.up,
                ResolvedSource = "OriginFallback"
            };
        }

        private static bool TryValidateSurface(
            Vector3 probePosition,
            MapGameplayMetadata metadata,
            IReadOnlyList<Vector3> occupiedPositions,
            out Vector3 resolvedPosition,
            out Vector3 normal)
        {
            resolvedPosition = default;
            normal = Vector3.up;

            if (!TryRaycastWalkable(probePosition, out RaycastHit centerHit))
                return false;

            float slope = Vector3.Angle(centerHit.normal, Vector3.up);
            if (slope > MaxWalkableSlopeDegrees)
                return false;

            if (metadata != null && !metadata.IsPointSafeForDroppedGift(centerHit.point))
                return false;

            // 4-corner support check so gifts do not balance on cliff edges or razor lips
            Vector3[] cornerOffsets =
            {
                new Vector3(SupportCornerOffset, 0f, 0f),
                new Vector3(-SupportCornerOffset, 0f, 0f),
                new Vector3(0f, 0f, SupportCornerOffset),
                new Vector3(0f, 0f, -SupportCornerOffset)
            };

            for (int c = 0; c < cornerOffsets.Length; c++)
            {
                if (!TryRaycastWalkable(centerHit.point + cornerOffsets[c], out RaycastHit cornerHit))
                    return false;

                if (Mathf.Abs(cornerHit.point.y - centerHit.point.y) > MaxCornerHeightDelta)
                    return false;

                if (Vector3.Angle(cornerHit.normal, Vector3.up) > MaxWalkableSlopeDegrees + 5f)
                    return false;
            }

            Vector3 spawnPos = centerHit.point + Vector3.up * GiftGroundOffset;

            // Check overlap against solid environment colliders above the surface
            Vector3 capBottom = centerHit.point + Vector3.up * 0.45f;
            Vector3 capTop = centerHit.point + Vector3.up * 1.15f;
            Collider[] overlaps = Physics.OverlapCapsule(capBottom, capTop, 0.30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider col = overlaps[i];
                if (col == null || col == centerHit.collider) continue;
                if (col.CompareTag("Player")) continue;
                if (col.GetComponentInParent<NetworkScoringGift>() != null) continue;
                return false;
            }

            // Check spacing from existing active gifts
            if (occupiedPositions != null)
            {
                float minDistSq = MinGiftSpacing * MinGiftSpacing;
                for (int i = 0; i < occupiedPositions.Count; i++)
                {
                    if ((occupiedPositions[i] - spawnPos).sqrMagnitude < minDistSq)
                        return false;
                }
            }

            resolvedPosition = spawnPos;
            normal = centerHit.normal;
            return true;
        }

        private static bool TryRaycastWalkable(Vector3 probePosition, out RaycastHit validHit)
        {
            validHit = default;
            Vector3 rayOrigin = new Vector3(probePosition.x, probePosition.y + RaycastStartHeight, probePosition.z);
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, RaycastDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0) return false;

            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (col.CompareTag("Player")) continue;
                if (col.GetComponentInParent<NetworkScoringGift>() != null) continue;

                if (IsBlockedSurfaceName(col.name))
                    return false;

                validHit = hits[i];
                return true;
            }

            return false;
        }

        private static bool IsBlockedSurfaceName(string colliderName)
        {
            if (string.IsNullOrEmpty(colliderName)) return false;
            for (int i = 0; i < BlockedColliderKeywords.Length; i++)
            {
                if (colliderName.IndexOf(BlockedColliderKeywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }
    }
}
