using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Editor-only verification tool for the Fake Gift clown variants (V1/V2/V3).
// Runs entirely inside an isolated PreviewRenderUtility scene: it never opens,
// modifies or saves a scene, and never touches gameplay code.
public static class FakeGiftClownVerify
{
    const string Dir = "Assets/Item/FakeGift";
    const string OutDir = "Captures/FakeGiftClownVerify";
    const string ClipName = "FakeGift_Trigger";

    const int Fps = 24;
    const int FirstFrame = 1;
    const int LastFrame = 84;
    const int FullSizeFrame = 8;   // bust reaches authored full scale here
    const int SettleFrame = 80;    // final pose must hold from here to LastFrame

    // Authored ground truth (Blender, Oversized082/verification.json).
    const float ScaleTriggered = 0.82f;
    const float ScaleClosed = 0.25300476f;

    // Blender dimensions are Z-up (x, y, z) -> Unity (x, z, y).
    static readonly Vector3[] BlenderBustTriggered =
    {
        new Vector3(0.6085933f, 0.4988863f, 0.7795607f),
        new Vector3(0.6878717f, 0.4100000f, 0.7815624f),
        new Vector3(0.6458303f, 0.4436331f, 0.7803611f),
    };
    static readonly int[] AuthoredBustTris = { 1574, 1542, 1556 };
    static readonly int[] AuthoredTotalTris = { 4312, 4280, 4294 };

    // Authored parent map; "*" stands for the per-variant bust name.
    static readonly Dictionary<string, string> ExpectedParents = new Dictionary<string, string>
    {
        { "FakeGift_Root", "" },
        { "Box_Base", "FakeGift_Root" },
        { "Lid", "FakeGift_Root" },
        { "Bow", "Lid" },
        { "Spring", "FakeGift_Root" },
        { "Clown_SpringMount", "Spring" },
        { "*", "Clown_SpringMount" },
    };

    // Readability reference measured live in the project.
    const float ProjectFov = 38f;         // Main Camera field of view
    const float ReinyHeight = 2.0996f;    // Reiny_PLAYABLE renderer bounds height
    const float LegacyFakeGiftHeight = 0.7108f; // existing Item_FakeGift in scene

    static string Abs(string rel) => Path.Combine(Path.GetDirectoryName(Application.dataPath), rel).Replace('\\', '/');
    static string FbxPath(int v) => Dir + "/Item_FakeGift_ClownV" + v + ".fbx";
    static string BustName(int v) => "Clown_Bust_V" + v;
    static float TimeOf(int frame) => (frame - FirstFrame) / (float)Fps;

    static readonly StringBuilder Log = new StringBuilder();
    static void L(string s) { Log.AppendLine(s); Debug.Log("[FakeGiftVerify] " + s); }
    static string F(float f) => f.ToString("F6", CultureInfo.InvariantCulture);
    static string F(Vector3 v) => F(v.x) + "," + F(v.y) + "," + F(v.z);

    // ---------------------------------------------------------------- step 1

    [MenuItem("Tools/Fake Gift/1 - Configure Import")]
    public static string ConfigureImport()
    {
        Log.Clear();
        Directory.CreateDirectory(Abs(OutDir));
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        for (int v = 1; v <= 3; v++)
        {
            string path = FbxPath(v);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) { L("V" + v + " IMPORT-ERROR no ModelImporter at " + path); continue; }

            imp.importAnimation = true;
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.animationCompression = ModelImporterAnimationCompression.Off;
            imp.resampleCurves = true;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importBlendShapes = false;
            imp.importVisibility = true;
            imp.importCameras = false;
            imp.importLights = false;
            imp.preserveHierarchy = true;
            imp.optimizeGameObjects = false;
            imp.useFileScale = true;
            imp.globalScale = 1f;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.isReadable = true; // needed for vertex-level clipping tests
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.External;
            imp.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            imp.materialSearch = ModelImporterMaterialSearch.Local;
            imp.SaveAndReimport();

            // Unity extracts FBX-embedded media into "<model>.fbm" on import; no second copy needed.
            string fbm = Dir + "/Item_FakeGift_ClownV" + v + ".fbm";
            L("V" + v + " embedded media folder " + fbm + " exists=" + AssetDatabase.IsValidFolder(fbm));

            // Name the trigger take.
            imp = (ModelImporter)AssetImporter.GetAtPath(path);
            var takes = imp.defaultClipAnimations;
            L("V" + v + " takes=" + takes.Length + " [" +
              string.Join("; ", takes.Select(t => t.takeName + " '" + t.name + "' " + t.firstFrame + ".." + t.lastFrame)) + "]");
            if (takes.Length > 0)
            {
                var take = takes.FirstOrDefault(t => (t.name ?? "").Contains(ClipName) || (t.takeName ?? "").Contains(ClipName))
                           ?? takes[0];
                take.name = ClipName;
                take.loopTime = false;
                take.loopPose = false;
                take.wrapMode = WrapMode.ClampForever;
                imp.clipAnimations = new[] { take };
                imp.SaveAndReimport();
            }
            else L("V" + v + " IMPORT-ERROR no animation takes in FBX");

            imp = (ModelImporter)AssetImporter.GetAtPath(path);
            // animationImportErrors/Warnings are not public API in 6.3; read the serialized fields.
            var so = new SerializedObject(imp);
            foreach (var field in new[] { "animationImportErrors", "animationImportWarnings", "animationRetargetingWarnings" })
            {
                var prop = so.FindProperty(field);
                if (prop != null && !string.IsNullOrEmpty(prop.stringValue))
                    L("V" + v + " " + field + ": " + prop.stringValue);
            }
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        File.WriteAllText(Abs(OutDir) + "/01_configure_import.txt", Log.ToString());
        return Log.ToString();
    }

    // ---------------------------------------------------------------- step 2

    [MenuItem("Tools/Fake Gift/2 - Verify Variants")]
    public static string Verify()
    {
        Log.Clear();
        string outAbs = Abs(OutDir);
        Directory.CreateDirectory(outAbs);
        L("Unity " + Application.unityVersion + " project=" + Application.dataPath +
          " pipeline=" + (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null
              ? "BuiltIn" : UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.GetType().Name));

        var verdicts = new List<string>();
        for (int v = 1; v <= 3; v++) verdicts.Add(VerifyOne(v, outAbs));

        L("");
        L("==== VERDICTS ====");
        foreach (var s in verdicts) L(s);
        bool allPass = verdicts.All(s => s.Contains("PASS") && !s.Contains("FAIL"));
        L("GATE allThreePass=" + allPass);

        File.WriteAllText(outAbs + "/02_verify.txt", Log.ToString());
        File.WriteAllText(outAbs + "/verdict.txt", (allPass ? "ALL_PASS" : "NOT_ALL_PASS") + "\n" + string.Join("\n", verdicts) + "\n");
        return Log.ToString();
    }

    static string VerifyOne(int v, string outAbs)
    {
        string path = FbxPath(v);
        var fails = new List<string>();
        var warns = new List<string>();
        L("");
        L("================ V" + v + "  " + path + " ================");

        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (imp == null || asset == null) { L("V" + v + " cannot load asset"); return "V" + v + ": FAIL (asset not imported)"; }

        // --- import settings / scale contract
        L("importer: useFileScale=" + imp.useFileScale + " globalScale=" + imp.globalScale + " fileScale=" + imp.fileScale +
          " animationType=" + imp.animationType + " compression=" + imp.animationCompression +
          " preserveHierarchy=" + imp.preserveHierarchy + " isReadable=" + imp.isReadable +
          " materialLocation=" + imp.materialLocation + " bakeAxisConversion=" + imp.bakeAxisConversion);
        if (Mathf.Abs(imp.globalScale - 1f) > 1e-6f) fails.Add("globalScale!=1");
        if (Mathf.Abs(imp.fileScale - 1f) > 1e-4f) warns.Add("fileScale=" + F(imp.fileScale) + " (not 1.0)");

        // --- clip
        var all = AssetDatabase.LoadAllAssetsAtPath(path);
        var clip = all.OfType<AnimationClip>().FirstOrDefault(c => c.name == ClipName)
                   ?? all.OfType<AnimationClip>().FirstOrDefault();
        if (clip == null) { L("V" + v + " NO ANIMATION CLIP"); return "V" + v + ": FAIL (no clip)"; }

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        var bindings = AnimationUtility.GetCurveBindings(clip);
        float expectedLen = (LastFrame - FirstFrame) / (float)Fps;
        L("clip name='" + clip.name + "' fps=" + clip.frameRate + " length=" + F(clip.length) +
          " expectedLength=" + F(expectedLen) + " frames=" + F(clip.length * clip.frameRate + 1) +
          " legacy=" + clip.legacy + " loopTime=" + settings.loopTime + " wrap=" + clip.wrapMode +
          " curves=" + bindings.Length);
        L("animated paths: " + string.Join(" | ", bindings.Select(b => b.path).Distinct().OrderBy(s => s)));
        if (clip.name != ClipName) fails.Add("clip not named " + ClipName);
        if (Mathf.Abs(clip.frameRate - Fps) > 0.01f) fails.Add("frameRate=" + clip.frameRate);
        if (Mathf.Abs(clip.length - expectedLen) > 1f / Fps) fails.Add("clip length " + F(clip.length) + " != " + F(expectedLen));
        if (settings.loopTime) fails.Add("clip is looping");

        // --- materials and embedded textures
        var matAssets = AssetDatabase.FindAssets("t:Material", new[] { Dir })
            .Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(m => m != null).ToList();
        string fbmDir = Dir + "/Item_FakeGift_ClownV" + v + ".fbm";
        var texAssets = AssetDatabase.IsValidFolder(fbmDir)
            ? AssetDatabase.FindAssets("t:Texture", new[] { fbmDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(t => t != null).ToList()
            : new List<Texture>();
        L("FBX-embedded textures in " + fbmDir + ": " + texAssets.Count);
        foreach (var t in texAssets)
        {
            string tp = AssetDatabase.GetAssetPath(t);
            var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
            long bytes = new FileInfo(Abs(tp)).Length;
            L("  texture '" + t.name + "' " + t.width + "x" + t.height +
              " sourceFile=" + (bytes / 1024 / 1024) + " MB" +
              (ti == null ? "" : " maxSize=" + ti.maxTextureSize + " compression=" + ti.textureCompression +
                                 " mipmaps=" + ti.mipmapEnabled + " sRGB=" + ti.sRGBTexture) +
              " runtimeMem=" + (UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t) / 1024) + " KB");
        }
        if (texAssets.Count == 0) fails.Add("no embedded texture extracted from FBX");

        // --- instantiate in an isolated preview scene (never touches open scenes)
        var pru = new PreviewRenderUtility();
        string verdict;
        try
        {
            pru.camera.fieldOfView = ProjectFov;
            pru.camera.nearClipPlane = 0.03f;
            pru.camera.farClipPlane = 200f;
            pru.camera.clearFlags = CameraClearFlags.SolidColor;
            pru.camera.backgroundColor = new Color(0.16f, 0.22f, 0.28f, 1f);
            pru.ambientColor = new Color(0.42f, 0.44f, 0.48f, 1f);
            pru.lights[0].intensity = 1.35f;
            pru.lights[0].transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            pru.lights[1].intensity = 0.55f;
            pru.lights[1].transform.rotation = Quaternion.Euler(18f, 140f, 0f);

            var go = pru.InstantiatePrefabInScene(asset);
            go.name = "FakeGift_V" + v;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;

            var trs = go.GetComponentsInChildren<Transform>(true);
            L("root localScale=" + F(go.transform.localScale) + " childCount=" + trs.Length);
            if ((go.transform.localScale - Vector3.one).sqrMagnitude > 1e-8f) fails.Add("root localScale != 1");

            // Hierarchy check. Unity's FBX import (preserveHierarchy) adds the asset root
            // above the authored root, so the authored root's parent is the instance root.
            foreach (var kv in ExpectedParents)
            {
                string want = kv.Key == "*" ? BustName(v) : kv.Key;
                var t = trs.FirstOrDefault(x => x.name == want);
                if (t == null) { fails.Add("missing node " + want); L("hierarchy MISSING " + want); continue; }
                string parent = t.parent == null ? "<none>" : t.parent.name;
                bool wantsAssetRoot = kv.Value == "";
                bool ok = wantsAssetRoot ? t.parent == go.transform : parent == kv.Value;
                L("hierarchy " + want + " parent=" + parent + " expected=" +
                  (wantsAssetRoot ? "<fbx asset root>" : kv.Value) + (ok ? " OK" : " MISMATCH") +
                  " localPos=" + F(t.localPosition) + " localScale=" + F(t.localScale));
                if (!ok) fails.Add("parent of " + want + " is " + parent);
            }

            var bust = trs.FirstOrDefault(x => x.name == BustName(v));
            var box = trs.FirstOrDefault(x => x.name == "Box_Base");
            var lid = trs.FirstOrDefault(x => x.name == "Lid");
            var spring = trs.FirstOrDefault(x => x.name == "Spring");
            if (bust == null || box == null || lid == null || spring == null)
                return "V" + v + ": FAIL (hierarchy incomplete: " + string.Join(", ", fails) + ")";

            // --- renderers / materials actually bound on the instance
            int tris = go.GetComponentsInChildren<MeshFilter>()
                         .Where(m => m.sharedMesh != null).Sum(m => m.sharedMesh.triangles.Length / 3);
            int bustTris = bust.GetComponentsInChildren<MeshFilter>()
                              .Where(m => m.sharedMesh != null).Sum(m => m.sharedMesh.triangles.Length / 3);
            L("triangles total=" + tris + " (authored " + AuthoredTotalTris[v - 1] + ")  bust=" + bustTris +
              " (authored " + AuthoredBustTris[v - 1] + ")");
            if (tris != AuthoredTotalTris[v - 1]) warns.Add("total tris " + tris + " != authored " + AuthoredTotalTris[v - 1]);
            if (bustTris != AuthoredBustTris[v - 1]) warns.Add("bust tris " + bustTris + " != authored " + AuthoredBustTris[v - 1]);

            int nullMat = 0, unsupported = 0, noTex = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) { nullMat++; L("material on " + r.name + " = NULL"); continue; }
                    bool sup = m.shader != null && m.shader.isSupported;
                    Texture baseMap = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                    if (baseMap == null && m.HasProperty("_MainTex")) baseMap = m.GetTexture("_MainTex");
                    string texInfo = baseMap == null ? "NONE" : baseMap.name + " " + baseMap.width + "x" + baseMap.height +
                                     " @" + AssetDatabase.GetAssetPath(baseMap);
                    Color bc = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m.HasProperty("_Color") ? m.color : Color.white);
                    L("material '" + m.name + "' on " + r.name + " shader='" + (m.shader == null ? "NULL" : m.shader.name) +
                      "' supported=" + sup + " baseColor=" + bc.ToString("F3") + " baseMap=" + texInfo +
                      " assetPath=" + AssetDatabase.GetAssetPath(m));
                    if (!sup) unsupported++;
                    if (baseMap == null) noTex++;
                }
            }
            if (nullMat > 0) fails.Add(nullMat + " null materials");
            if (unsupported > 0) fails.Add(unsupported + " unsupported shaders (would render magenta)");
            if (noTex > 0) warns.Add(noTex + " material(s) without a base map (vertex/solid colour only)");

            // --- sampling over the whole clip
            var csv = new List<string>
            {
                "frame,time,bustScaleX,bustScaleY,bustScaleZ,springRotX,springRotY,springRotZ," +
                "bustWorldW,bustWorldH,bustWorldD,propWorldW,propWorldH,propWorldD,propMinY," +
                "bustVertsInsideBox,bustMaxPenetrationM,lidVertsInsideBox"
            };
            Vector3[] settlePos = null, settleScale = null;
            Quaternion[] settleRot = null;
            float settleError = 0f;
            float fullScaleFirstFrame = -1f;
            Vector3 bustDimsAtLast = Vector3.zero, propDimsAtLast = Vector3.zero;
            float minPropY = float.MaxValue;
            int worstInside = 0; float worstPen = 0f; int worstInsideFrame = -1;

            var bustMeshes = bust.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null).ToArray();
            var lidMeshes = lid.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null).ToArray();
            var boxMesh = box.GetComponent<MeshFilter>();
            Bounds boxLocal = boxMesh != null && boxMesh.sharedMesh != null ? boxMesh.sharedMesh.bounds : new Bounds();

            for (int f = FirstFrame; f <= LastFrame; f++)
            {
                clip.SampleAnimation(go, TimeOf(f));

                Vector3 bs = bust.localScale;
                var bb = WorldBounds(bust.gameObject);
                var pb = WorldBounds(go);
                if (fullScaleFirstFrame < 0 && bs.y >= ScaleTriggered - 1e-4f) fullScaleFirstFrame = f;
                minPropY = Mathf.Min(minPropY, pb.min.y);

                int inside = 0; float pen = 0f;
                if (boxMesh != null) CountInside(bustMeshes, box, boxLocal, ref inside, ref pen);
                int lidInside = 0; float lidPen = 0f;
                if (boxMesh != null && f >= FullSizeFrame) CountInside(lidMeshes, box, boxLocal, ref lidInside, ref lidPen);
                if (f >= FullSizeFrame && inside > worstInside) { worstInside = inside; worstPen = pen; worstInsideFrame = f; }

                csv.Add(string.Join(",", new[]
                {
                    f.ToString(), F(TimeOf(f)), F(bs.x), F(bs.y), F(bs.z),
                    F(spring.localEulerAngles.x), F(spring.localEulerAngles.y), F(spring.localEulerAngles.z),
                    F(bb.size.x), F(bb.size.y), F(bb.size.z), F(pb.size.x), F(pb.size.y), F(pb.size.z), F(pb.min.y),
                    inside.ToString(), F(pen), lidInside.ToString()
                }));

                if (f == SettleFrame)
                {
                    settlePos = trs.Select(x => x.localPosition).ToArray();
                    settleRot = trs.Select(x => x.localRotation).ToArray();
                    settleScale = trs.Select(x => x.localScale).ToArray();
                }
                else if (f > SettleFrame)
                {
                    for (int i = 0; i < trs.Length; i++)
                        settleError = Mathf.Max(settleError,
                            Vector3.Distance(settlePos[i], trs[i].localPosition),
                            Mathf.Max(Quaternion.Angle(settleRot[i], trs[i].localRotation),
                                      Vector3.Distance(settleScale[i], trs[i].localScale)));
                }
                if (f == LastFrame) { bustDimsAtLast = bb.size; propDimsAtLast = pb.size; }
            }
            File.WriteAllLines(outAbs + "/V" + v + "_samples.csv", csv);

            // --- scale contract vs authored Blender values
            clip.SampleAnimation(go, TimeOf(FirstFrame));
            Vector3 closedScale = bust.localScale;
            clip.SampleAnimation(go, TimeOf(LastFrame));
            Vector3 trigScale = bust.localScale;
            Vector3 wantBust = new Vector3(BlenderBustTriggered[v - 1].x, BlenderBustTriggered[v - 1].z, BlenderBustTriggered[v - 1].y);
            Vector3 dimErr = bustDimsAtLast - wantBust;

            // The FBX export bakes the authored 0.82 into the mesh, so Unity's animated scale
            // channel is normalised. Judge the reveal ratio and the world size, not the raw number.
            float bakedFactor = trigScale.y > 1e-6f ? ScaleTriggered / trigScale.y : 0f;
            float unityRatio = closedScale.y > 1e-6f ? trigScale.y / closedScale.y : 0f;
            float authoredRatio = ScaleTriggered / ScaleClosed;
            L("bust scale closed(frame " + FirstFrame + ")=" + F(closedScale) + " triggered(frame " + LastFrame + ")=" + F(trigScale));
            L("export baked mesh factor = " + F(bakedFactor) + " (authored object scale " + F(ScaleTriggered) +
              " / Unity transform scale " + F(trigScale.y) + ")");
            L("reveal ratio Unity=" + F(unityRatio) + " authored=" + F(authoredRatio) +
              " delta=" + F(Mathf.Abs(unityRatio - authoredRatio)));
            L("closed scale x bakedFactor = " + F(closedScale.y * bakedFactor) + " authored closed = " + F(ScaleClosed));
            if (Mathf.Abs(unityRatio - authoredRatio) > 0.002f) fails.Add("reveal ratio " + F(unityRatio) + " != authored " + F(authoredRatio));
            if (Mathf.Abs(closedScale.y * bakedFactor - ScaleClosed) > 0.002f)
                fails.Add("closed scale maps to " + F(closedScale.y * bakedFactor) + " != authored " + F(ScaleClosed));
            if (Mathf.Abs(trigScale.x - trigScale.y) > 1e-5f || Mathf.Abs(trigScale.z - trigScale.y) > 1e-5f)
                fails.Add("bust scale is non-uniform at full reveal");
            L("bust world dims frame " + LastFrame + "=" + F(bustDimsAtLast) + " authoredUnityOrder=" + F(wantBust) +
              " delta=" + F(dimErr) + " maxAbsDelta_mm=" + F(1000f * Mathf.Max(Mathf.Abs(dimErr.x), Mathf.Max(Mathf.Abs(dimErr.y), Mathf.Abs(dimErr.z)))));
            L("whole prop world dims frame " + LastFrame + "=" + F(propDimsAtLast) + "  minY over clip=" + F(minPropY));
            L("bust reaches authored full scale at frame " + fullScaleFirstFrame + " (authored " + FullSizeFrame + ")");
            L("final pose hold: max transform delta frames " + SettleFrame + ".." + LastFrame + " = " + F(settleError));
            L("clipping: worst bust verts inside Box_Base after reveal = " + worstInside +
              " (frame " + worstInsideFrame + ", max depth " + F(worstPen) + " m)");

            if (Mathf.Max(Mathf.Abs(dimErr.x), Mathf.Max(Mathf.Abs(dimErr.y), Mathf.Abs(dimErr.z))) > 0.003f)
                fails.Add("bust world dims differ from authored by >3 mm");
            if (fullScaleFirstFrame != FullSizeFrame) warns.Add("full scale first reached at frame " + fullScaleFirstFrame + " (authored " + FullSizeFrame + ")");
            if (settleError > 1e-4f) fails.Add("final pose not held (delta " + F(settleError) + ")");
            if (worstInside > 0) warns.Add(worstInside + " bust verts intersect Box_Base after reveal (max " + F(worstPen) + " m)");
            if (minPropY < -0.02f) warns.Add("prop dips " + F(-minPropY) + " m below its origin plane");

            // --- TPS readability
            float h = propDimsAtLast.y;
            var sb = new StringBuilder();
            sb.Append("TPS readability (fov " + ProjectFov + ", 1920x1080): prop height " + F(h) + " m; ");
            foreach (float d in new[] { 2f, 3f, 4.5f, 6f, 8f })
            {
                float frac = h / (2f * d * Mathf.Tan(ProjectFov * 0.5f * Mathf.Deg2Rad));
                sb.Append("d=" + d + "m -> " + (100f * frac).ToString("F1") + "% screen / " + Mathf.RoundToInt(1080f * frac) + "px; ");
            }
            L(sb.ToString());
            L("scale reference: prop height " + F(h) + " m = " + (100f * h / ReinyHeight).ToString("F1") +
              "% of Reiny (" + F(ReinyHeight) + " m), legacy Item_FakeGift box height " + F(LegacyFakeGiftHeight) + " m");

            float frac45 = h / (2f * 4.5f * Mathf.Tan(ProjectFov * 0.5f * Mathf.Deg2Rad));
            if (1080f * frac45 < 60f) fails.Add("prop only " + Mathf.RoundToInt(1080f * frac45) + "px tall at 4.5 m (unreadable)");

            // --- captures
            var frames = new[] { 1, 6, 8, 12, 21, 39, 63, 84 };
            foreach (int f in frames)
            {
                clip.SampleAnimation(go, TimeOf(f));
                FrameCamera(pru.camera, WorldBounds(go), new Vector3(0.55f, 0.45f, -1f), 1.9f);
                Capture(pru, outAbs + "/V" + v + "_frame" + f.ToString("D2") + ".png", 960, 600);
            }
            clip.SampleAnimation(go, TimeOf(LastFrame));
            FrameCamera(pru.camera, WorldBounds(go), new Vector3(1f, 0.08f, 0f), 2.1f);
            Capture(pru, outAbs + "/V" + v + "_side.png", 960, 600);
            FrameCamera(pru.camera, WorldBounds(go), new Vector3(0f, 1f, -0.12f), 2.4f);
            Capture(pru, outAbs + "/V" + v + "_top.png", 960, 600);

            // --- objective readability: how much of the clown bust survives occlusion by the
            // box and the open lid, swept around the prop at third-person distance.
            clip.SampleAnimation(go, TimeOf(LastFrame));
            var sweep = new List<string> { "azimuthDeg,bustPixelsUnoccluded,bustPixelsVisible,visibleFraction,bustScreenHeightPx" };
            float worstVis = 1f; int worstAz = -1;
            var sweepResults = ReadabilitySweep(pru, go, bust, sweep, ref worstVis, ref worstAz, outAbs, v);
            File.WriteAllLines(outAbs + "/V" + v + "_readability_sweep.csv", sweep);
            L("readability sweep (TPS 4.5 m, fov " + ProjectFov + "): " + sweepResults);
            L("worst bust visibility = " + (100f * worstVis).ToString("F1") + "% at azimuth " + worstAz + " deg");
            if (worstVis < 0.35f)
                warns.Add("clown bust only " + (100f * worstVis).ToString("F0") + "% visible at azimuth " + worstAz +
                          " deg (open lid occludes it from that side)");

            // TPS framing with Reiny in shot for a true readability comparison.
            var reinyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ReinyLocomotion/Prefabs/Reiny_Locomotion.prefab");
            float cov = -1f;
            if (reinyPrefab != null)
            {
                var reiny = pru.InstantiatePrefabInScene(reinyPrefab);
                reiny.transform.position = new Vector3(-1.1f, 0f, 0f);
                reiny.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
                clip.SampleAnimation(go, TimeOf(LastFrame));
                // camera behind/above, as a third-person rig sees a ground item 4.5 m out
                pru.camera.transform.position = new Vector3(-0.55f, 1.75f, -4.3f);
                pru.camera.transform.rotation = Quaternion.Euler(11f, 0f, 0f);
                cov = Capture(pru, outAbs + "/V" + v + "_tps_with_reiny.png", 1280, 720);
                UnityEngine.Object.DestroyImmediate(reiny);
            }
            else warns.Add("Reiny prefab not found; TPS comparison shot skipped");
            L("TPS capture silhouette coverage = " + (cov < 0 ? "n/a" : (100f * cov).ToString("F2") + "% of frame"));

            verdict = "V" + v + ": " + (fails.Count == 0 ? "PASS" : "FAIL") +
                      (fails.Count > 0 ? " [" + string.Join("; ", fails) + "]" : "") +
                      (warns.Count > 0 ? " warnings[" + string.Join("; ", warns) + "]" : "");
            L(verdict);
        }
        finally { pru.Cleanup(); }
        return verdict;
    }

    // ---------------------------------------------------------------- helpers

    static Bounds WorldBounds(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // Counts mesh vertices that fall inside Box_Base's own local mesh volume.
    static void CountInside(MeshFilter[] meshes, Transform box, Bounds boxLocal, ref int inside, ref float maxDepth)
    {
        foreach (var mf in meshes)
        {
            var verts = mf.sharedMesh.vertices;
            var toBox = box.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = toBox.MultiplyPoint3x4(verts[i]);
                if (!boxLocal.Contains(p)) continue;
                inside++;
                Vector3 d = Vector3.Min(boxLocal.max - p, p - boxLocal.min);
                maxDepth = Mathf.Max(maxDepth, Mathf.Min(d.x, Mathf.Min(d.y, d.z)) * box.lossyScale.y);
            }
        }
    }

    // Renders the bust alone, then the whole prop, with flat masking materials, so the
    // occluded fraction of the clown can be measured instead of eyeballed.
    static string ReadabilitySweep(PreviewRenderUtility pru, GameObject go, Transform bust,
        List<string> csv, ref float worstVis, ref int worstAz, string outAbs, int v)
    {
        var all = go.GetComponentsInChildren<Renderer>();
        var bustRenderers = bust.GetComponentsInChildren<Renderer>().ToList();
        var savedMats = all.ToDictionary(r => r, r => r.sharedMaterials);
        var savedEnabled = all.ToDictionary(r => r, r => r.enabled);
        Color savedBg = pru.camera.backgroundColor;

        var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        var white = new Material(unlit) { hideFlags = HideFlags.HideAndDontSave };
        var black = new Material(unlit) { hideFlags = HideFlags.HideAndDontSave };
        if (white.HasProperty("_BaseColor")) { white.SetColor("_BaseColor", Color.white); black.SetColor("_BaseColor", Color.black); }
        white.color = Color.white; black.color = Color.black;

        Bounds propB = WorldBounds(go);
        Vector3 look = propB.center;
        var summary = new StringBuilder();
        try
        {
            pru.camera.backgroundColor = Color.black;
            foreach (var r in all) r.sharedMaterials = Enumerable.Repeat(bustRenderers.Contains(r) ? white : black, r.sharedMaterials.Length).ToArray();

            for (int az = 0; az < 360; az += 45)
            {
                float rad = az * Mathf.Deg2Rad;
                pru.camera.transform.position = look + new Vector3(Mathf.Sin(rad) * 4.5f, 1.75f - look.y, Mathf.Cos(rad) * 4.5f);
                pru.camera.transform.LookAt(look);

                foreach (var r in all) r.enabled = bustRenderers.Contains(r);
                int alone = CountWhite(pru, 640, 360, null, out int minY, out int maxY);
                foreach (var r in all) r.enabled = savedEnabled[r];
                int visible = CountWhite(pru, 640, 360, null, out _, out _);

                if (alone <= 0 || visible > alone)
                {
                    L("  readability sample at " + az + " deg discarded (alone=" + alone + " visible=" + visible + ")");
                    csv.Add(az + "," + alone + "," + visible + ",NaN,NaN");
                    continue;
                }
                float frac = visible / (float)alone;
                float hPx = (maxY - minY) * (1080f / 360f);
                csv.Add(az + "," + alone + "," + visible + "," + F(frac) + "," + F(hPx));
                summary.Append(az + "deg=" + (100f * frac).ToString("F0") + "% ");
                if (frac < worstVis) { worstVis = frac; worstAz = az; }
            }
        }
        finally
        {
            foreach (var r in all) { r.sharedMaterials = savedMats[r]; r.enabled = savedEnabled[r]; }
            pru.camera.backgroundColor = savedBg;
            UnityEngine.Object.DestroyImmediate(white);
            UnityEngine.Object.DestroyImmediate(black);
        }

        // Lit captures from the two most informative angles for the human reviewer.
        foreach (int az in new[] { 0, worstAz < 0 ? 180 : worstAz })
        {
            float rad = az * Mathf.Deg2Rad;
            pru.camera.transform.position = look + new Vector3(Mathf.Sin(rad) * 4.5f, 1.75f - look.y, Mathf.Cos(rad) * 4.5f);
            pru.camera.transform.LookAt(look);
            Capture(pru, outAbs + "/V" + v + "_tps_az" + az.ToString("D3") + ".png", 1280, 720);
        }
        return summary.ToString();
    }

    // Renders and counts near-white pixels; also reports the vertical pixel span of the mask.
    static int CountWhite(PreviewRenderUtility pru, int w, int h, string file, out int minY, out int maxY)
    {
        pru.BeginStaticPreview(new Rect(0, 0, w, h));
        pru.camera.Render();
        pru.camera.Render(); // URP's first render into a fresh target can come back blank
        var tex = pru.EndStaticPreview();
        if (!string.IsNullOrEmpty(file)) File.WriteAllBytes(file, tex.EncodeToPNG());
        var px = tex.GetPixels();
        int n = 0; minY = int.MaxValue; maxY = int.MinValue;
        for (int i = 0; i < px.Length; i++)
        {
            if (px[i].r <= 0.5f) continue;
            n++;
            int y = i / w;
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }
        if (n == 0) { minY = 0; maxY = 0; }
        UnityEngine.Object.DestroyImmediate(tex);
        return n;
    }

    static void FrameCamera(Camera cam, Bounds b, Vector3 dir, float fill)
    {
        float radius = Mathf.Max(b.extents.magnitude, 0.05f);
        float dist = fill * radius / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        cam.transform.position = b.center + dir.normalized * dist;
        cam.transform.LookAt(b.center);
    }

    // Renders the preview scene to a PNG; returns the fraction of non-background pixels.
    static float Capture(PreviewRenderUtility pru, string file, int w, int h)
    {
        pru.BeginStaticPreview(new Rect(0, 0, w, h));
        pru.camera.Render();
        pru.camera.Render(); // URP's first render into a fresh target can come back blank
        var tex = pru.EndStaticPreview();
        File.WriteAllBytes(file, tex.EncodeToPNG());

        Color bg = pru.camera.backgroundColor;
        var px = tex.GetPixels();
        int n = 0;
        for (int i = 0; i < px.Length; i++)
        {
            if (Mathf.Abs(px[i].r - bg.r) + Mathf.Abs(px[i].g - bg.g) + Mathf.Abs(px[i].b - bg.b) > 0.06f) n++;
        }
        UnityEngine.Object.DestroyImmediate(tex);
        return px.Length == 0 ? -1f : n / (float)px.Length;
    }

    // ---------------------------------------------------------------- step 3

    [MenuItem("Tools/Fake Gift/3 - Create Prefabs (gated on PASS)")]
    public static string CreatePrefabs()
    {
        Log.Clear();
        string gate = Abs(OutDir) + "/verdict.txt";
        if (!File.Exists(gate)) return "REFUSED: no verdict.txt - run Verify first.";
        string verdict = File.ReadAllText(gate);
        if (!verdict.StartsWith("ALL_PASS")) return "REFUSED: gate not met.\n" + verdict;

        string prefabDir = Dir + "/Prefabs";
        if (!AssetDatabase.IsValidFolder(prefabDir)) AssetDatabase.CreateFolder(Dir, "Prefabs");

        for (int v = 1; v <= 3; v++)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath(v));
            var clip = AssetDatabase.LoadAllAssetsAtPath(FbxPath(v)).OfType<AnimationClip>().FirstOrDefault(c => c.name == ClipName);
            if (asset == null) { L("V" + v + " skipped (asset missing)"); continue; }

            var pru = new PreviewRenderUtility();
            try
            {
                var go = pru.InstantiatePrefabInScene(asset);
                go.name = "Item_FakeGift_ClownV" + v;
                go.transform.position = Vector3.zero;

                // Animator so the authored trigger clip is playable from the prefab.
                // GetComponent returns Unity's fake-null, so ?? cannot be used here.
                var animator = go.GetComponent<Animator>();
                if (animator == null) animator = go.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                var ctrlPath = prefabDir + "/FakeGift_ClownV" + v + ".controller";
                var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip(ctrlPath, clip);
                animator.runtimeAnimatorController = ctrl;

                string pp = prefabDir + "/Item_FakeGift_ClownV" + v + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, pp, out bool ok);
                L("V" + v + " prefab " + (ok ? "created" : "FAILED") + ": " + pp + " controller=" + ctrlPath);
                UnityEngine.Object.DestroyImmediate(go);
            }
            finally { pru.Cleanup(); }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        File.WriteAllText(Abs(OutDir) + "/03_prefabs.txt", Log.ToString());
        return Log.ToString();
    }
}
