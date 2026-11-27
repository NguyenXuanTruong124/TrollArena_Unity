#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using TrollArena.Shared.Player;

internal static class FireMapDeliveryHotfixBuilder
{
    private const string FireMapPrefabPath = "Assets/_TrollArena/Prefabs/Map/Fire_Map_Final.prefab";
    private const string SantaBasePrefabPath = "Assets/_TrollArena/Prefabs/Map/SantaBase.prefab";
    private const string ChestPrefabPath = "Assets/ithappy/Inferno_World_Free/Prefabs/Decorations/ChestBig_001.prefab";
    private const string GeneratedFolder = "Assets/DeveloperDelivery/FireDepositObjective";
    private const string MaterialPath = GeneratedFolder + "/Fire_Deposit_Objective.mat";
    private const string RingMeshPath = GeneratedFolder + "/Fire_Deposit_Ring.asset";
    private const string ObjectiveName = "Fire_DepositObjective";
    private const string ChestName = "OfferingChest";
    private const string StepPrefabPath = "Assets/ithappy/Inferno_World_Free/Prefabs/Decorations/Pedestal_001.prefab";
    private static readonly Vector3 ObjectivePosition = new Vector3(137.54f, 23.46f, 15.84f);

    // Landing centers along the right edge of the plaza, from the floor to the statue.
    private static readonly Vector3[] StepTops =
    {
        new Vector3(131.40f, 19.00f, 2.29f),
        new Vector3(133.50f, 20.45f, 3.94f),
        new Vector3(135.59f, 21.90f, 5.58f),
    };

    // Absolute target heights make the operation safe to run repeatedly.
    private static readonly IReadOnlyDictionary<string, float> GiftSpawnTargetY =
        new Dictionary<string, float>(StringComparer.Ordinal)
        {
            ["GS_FIRE_ALT_C_01"] = 16.108083f,
            ["GS_FIRE_ALT_C_02"] = 13.065233f,
            ["GS_FIRE_ALT_V_01"] = 15.815421f,
            ["GS_FIRE_CONFLICT_C_01"] = 15.415223f,
            ["GS_FIRE_CONFLICT_C_02"] = 15.415223f,
            ["GS_FIRE_CONFLICT_V_01"] = 18.633188f,
            ["GS_FIRE_RISK_V_01"] = 18.633000f,
            ["GS_FIRE_RISK_V_02"] = 18.633186f,
            ["GS_FIRE_SAFE_C_01"] = 15.815428f,
            ["GS_FIRE_SAFE_C_02"] = 15.415225f,
            ["GS_FIRE_SAFE_C_03"] = 15.415223f,
            ["GS_FIRE_SAFE_C_04"] = 15.815424f,
            ["GS_FIRE_SPECIAL_01"] = 18.570744f,
        };

    [MenuItem("Troll Arena/Fire Map/Apply Delivery Hotfix")]
    private static void ApplyDeliveryHotfix()
    {
        EnsureFolder(GeneratedFolder);
        Material objectiveMaterial = BuildOrUpdateMaterial();
        Mesh ringMesh = BuildOrUpdateRingMesh();

        GameObject root = PrefabUtility.LoadPrefabContents(FireMapPrefabPath);
        try
        {
            RaiseGiftSpawns(root);
            ConfigureDepositObjective(root, objectiveMaterial, ringMesh);
            ConfigureStatueSteps(root);
            PrefabUtility.SaveAsPrefabAsset(root, FireMapPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ValidateSavedPrefab();
        Debug.Log("[FireMapDeliveryHotfix] PASS - offering chest, statue steps and 13 gift spawn heights saved.");
    }

    [MenuItem("Troll Arena/Fire Map/Validate Delivery Hotfix")]
    private static void ValidateDeliveryHotfix()
    {
        ValidateSavedPrefab();
        Debug.Log("[FireMapDeliveryHotfix] VALIDATION PASS");
    }

    private static void ConfigureStatueSteps(GameObject root)
    {
        Transform gameplay = FindDescendant(root.transform, "_GAMEPLAY");
        Transform steps = GetOrCreateChild(gameplay, "Statue_JumpSteps");
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(StepPrefabPath);
        Bounds rockBounds = source.GetComponent<MeshFilter>().sharedMesh.bounds;
        Quaternion rotation = Quaternion.Euler(0f, -128f, 0f);

        for (int index = 0; index < StepTops.Length; index++)
        {
            string name = $"Statue_JumpStep_{index + 1:00}";
            Transform step = FindDirectChild(steps, name);
            if (step == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, steps);
                instance.name = name;
                step = instance.transform;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            }

            Vector3 top = StepTops[index];
            // Sink the bases into the stone floor. Keep the source mesh collider on each rock.
            Vector3 scale = new Vector3(2.55f / rockBounds.size.x,
                (top.y - 17.25f) / rockBounds.size.y, 2.35f / rockBounds.size.z);
            Vector3 topOffset = new Vector3(rockBounds.center.x, rockBounds.max.y, rockBounds.center.z);
            step.localRotation = rotation;
            step.localScale = scale;
            step.localPosition = top - rotation * Vector3.Scale(topOffset, scale);

            BoxCollider boxCol = step.GetComponent<BoxCollider>();
            if (boxCol == null)
            {
                boxCol = step.gameObject.AddComponent<BoxCollider>();
            }
            boxCol.enabled = true;
            boxCol.isTrigger = false;
            boxCol.center = rockBounds.center;
            boxCol.size = rockBounds.size;

            PrefabUtility.RecordPrefabInstancePropertyModifications(step);
            PrefabUtility.RecordPrefabInstancePropertyModifications(boxCol);
        }
    }

    [MenuItem("Troll Arena/Fire Map/Test Statue Jumps")]
    private static void TestStatueJumps()
    {
        GameObject map = GameObject.Find("Fire_Map_Final");
        if (map == null || EditorApplication.isPlaying)
            throw new InvalidOperationException("Open the Fire map in Edit Mode to test the statue jumps.");

        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_TrollArena/Prefabs/Network/NetworkPlayer.prefab");
        var probe = new GameObject("StatueJumpProbe") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var controller = probe.AddComponent<CharacterController>();
            var movement = probe.AddComponent<PlayerMovementSimulation>();
            EditorUtility.CopySerialized(player.GetComponent<CharacterController>(), controller);
            EditorUtility.CopySerialized(player.GetComponent<PlayerMovementSimulation>(), movement);
            typeof(PlayerMovementSimulation).GetMethod("Awake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(movement, null);
            probe.transform.position = new Vector3(129.30f, 19.15f, 0.64f);
            Physics.SyncTransforms();

            const float tick = MovementConstants.TickDeltaTime;
            for (int frame = 0; frame < 45; frame++)
                movement.Simulate(Vector2.zero, tick);

            if (!movement.IsGrounded)
                throw new InvalidOperationException("[Statue jumps] The plaza starting point is not grounded.");

            Vector3 FeetPosition() => probe.transform.position - Vector3.up * (controller.height / 2f);
            Vector3 plaza = FeetPosition();

            void MoveTo(Vector3 target, int frames, bool jump = false)
            {
                for (int frame = 0; frame < frames; frame++)
                {
                    Vector3 delta = target - probe.transform.position;
                    Vector2 direction = new Vector2(delta.x, delta.z) / (5f * tick);
                    movement.Simulate(Vector2.ClampMagnitude(direction, 1f), tick, 1f, jump && frame == 0);
                }
            }

            var landings = StepTops.Concat(new[] { new Vector3(138.12f, 23.35f, 7.56f) }).ToArray();
            foreach (Vector3 landing in landings)
            {
                MoveTo(landing, 90, jump: true);
                Vector3 feet = FeetPosition();
                if (!movement.IsGrounded || Mathf.Abs(feet.y - landing.y) > 0.25f ||
                    Vector2.Distance(new Vector2(feet.x, feet.z), new Vector2(landing.x, landing.z)) > 0.45f)
                    throw new InvalidOperationException($"[Statue jumps] Missed {landing:F2}, feet={feet:F2}");
                Debug.Log($"[Statue jumps] Landed at {feet:F2}");
            }

            Transform zone = FindDescendant(map.transform, ObjectiveName).Find("DepositZone");
            Vector3 destination = zone.position;
            if (Vector3.Distance(destination, ObjectivePosition) > 0.05f)
                throw new InvalidOperationException($"[Statue jumps] Scene deposit override: {destination:F3}");
            Vector3[] walkPoints =
            {
                new Vector3(138.85f, 23.35f, 8.20f),
                new Vector3(135.3f, 23.35f, 13.9f),
                destination,
            };
            foreach (Vector3 waypoint in walkPoints)
                MoveTo(waypoint, 140);
            if (!movement.IsGrounded || !zone.GetComponent<BoxCollider>().bounds.Contains(probe.transform.position))
                throw new InvalidOperationException($"[Statue jumps] Could not walk into the deposit zone: {probe.transform.position:F2}");
            Debug.Log($"[Statue jumps] PASS - reached deposit from the plaza at {probe.transform.position:F2}.");

            foreach (Vector3 waypoint in walkPoints.Take(2).Reverse().Concat(landings.Reverse()).Append(plaza))
                MoveTo(waypoint, 140);
            Vector3 returnFeet = FeetPosition();
            if (!movement.IsGrounded || Vector3.Distance(returnFeet, plaza) > 0.4f)
                throw new InvalidOperationException($"[Statue jumps] Could not descend to the plaza: {returnFeet:F2}");
            Debug.Log($"[Statue jumps] PASS - walked down to the plaza at {returnFeet:F2}.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(probe);
        }
    }

    private static void RaiseGiftSpawns(GameObject root)
    {
        Dictionary<string, Transform> transforms = root.GetComponentsInChildren<Transform>(true)
            .Where(item => GiftSpawnTargetY.ContainsKey(item.name))
            .ToDictionary(item => item.name, item => item, StringComparer.Ordinal);

        foreach (KeyValuePair<string, float> target in GiftSpawnTargetY)
        {
            if (!transforms.TryGetValue(target.Key, out Transform spawn))
            {
                throw new InvalidOperationException($"Missing required Fire gift spawn: {target.Key}");
            }

            Vector3 position = spawn.localPosition;
            position.y = target.Value;
            spawn.localPosition = position;
        }
    }

    private static void ConfigureDepositObjective(GameObject root, Material material, Mesh ringMesh)
    {
        Transform gameplay = FindDescendant(root.transform, "_GAMEPLAY") ?? root.transform;
        Transform objectiveTransform = FindDirectChild(gameplay, ObjectiveName);
        GameObject objective;

        if (objectiveTransform == null)
        {
            GameObject santaBase = AssetDatabase.LoadAssetAtPath<GameObject>(SantaBasePrefabPath);
            if (santaBase == null)
            {
                throw new InvalidOperationException($"Missing deposit prefab: {SantaBasePrefabPath}");
            }

            objective = (GameObject)PrefabUtility.InstantiatePrefab(santaBase, root.scene);
            PrefabUtility.UnpackPrefabInstance(
                objective,
                PrefabUnpackMode.Completely,
                InteractionMode.AutomatedAction);
            objective.name = ObjectiveName;
            objective.transform.SetParent(gameplay, false);
        }
        else
        {
            objective = objectiveTransform.gameObject;
        }

        objective.SetActive(true);
        objective.transform.localPosition = ObjectivePosition;
        objective.transform.localRotation = Quaternion.identity;
        objective.transform.localScale = Vector3.one;

        Transform legacyModel = FindDescendant(objective.transform, "Model");
        if (legacyModel != null)
        {
            legacyModel.gameObject.SetActive(false);
        }

        Transform depositZone = FindDescendant(objective.transform, "DepositZone");
        if (depositZone == null)
        {
            throw new InvalidOperationException("SantaBase is missing DepositZone.");
        }

        depositZone.gameObject.SetActive(true);
        depositZone.localPosition = Vector3.zero;
        depositZone.localRotation = Quaternion.identity;
        depositZone.localScale = Vector3.one;
        BoxCollider trigger = depositZone.GetComponent<BoxCollider>();
        if (trigger == null)
        {
            trigger = depositZone.gameObject.AddComponent<BoxCollider>();
        }

        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.5f, 0f);
        trigger.size = new Vector3(6f, 3f, 6f);

        Transform visuals = GetOrCreateChild(objective.transform, "Visuals");
        visuals.localPosition = Vector3.zero;
        visuals.localRotation = Quaternion.identity;
        visuals.localScale = Vector3.one;

        ConfigureMeshVisual(
            GetOrCreateChild(visuals, "DeliveryRing"),
            ringMesh,
            material,
            new Vector3(0f, 0.22f, 0f),
            Quaternion.identity,
            Vector3.one);

        foreach (string obsoleteMarker in new[] { "BeaconPillar", "BeaconTop", "ObjectiveLight" })
        {
            Transform marker = FindDirectChild(visuals, obsoleteMarker);
            if (marker != null)
            {
                UnityEngine.Object.DestroyImmediate(marker.gameObject);
            }
        }

        Transform chest = FindDirectChild(visuals, ChestName);
        if (chest == null)
        {
            GameObject chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChestPrefabPath);
            if (chestPrefab == null)
            {
                throw new InvalidOperationException($"Missing offering chest prefab: {ChestPrefabPath}");
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab, visuals);
            instance.name = ChestName;
            chest = instance.transform;
        }

        chest.localPosition = new Vector3(0f, 0f, 0.9f);
        chest.localRotation = Quaternion.Euler(0f, -128f, 0f);
        chest.localScale = 1.35f * Vector3.one;

        // Open the offering chest so its silhouette differs from the closed special-gift chest.
        Transform lid = chest.Find("Lid_002");
        if (lid == null)
        {
            throw new InvalidOperationException("The Inferno offering chest is missing its lid.");
        }

        lid.localRotation = Quaternion.Euler(-48f, 0f, 0f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(lid);

        foreach (Collider collider in chest.GetComponentsInChildren<Collider>(true))
        {
            if (collider.enabled)
            {
                collider.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
            }
        }

        PrefabUtility.RecordPrefabInstancePropertyModifications(chest);
        PrefabUtility.RecordPrefabInstancePropertyModifications(chest.gameObject);
    }

    private static void ConfigureMeshVisual(
        Transform target,
        Mesh mesh,
        Material material,
        Vector3 localPosition,
        Quaternion localRotation,
        Vector3 localScale)
    {
        target.localPosition = localPosition;
        target.localRotation = localRotation;
        target.localScale = localScale;

        MeshFilter filter = target.GetComponent<MeshFilter>();
        if (filter == null)
        {
            filter = target.gameObject.AddComponent<MeshFilter>();
        }

        MeshRenderer renderer = target.GetComponent<MeshRenderer>();
        if (renderer == null)
        {
            renderer = target.gameObject.AddComponent<MeshRenderer>();
        }

        filter.sharedMesh = mesh;
        renderer.sharedMaterial = material;
        renderer.enabled = true;

        foreach (Collider collider in target.GetComponents<Collider>())
        {
            UnityEngine.Object.DestroyImmediate(collider);
        }
    }

    private static Material BuildOrUpdateMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null)
            {
                throw new InvalidOperationException("No compatible shader found for the deposit objective.");
            }

            material = new Material(shader) { name = "Fire_Deposit_Objective" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        Color baseColor = new Color(0.32f, 0.88f, 1f, 1f);
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", baseColor);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", baseColor);
        }

        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", baseColor * 1.6f);
        }

        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh BuildOrUpdateRingMesh()
    {
        Mesh generated = CreateTorusMesh(2.4f, 0.12f, 64, 12);
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(RingMeshPath);
        if (existing == null)
        {
            generated.name = "Fire_Deposit_Ring";
            AssetDatabase.CreateAsset(generated, RingMeshPath);
            return generated;
        }

        EditorUtility.CopySerialized(generated, existing);
        existing.name = "Fire_Deposit_Ring";
        UnityEngine.Object.DestroyImmediate(generated);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static Mesh CreateTorusMesh(float majorRadius, float minorRadius, int majorSegments, int minorSegments)
    {
        Vector3[] vertices = new Vector3[majorSegments * minorSegments];
        Vector3[] normals = new Vector3[vertices.Length];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[majorSegments * minorSegments * 6];

        for (int major = 0; major < majorSegments; major++)
        {
            float majorAngle = major * Mathf.PI * 2f / majorSegments;
            Vector3 outward = new Vector3(Mathf.Cos(majorAngle), 0f, Mathf.Sin(majorAngle));
            Vector3 center = outward * majorRadius;

            for (int minor = 0; minor < minorSegments; minor++)
            {
                float minorAngle = minor * Mathf.PI * 2f / minorSegments;
                int index = major * minorSegments + minor;
                Vector3 normal = outward * Mathf.Cos(minorAngle) + Vector3.up * Mathf.Sin(minorAngle);
                vertices[index] = center + normal * minorRadius;
                normals[index] = normal.normalized;
                uvs[index] = new Vector2((float)major / majorSegments, (float)minor / minorSegments);
            }
        }

        int triangleIndex = 0;
        for (int major = 0; major < majorSegments; major++)
        {
            int nextMajor = (major + 1) % majorSegments;
            for (int minor = 0; minor < minorSegments; minor++)
            {
                int nextMinor = (minor + 1) % minorSegments;
                int a = major * minorSegments + minor;
                int b = nextMajor * minorSegments + minor;
                int c = nextMajor * minorSegments + nextMinor;
                int d = major * minorSegments + nextMinor;

                triangles[triangleIndex++] = a;
                triangles[triangleIndex++] = b;
                triangles[triangleIndex++] = c;
                triangles[triangleIndex++] = a;
                triangles[triangleIndex++] = c;
                triangles[triangleIndex++] = d;
            }
        }

        Mesh mesh = new Mesh
        {
            name = "Fire_Deposit_Ring",
            vertices = vertices,
            normals = normals,
            uv = uvs,
            triangles = triangles,
        };
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void ValidateSavedPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(FireMapPrefabPath);
        try
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            Transform[] fireGiftSpawns = transforms
                .Where(item => item.name.StartsWith("GS_FIRE_", StringComparison.Ordinal))
                .ToArray();

            if (fireGiftSpawns.Length != GiftSpawnTargetY.Count)
            {
                throw new InvalidOperationException(
                    $"Expected {GiftSpawnTargetY.Count} Fire gift spawns, found {fireGiftSpawns.Length}.");
            }

            foreach (KeyValuePair<string, float> target in GiftSpawnTargetY)
            {
                Transform spawn = fireGiftSpawns.SingleOrDefault(item => item.name == target.Key);
                if (spawn == null || Mathf.Abs(spawn.localPosition.y - target.Value) > 0.0005f)
                {
                    throw new InvalidOperationException($"Incorrect final height for {target.Key}.");
                }
            }

            Transform[] objectives = transforms.Where(item => item.name == ObjectiveName).ToArray();
            if (objectives.Length != 1)
            {
                throw new InvalidOperationException($"Expected one {ObjectiveName}, found {objectives.Length}.");
            }

            Transform objective = objectives[0];
            Transform depositZone = FindDescendant(objective, "DepositZone");
            BoxCollider trigger = depositZone != null ? depositZone.GetComponent<BoxCollider>() : null;
            bool hasDepositLogic = depositZone != null && depositZone.GetComponents<Component>()
                .Any(component => component != null && component.GetType().Name == "ClientDepositTrigger");
            if (trigger == null || !trigger.isTrigger || !hasDepositLogic)
            {
                throw new InvalidOperationException("Fire deposit trigger is incomplete.");
            }

            Transform visuals = FindDirectChild(objective, "Visuals");
            Transform chest = visuals != null ? FindDirectChild(visuals, ChestName) : null;
            Transform ring = visuals != null ? FindDirectChild(visuals, "DeliveryRing") : null;
            if (objective.localPosition != ObjectivePosition || chest == null || ring == null ||
                !chest.GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.enabled) ||
                !ring.TryGetComponent(out MeshRenderer ringRenderer) || !ringRenderer.enabled)
            {
                throw new InvalidOperationException("Fire deposit visual marker is incomplete.");
            }

            if (visuals.GetComponentsInChildren<Collider>(true).Any(collider => collider.enabled))
            {
                throw new InvalidOperationException("Fire deposit visuals must not add collision geometry.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Transform GetOrCreateChild(Transform parent, string name)
    {
        Transform child = FindDirectChild(parent, name);
        if (child != null)
        {
            return child;
        }

        GameObject created = new GameObject(name);
        created.transform.SetParent(parent, false);
        return created.transform;
    }

    private static Transform FindDirectChild(Transform parent, string name)
    {
        for (int index = 0; index < parent.childCount; index++)
        {
            Transform child = parent.GetChild(index);
            if (child.name == name)
            {
                return child;
            }
        }

        return null;
    }

    private static Transform FindDescendant(Transform parent, string name)
    {
        return parent.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(item => item.name == name);
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int index = 1; index < parts.Length; index++)
        {
            string next = current + "/" + parts[index];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[index]);
            }

            current = next;
        }
    }
}
#endif
