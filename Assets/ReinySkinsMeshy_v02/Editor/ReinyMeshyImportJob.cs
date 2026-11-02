using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

namespace TrollArena.Cosmetics.ReinyV1.Editor
{
    public static class ReinyMeshyImportJob
    {
        const string Root = "Assets/ReinySkinsMeshy_v02";
        const string SourcePrefab = "Assets/ReinyLocomotion/Prefabs/Reiny_Locomotion.prefab";
        const string SourceMaterial = "Assets/ReinyLocomotion/Materials/Reiny_Textured.mat";
        static readonly string[] Names = { "Santa", "Ice", "Forest" };
        [Serializable] public sealed class SkinResult
        { public string id, material, prefab, definition, thumbnail, shader; public int width, height, slots; public bool variant, sharedMeshUnchanged, animatorUnchanged, switchPassed; }
        [Serializable] public sealed class ImportResult
        { public bool ok; public string unityVersion, project, graphicsDevice, colorSpace, renderPipeline, previewScene, package, error; public SkinResult[] skins; public string[] sourceHashes; }

        static string Output => Environment.GetEnvironmentVariable("REINY_SKIN_JOB_OUTPUT");
        static string Hash(string path)
        { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
        static string[] SourcePaths => new[] { SourcePrefab, SourceMaterial,
            "Assets/ReinyLocomotion/Models/Reiny_Locomotion/Reiny_Locomotion.fbx",
            "Assets/ReinyLocomotion/Models/Reiny_Locomotion/Textures/texture_0.png" };
        static string[] Hashes() => SourcePaths.SelectMany(p => new[] { p + ":" + Hash(p), p + ".meta:" + Hash(p + ".meta") }).ToArray();
        static T Load<T>(string path) where T : Object
        { var value = AssetDatabase.LoadAssetAtPath<T>(path); if (value == null) throw new InvalidOperationException("Missing " + path); return value; }
        static T GetOrCreate<T>(string path) where T : ScriptableObject
        { var value = AssetDatabase.LoadAssetAtPath<T>(path); if (value == null) { value = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(value, path); } return value; }

        public static void Run()
        {
            if (string.IsNullOrWhiteSpace(Output)) throw new InvalidOperationException("Missing REINY_SKIN_JOB_OUTPUT");
            Directory.CreateDirectory(Output);
            var result = new ImportResult { unityVersion = Application.unityVersion, project = Application.dataPath,
                graphicsDevice = SystemInfo.graphicsDeviceName, colorSpace = PlayerSettings.colorSpace.ToString(),
                renderPipeline = GraphicsSettings.defaultRenderPipeline == null ? "Built-in" : GraphicsSettings.defaultRenderPipeline.name };
            try
            {
                var before = Hashes();
                var basePrefab = Load<GameObject>(SourcePrefab); var baseMaterial = Load<Material>(SourceMaterial);
                if (baseMaterial.shader == null || baseMaterial.shader.name == "Hidden/InternalErrorShader") throw new Exception("Source shader invalid");
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Directory.CreateDirectory(Root + "/Catalog"); Directory.CreateDirectory(Root + "/Preview");
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                var definitions = new List<ReinySkinDefinition>(); var rows = new List<SkinResult>();
                foreach (var name in Names)
                {
                    string dir = Root + "/" + name;
                    string texturePath = dir + "/Reiny_" + name + "_BaseColor_v02.png";
                    var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
                    if (importer == null) throw new Exception("Missing texture importer " + texturePath);
                    importer.textureType = TextureImporterType.Default; importer.sRGBTexture = true;
                    importer.mipmapEnabled = true; importer.maxTextureSize = 4096; importer.isReadable = false;
                    importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Trilinear;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ; importer.alphaSource = TextureImporterAlphaSource.None;
                    importer.SaveAndReimport(); var texture = Load<Texture2D>(texturePath);
                    if (texture.width != 4096 || texture.height != 4096) throw new Exception("Texture size changed");
                    string materialPath = dir + "/MAT_Reiny_" + name + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (mat == null) { mat = new Material(baseMaterial); AssetDatabase.CreateAsset(mat, materialPath); }
                    mat.name = "MAT_Reiny_" + name; mat.SetTexture("_BaseMap", texture); mat.SetTexture("_MainTex", texture);
                    mat.SetColor("_BaseColor", Color.white); mat.SetColor("_Color", Color.white);
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", name == "Ice" ? .28f : .16f);
                    string normalPath = dir + "/Reiny_" + name + "_Normal_v02.png";
                    var normalImporter = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                    normalImporter.textureType = TextureImporterType.NormalMap; normalImporter.sRGBTexture = false;
                    normalImporter.mipmapEnabled = true; normalImporter.maxTextureSize = 4096; normalImporter.SaveAndReimport();
                    mat.SetTexture("_BumpMap", Load<Texture2D>(normalPath)); mat.SetFloat("_BumpScale", name == "Ice" ? .45f : .3f); mat.EnableKeyword("_NORMALMAP");
                    string packedPath = dir + "/Reiny_" + name + "_MetallicSmoothness_v02.png";
                    var packedImporter = (TextureImporter)AssetImporter.GetAtPath(packedPath);
                    packedImporter.sRGBTexture = false; packedImporter.mipmapEnabled = true; packedImporter.maxTextureSize = 4096;
                    packedImporter.alphaSource = TextureImporterAlphaSource.FromInput; packedImporter.SaveAndReimport();
                    mat.SetTexture("_MetallicGlossMap", Load<Texture2D>(packedPath)); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetFloat("_Smoothness", name == "Ice" ? .65f : .35f);
                    EditorUtility.SetDirty(mat);
                    string id = "reiny_" + name.ToLowerInvariant();
                    string definitionPath = dir + "/Skin_Reiny_" + name + ".asset";
                    var definition = GetOrCreate<ReinySkinDefinition>(definitionPath);
                    definition.Configure(id, name + " Reiny", mat, null, null); EditorUtility.SetDirty(definition);
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab); instance.name = "Reiny_" + name;
                    var slots = FindSlots(instance, baseMaterial); if (slots.Length == 0) throw new Exception("No original material slots found");
                    var applier = instance.AddComponent<ReinySkinApplier>(); applier.Configure(definition, slots);
                    if (!applier.Apply(definition)) throw new Exception("Apply failed " + id);
                    foreach (var slot in slots) PrefabUtility.RecordPrefabInstancePropertyModifications(slot.renderer);
                    string prefabPath = dir + "/PF_Reiny_" + name + ".prefab";
                    var prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath, out var saved);
                    if (!saved || prefab == null) throw new Exception("Prefab save failed");
                    var baseMeshes = basePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.sharedMesh).ToArray();
                    var newMeshes = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.sharedMesh).ToArray();
                    var baseAnimator = basePrefab.GetComponentInChildren<Animator>(true); var skinAnimator = prefab.GetComponentInChildren<Animator>(true);
                    bool sameAnimator = baseAnimator == null ? skinAnimator == null : skinAnimator != null && baseAnimator.avatar == skinAnimator.avatar && baseAnimator.runtimeAnimatorController == skinAnimator.runtimeAnimatorController;
                    if (!baseMeshes.SequenceEqual(newMeshes) || !sameAnimator) throw new Exception("Mesh/animator changed");
                    Object.DestroyImmediate(instance);
                    var row = new SkinResult { id = id, material = materialPath, prefab = prefabPath, definition = definitionPath,
                        width = texture.width, height = texture.height, slots = slots.Length, shader = mat.shader.name,
                        variant = PrefabUtility.GetPrefabAssetType(prefab) == PrefabAssetType.Variant,
                        sharedMeshUnchanged = true, animatorUnchanged = sameAnimator };
                    row.thumbnail = dir + "/Thumbnail_Reiny_" + name + ".png";
                    RenderIcon(prefab, Path.GetFullPath(row.thumbnail), Vector3.forward);
                    string checks = Path.Combine(Output, "UnityPreviews"); Directory.CreateDirectory(checks);
                    File.Copy(Path.GetFullPath(row.thumbnail), Path.Combine(checks, name + "_front.png"), true);
                    RenderIcon(prefab, Path.Combine(checks, name + "_back.png"), Vector3.back);
                    RenderIcon(prefab, Path.Combine(checks, name + "_threequarter.png"), new Vector3(.7f, 0, 1));
                    AssetDatabase.ImportAsset(row.thumbnail, ImportAssetOptions.ForceSynchronousImport);
                    var iconImporter = (TextureImporter)AssetImporter.GetAtPath(row.thumbnail);
                    iconImporter.textureType = TextureImporterType.Sprite; iconImporter.spriteImportMode = SpriteImportMode.Single;
                    iconImporter.mipmapEnabled = false; iconImporter.maxTextureSize = 1024; iconImporter.SaveAndReimport();
                    definition.Configure(id, name + " Reiny", mat, Load<Sprite>(row.thumbnail), prefab); EditorUtility.SetDirty(definition);
                    definitions.Add(definition); rows.Add(row);
                }
                var catalog = GetOrCreate<ReinySkinCatalog>(Root + "/Catalog/ReinySkinCatalog.asset");
                catalog.Configure(definitions.ToArray()); EditorUtility.SetDirty(catalog);
                // Round trip skin switching on fresh instances; no ownership/commerce changes.
                foreach (var row in rows)
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(row.prefab));
                    var applier = instance.GetComponent<ReinySkinApplier>();
                    foreach (var definition in definitions)
                    {
                        if (!applier.Apply(definition)) throw new Exception("Switch failed");
                        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                            if (renderer.sharedMaterials.Any(m => m == baseMaterial)) throw new Exception("Unchanged original slot after switch");
                        if (applier.CurrentSkin != definition) throw new Exception("Wrong selected skin");
                    }
                    row.switchPassed = true; Object.DestroyImmediate(instance);
                }
                result.previewScene = CreateGallery(rows);
                AssetDatabase.SaveAssets(); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                if (!before.SequenceEqual(Hashes())) throw new Exception("Source assets changed");
                result.sourceHashes = before; result.skins = rows.ToArray();
                result.package = Path.Combine(Output, "Reiny_Meshy_Reference_Skins_v02.unitypackage");
                ExportAssetsOnly(result.package);
                result.ok = true;
                File.WriteAllText(Path.Combine(Output, "unity_import_result.json"), JsonUtility.ToJson(result, true));
                Debug.Log("AGENT_RESULT " + JsonUtility.ToJson(result));
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                result.error = e.ToString(); result.ok = false;
                File.WriteAllText(Path.Combine(Output, "unity_import_result.json"), JsonUtility.ToJson(result, true));
                Debug.LogError("AGENT_RESULT " + JsonUtility.ToJson(result)); EditorApplication.Exit(1);
            }
        }

        static void ExportAssetsOnly(string packagePath)
        {
            var owned = AssetDatabase.FindAssets("", new[] { Root }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var assets = AssetDatabase.GetDependencies(owned, true).Concat(new[] { "Assets/ReinySkinsPack_v01/Runtime/TrollArena.ReinySkins.V1.asmdef" })
                .Where(p => p.StartsWith("Assets/", StringComparison.Ordinal) && !AssetDatabase.IsValidFolder(p)).Distinct().OrderBy(p => p).ToArray();
            if (!assets.Any(p => p.EndsWith("PF_Reiny_Santa.prefab", StringComparison.Ordinal))) throw new Exception("Incomplete package dependencies");
            // URP/Input System stay UPM dependencies; never bundle files from Packages/.
            AssetDatabase.ExportPackage(assets, packagePath, ExportPackageOptions.Default);
            File.WriteAllLines(Path.Combine(Output, "package_asset_paths.txt"), assets);
        }

        public static void ExportOnly()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(Output)) throw new Exception("Missing output directory");
                AssetDatabase.SaveAssets();
                ExportAssetsOnly(Path.Combine(Output, "Reiny_Meshy_Reference_Skins_v02.unitypackage"));
                Debug.Log("AGENT_PACKAGE_RESULT ok=true assets-only=true"); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static ReinySkinApplier.MaterialSlot[] FindSlots(GameObject instance, Material original)
        {
            var slots = new List<ReinySkinApplier.MaterialSlot>();
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) if (materials[i] == original) slots.Add(new ReinySkinApplier.MaterialSlot(renderer, i));
            }
            return slots.ToArray();
        }
        static void SetupLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.32f, .32f, .32f);
            foreach (var rotation in new[] { new Vector3(35, 145, 0), new Vector3(25, -35, 0) })
            { var light = new GameObject("Skin preview light").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = rotation.y > 0 ? 1.05f : .5f; light.transform.rotation = Quaternion.Euler(rotation); }
        }
        static Bounds BoundsFor(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new Exception("No renderers");
            var bounds = renderers[0].bounds; foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds); return bounds;
        }
        static void RenderIcon(GameObject prefab, string path, Vector3 direction)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); SetupLighting();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var bounds = BoundsFor(go); float extent = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            var camera = new GameObject("Skin preview camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f, .14f, .17f, 1);
            camera.orthographic = true; camera.orthographicSize = extent * .59f;
            var front = Facing(go);
            direction = (front * direction.z + Vector3.Cross(Vector3.up, front) * direction.x + Vector3.up * direction.y).normalized;
            camera.transform.position = bounds.center + (direction + Vector3.up * .02f).normalized * extent * 3;
            camera.transform.LookAt(bounds.center); camera.nearClipPlane = .01f; camera.farClipPlane = extent * 10 + 10;
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            var rt = new RenderTexture(1024, 1152, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4; rt.Create();
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            RenderPipeline.SubmitRenderRequest(camera, request); RenderPipeline.SubmitRenderRequest(camera, request);
            var old = RenderTexture.active; RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG()); RenderTexture.active = old; Object.DestroyImmediate(image); rt.Release(); Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
        }
        static string CreateGallery(List<SkinResult> rows)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); SetupLighting();
            for (int i = 0; i < rows.Count; i++)
            { var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(rows[i].prefab)); go.transform.position = new Vector3((i - 1) * 2.5f, 0, 0); }
            var cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera";
            cam.transform.position = new Vector3(0, 1.2f, Facing(Load<GameObject>(rows[0].prefab)).z >= 0 ? 7 : -7); cam.transform.LookAt(new Vector3(0, 1, 0)); cam.orthographic = true; cam.orthographicSize = 2.2f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.12f,.14f,.17f);
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            string path = Root + "/Preview/Reiny_Skin_Gallery.unity"; EditorSceneManager.SaveScene(scene, path); return path;
        }

        static Vector3 Facing(GameObject instance)
        {
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = renderer.sharedMesh; var uvs = mesh.uv; var vertices = mesh.vertices;
                Vector3 sum = Vector3.zero; int count = 0;
                for (int i = 0; i < uvs.Length; i++)
                    if (uvs[i].x > .34f && uvs[i].x < .39f && uvs[i].y > .19f && uvs[i].y < .27f)
                    { sum += renderer.transform.TransformPoint(vertices[i]); count++; }
                if (count > 0)
                { var delta = sum / count - renderer.bounds.center; delta.y = 0; if (delta.sqrMagnitude > .0001f) return delta.normalized; }
            }
            return Vector3.forward;
        }

        [MenuItem("Troll Arena/Reiny Meshy Skins/Open Preview")]
        public static void OpenPreview()
        { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Root + "/Preview/Reiny_Skin_Gallery.unity"); }
        [MenuItem("Troll Arena/Reiny Meshy Skins/Select Catalog")]
        public static void SelectCatalog() { Selection.activeObject = AssetDatabase.LoadAssetAtPath<ReinySkinCatalog>(Root + "/Catalog/ReinySkinCatalog.asset"); }
    }
}
