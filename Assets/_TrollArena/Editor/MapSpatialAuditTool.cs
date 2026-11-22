#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrollArena.Editor.MapAudit
{
    public static class MapSpatialAuditTool
    {
        const string WinterScene = "Assets/Scenes/Map_Winter_VNext_Pass2C_FinalHandoff_2026_11_21.unity";
        const string FireScene = "Assets/TrollArena/Maps/Fire/Scenes/Map_Fire_V01_GiftSpawns_FinalHandoff_2026_11_21.unity";

        // Real NetworkPlayer.prefab CharacterController constraints
        const float PlayerRadius = 0.5f;
        const float PlayerHeight = 2.0f;
        const float MaxWalkableSlope = 45.0f;
        const float StepOffset = 0.3f;

        public static void RunSpatialAudit()
        {
            string outDir = @"C:\Users\cphuc\.gemini\antigravity\brain\d09d9b63-3997-4fb3-bea3-b9272feb447d\scratch\SpatialAudit";
            Directory.CreateDirectory(outDir);

            var sb = new StringBuilder();
            sb.AppendLine("=== TROLL ARENA SPATIAL & PLAYABLE REGION AUDIT ===");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "CharacterController: radius={0}, height={1}, slopeLimit={2}, stepOffset={3}",
                PlayerRadius, PlayerHeight, MaxWalkableSlope, StepOffset));

            AuditWinter(sb);
            AuditFire(sb);

            string reportPath = Path.Combine(outDir, "spatial_audit_report.txt");
            File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(false));
            Debug.Log("MapSpatialAuditTool completed: " + reportPath);
        }

        static void AuditWinter(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("================ WINTER MAP AUDIT ================");
            Scene scene = EditorSceneManager.OpenScene(WinterScene, OpenSceneMode.Single);
            Physics.SyncTransforms();

            Transform[] all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();

            sb.AppendLine("-- Potential Player Spawns / Delivery / Triggers --");
            foreach (Transform t in all)
            {
                string n = t.name;
                if (n.IndexOf("Spawn", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Delivery", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Deposit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Fall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("OutOfBounds", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Trigger", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (n.StartsWith("GS_", StringComparison.Ordinal)) continue;
                    Collider col = t.GetComponent<Collider>();
                    bool hasFall = t.GetComponent<TrollArena.Shared.Player.FallRespawnZone>() != null;
                    Vector3 p = t.position;
                    string colInfo = col != null ? string.Format("Col={0}(trig={1},en={2},bounds={3})", col.GetType().Name, col.isTrigger, col.enabled, col.bounds.size) : "NoCol";
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "  {0} | active={1} | pos=({2:F2},{3:F2},{4:F2}) | {5} | FallZone={6}",
                        HierarchyPath(t), t.gameObject.activeInHierarchy, p.x, p.y, p.z, colInfo, hasFall));
                }
            }

            sb.AppendLine("-- Winter Gift Anchors Physics Audit --");
            AuditGiftAnchors(scene, sb, false);

            sb.AppendLine("-- Winter World Bounds (Active Colliders) --");
            ReportColliderBounds(scene, sb);
        }

        static void AuditFire(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("================ FIRE MAP AUDIT ================");
            Scene scene = EditorSceneManager.OpenScene(FireScene, OpenSceneMode.Single);
            Physics.SyncTransforms();

            Transform[] all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();

            sb.AppendLine("-- Fire Key Landmarks (Star Platform, Lava, Chest, Statues) --");
            foreach (Transform t in all)
            {
                string n = t.name;
                if (n.IndexOf("Lava", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("PlatformStar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("ChestBig", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Statue", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Spawn", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (n.StartsWith("GS_", StringComparison.Ordinal)) continue;
                    Collider col = t.GetComponent<Collider>();
                    Vector3 p = t.position;
                    string b = col != null ? string.Format("boundsCenter=({0:F2},{1:F2},{2:F2}),size=({3:F2},{4:F2},{5:F2})",
                        col.bounds.center.x, col.bounds.center.y, col.bounds.center.z,
                        col.bounds.size.x, col.bounds.size.y, col.bounds.size.z) : "NoCol";
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "  {0} | active={1} | pos=({2:F2},{3:F2},{4:F2}) | {5}",
                        HierarchyPath(t), t.gameObject.activeInHierarchy, p.x, p.y, p.z, b));
                }
            }

            sb.AppendLine("-- Fire Gift Anchors Physics Audit --");
            AuditGiftAnchors(scene, sb, true);

            sb.AppendLine("-- Fire World Bounds (Active Colliders) --");
            ReportColliderBounds(scene, sb);

            // Sample walkable non-lava grid across Fire map to identify ideal 4 balanced player spawn locations!
            sb.AppendLine("-- Fire Candidate Player Spawn Zones (Wide flat non-lava shelves, 4-corner + capsule clear) --");
            var candidates = new List<string>();
            for (float x = 75f; x <= 170f; x += 4f)
            {
                for (float z = -55f; z <= 55f; z += 4f)
                {
                    if (Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out RaycastHit hit, 100f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider.name.IndexOf("Lava", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                        if (hit.point.y < 10f || hit.point.y > 26f) continue;
                        float slope = Vector3.Angle(hit.normal, Vector3.up);
                        if (slope > 18f) continue;
                        if (!Has4CornerSupport(hit.point, 0.75f, 0.3f, true)) continue;
                        if (!HasCapsuleClearance(hit.point + Vector3.up * 0.08f, hit.collider)) continue;
                        float distToCenter = Vector2.Distance(new Vector2(x, z), new Vector2(129f, 9f));
                        if (distToCenter >= 26f && distToCenter <= 56f)
                        {
                            candidates.Add(string.Format(CultureInfo.InvariantCulture,
                                "  CAND: ({0:F2}, {1:F3}, {2:F2}) | distCenter={3:F1}m | slope={4:F1}deg | surf={5}",
                                hit.point.x, hit.point.y, hit.point.z, distToCenter, slope, hit.collider.name));
                        }
                    }
                }
            }
            sb.AppendLine("Total valid spawn candidates found: " + candidates.Count);
            // Output distributed candidates (by quadrant relative to center (129, 9))
            foreach (string c in candidates.Where((v, idx) => idx % Math.Max(1, candidates.Count / 36) == 0))
            {
                sb.AppendLine(c);
            }
        }

        static void AuditGiftAnchors(Scene scene, StringBuilder sb, bool rejectLava)
        {
            Transform[] anchors = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(false))
                .Where(t => t.name.StartsWith("GS_", StringComparison.Ordinal) && t.gameObject.activeInHierarchy)
                .OrderBy(t => t.name, StringComparer.Ordinal).ToArray();

            foreach (Transform a in anchors)
            {
                Vector3 p = a.position;
                bool hitOk = Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore);
                float slope = hitOk ? Vector3.Angle(hit.normal, Vector3.up) : 999f;
                float heightAbove = hitOk ? (p.y - hit.point.y) : 999f;
                bool onLava = hitOk && hit.collider.name.IndexOf("Lava", StringComparison.OrdinalIgnoreCase) >= 0;
                bool support = hitOk && Has4CornerSupport(hit.point, 0.45f, 0.4f, rejectLava);
                bool clear = hitOk && HasCapsuleClearance(p + Vector3.up * 0.05f, hit.collider);
                string surfName = hitOk ? hit.collider.name : "NONE";

                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  {0} | pos=({1:F3},{2:F3},{3:F3}) | hit={4}({5}) | dy={6:F3} | slope={7:F1} | 4c={8} | clear={9} | lava={10}",
                    a.name, p.x, p.y, p.z, hitOk, surfName, heightAbove, slope, support, clear, onLava));
            }
        }

        static void ReportColliderBounds(Scene scene, StringBuilder sb)
        {
            Collider[] cols = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Collider>(true))
                .Where(c => c.gameObject.activeInHierarchy && c.enabled && !c.isTrigger).ToArray();
            if (cols.Length == 0) return;
            Bounds total = cols[0].bounds;
            for (int i = 1; i < cols.Length; i++) total.Encapsulate(cols[i].bounds);
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  Non-trigger colliders={0} | min=({1:F1},{2:F1},{3:F1}) | max=({4:F1},{5:F1},{6:F1})",
                cols.Length, total.min.x, total.min.y, total.min.z, total.max.x, total.max.y, total.max.z));
        }

        static bool Has4CornerSupport(Vector3 ground, float r, float maxDy, bool rejectLava)
        {
            Vector3[] offsets =
            {
                new Vector3(-r, 0f, -r), new Vector3(-r, 0f, r),
                new Vector3(r, 0f, -r), new Vector3(r, 0f, r)
            };
            foreach (Vector3 o in offsets)
            {
                if (!Physics.Raycast(ground + o + Vector3.up * 1.5f, Vector3.down, out RaycastHit h, 3.5f, ~0, QueryTriggerInteraction.Ignore))
                    return false;
                if (rejectLava && h.collider.name.IndexOf("Lava", StringComparison.OrdinalIgnoreCase) >= 0)
                    return false;
                if (Mathf.Abs(h.point.y - ground.y) > maxDy)
                    return false;
            }
            return true;
        }

        static bool HasCapsuleClearance(Vector3 basePos, Collider ground)
        {
            Vector3 p0 = basePos + Vector3.up * (PlayerRadius + 0.1f);
            Vector3 p1 = basePos + Vector3.up * (PlayerHeight - PlayerRadius);
            return !Physics.OverlapCapsule(p0, p1, PlayerRadius * 0.9f, ~0, QueryTriggerInteraction.Ignore)
                .Any(c => c != ground && c.enabled && c.gameObject.activeInHierarchy);
        }

        static string HierarchyPath(Transform t)
        {
            var parts = new List<string>();
            while (t != null) { parts.Add(t.name); t = t.parent; }
            parts.Reverse();
            return string.Join("/", parts.ToArray());
        }
    }
}
#endif
