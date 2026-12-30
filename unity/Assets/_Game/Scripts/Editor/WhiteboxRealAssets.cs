using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 将下载的 Poly Haven CC0 真实 PBR 材质、2K 晴天多云天空盒 HDRI 和 9 套军用前哨 3D 模型
/// 集成进 NPCDemo 场景（纯美术资产替换，不改任何玩法/AI逻辑代码、对象名、协议 ID 与触发区）。
/// 菜单：Tools/Whitebox/Apply Real CC0 Assets
/// </summary>
public static class WhiteboxRealAssets
{
    const string ScenePath = "Assets/_Game/Scenes/NPCDemo.unity";
    const string PhRoot = "Assets/_Game/Art/PolyHaven";
    const string MatDir = "Assets/_Game/Art/Whitebox";
    const string PhMatDir = "Assets/_Game/Art/PolyHaven/Materials";
    const string HdrPath = "Assets/_Game/Art/PolyHaven/Skybox/kloofendal_48d_partly_cloudy_puresky_2k.hdr";
    const int IgnoreRaycastLayer = 2;

    [MenuItem("Tools/Whitebox/Apply Real CC0 Assets")]
    public static void ApplyFromMenu() => Apply(openScene: false);

    public static void ApplyFromCommandLine()
    {
        try { Apply(openScene: true); }
        catch (Exception e) { Debug.LogError("[RealAssets] FAILED: " + e); EditorApplication.Exit(1); }
    }

    static void Apply(bool openScene)
    {
        if (openScene)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Directory.CreateDirectory(PhMatDir);
        ConfigureAllTextureImporters();
        SetupHdrSkybox();
        UpgradeSurfaceMaterials();
        BuildStallRooftopSign();
        PlaceMilitaryProps();

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        CaptureScreenshots();
        Debug.Log("[RealAssets] OK");
    }

    // =========================================================================
    // 1. 配置 Poly Haven 贴图导入参数（HDR 天空盒、法线贴图 NormalMap、平铺重复）
    // =========================================================================
    static void ConfigureAllTextureImporters()
    {
        // HDRI 天空盒
        var hdrImp = AssetImporter.GetAtPath(HdrPath) as TextureImporter;
        if (hdrImp != null)
        {
            hdrImp.textureType = TextureImporterType.Default;
            hdrImp.textureShape = TextureImporterShape.Texture2D;
            hdrImp.sRGBTexture = false;
            hdrImp.npotScale = TextureImporterNPOTScale.None;
            hdrImp.maxTextureSize = 2048;
            hdrImp.mipmapEnabled = false;
            hdrImp.wrapModeU = TextureWrapMode.Repeat;
            hdrImp.wrapModeV = TextureWrapMode.Clamp;
            hdrImp.SaveAndReimport();
        }

        // 所有 Poly Haven PBR 贴图（含 Models/*/textures 与 Textures/*）
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { PhRoot });
        foreach (var g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            if (path.EndsWith(".hdr", StringComparison.OrdinalIgnoreCase)) continue;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            string lower = Path.GetFileName(path).ToLowerInvariant();
            bool isNormal = lower.Contains("_nor_gl") || lower.Contains("_nor_dx");
            bool isLinear = isNormal || lower.Contains("_rough") || lower.Contains("_metal") || lower.Contains("_disp");

            bool changed = false;
            if (isNormal && imp.textureType != TextureImporterType.NormalMap)
            {
                imp.textureType = TextureImporterType.NormalMap;
                changed = true;
            }
            if (!isNormal && isLinear && imp.sRGBTexture)
            {
                imp.sRGBTexture = false;
                changed = true;
            }
            if (imp.anisoLevel < 8) { imp.anisoLevel = 8; changed = true; }
            if (imp.maxTextureSize > 1024) { imp.maxTextureSize = 1024; changed = true; }
            if (changed) imp.SaveAndReimport();
        }
    }

    // =========================================================================
    // 2. 2K 真实晴天多云天空盒 HDRI（Skybox/Panoramic + IBL 环境反射）
    // =========================================================================
    static void SetupHdrSkybox()
    {
        var hdrTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HdrPath);
        if (hdrTex == null) { Debug.LogWarning("[RealAssets] Missing HDRI"); return; }

        string skyMatPath = $"{PhMatDir}/PH_Skybox_CloudyDay.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(skyMatPath);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Panoramic"));
            AssetDatabase.CreateAsset(sky, skyMatPath);
        }
        sky.SetTexture("_MainTex", hdrTex);
        sky.SetFloat("_Mapping", 1f);     // Latitude Longitude Layout
        sky.SetFloat("_ImageType", 0f);   // 360 Degrees
        sky.SetFloat("_Exposure", 1.05f);
        sky.SetFloat("_Rotation", 135f);  // 让主太阳方位与 Directional Light 一致
        EditorUtility.SetDirty(sky);

        RenderSettings.skybox = sky;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.75f;
        RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
        RenderSettings.fogStartDistance = 48f;
        RenderSettings.fogEndDistance = 185f;
    }

    // =========================================================================
    // 3. 把真实 1K PBR 法线+反照率贴图应用到地面/墙面/柜台/金属表面
    // =========================================================================
    static void UpgradeSurfaceMaterials()
    {
        // 地面用更干净的工业混凝土板（避免圆形防滑凸点在远景高频噪点），保留法线立体感
        ApplyPbrToMat("WB_Ground", "concrete_wall_008", new Color(0.56f, 0.59f, 0.63f), new Vector2(10, 10), 0.20f, 0.0f, 0.60f);
        ApplyPbrToMat("WB_Wall", "concrete_wall_008", new Color(0.92f, 0.92f, 0.90f), new Vector2(2, 1), 0.16f, 0.0f, 0.70f);
        ApplyPbrToMat("WB_Wall_Mid", "concrete_wall_008", new Color(0.92f, 0.92f, 0.90f), new Vector2(3, 1), 0.16f, 0.0f, 0.70f);
        ApplyPbrToMat("WB_Wall_Outer", "concrete_wall_008", new Color(0.92f, 0.92f, 0.90f), new Vector2(12, 1), 0.16f, 0.0f, 0.70f);
        ApplyPbrToMat("WB_Wood", "dark_wood", new Color(1.0f, 0.94f, 0.88f), new Vector2(2, 1), 0.28f, 0.0f, 0.65f);
        ApplyPbrToMat("WB_Metal", "metal_plate", new Color(0.78f, 0.80f, 0.84f), new Vector2(2, 2), 0.42f, 0.55f, 0.70f);
    }

    static void ApplyPbrToMat(string matName, string texFolder, Color tint, Vector2 tiling, float smoothness, float metallic, float bumpScale)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{matName}.mat");
        if (m == null) return;
        string dir = $"{PhRoot}/Textures/{texFolder}";
        var diff = FindTex(dir, "_diff_");
        var nor = FindTex(dir, "_nor_gl");
        if (diff != null)
        {
            m.SetTexture("_BaseMap", diff);
            m.SetTextureScale("_BaseMap", tiling);
        }
        if (nor != null)
        {
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_BumpMap", nor);
            m.SetTextureScale("_BumpMap", tiling);
            m.SetFloat("_BumpScale", bumpScale);
        }
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
    }

    static Texture2D FindTex(string dir, string token)
    {
        if (!Directory.Exists(dir)) return null;
        var file = Directory.GetFiles(dir)
            .FirstOrDefault(f => !f.EndsWith(".meta") && Path.GetFileName(f).IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        return file == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(file.Replace('\\', '/'));
    }

    // =========================================================================
    // 3.5 把「补给站」牌子立到雨棚顶前沿，彻底与棚内「军需官」名牌错开
    // =========================================================================
    static void BuildStallRooftopSign()
    {
        var map = GameObject.Find("Map_Whitebox");
        if (map == null) return;
        var oldPlaque = GameObject.Find("SignPlaque_Stall");
        if (oldPlaque != null) UnityEngine.Object.DestroyImmediate(oldPlaque);
        var oldBoard = map.transform.Find("Stall_RooftopSign");
        if (oldBoard != null) UnityEngine.Object.DestroyImmediate(oldBoard.gameObject);

        var board = new GameObject("Stall_RooftopSign").transform;
        board.SetParent(map.transform, false);

        var darkMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/WB_SteelDark.mat");
        var trimMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/WB_ArmorTrim.mat");
        MakeBoardPart("Post_L", board, new Vector3(-1.35f, 3.45f, 3.78f), new Vector3(0.10f, 0.55f, 0.10f), darkMat);
        MakeBoardPart("Post_R", board, new Vector3( 1.35f, 3.45f, 3.78f), new Vector3(0.10f, 0.55f, 0.10f), darkMat);
        MakeBoardPart("Frame",  board, new Vector3( 0.00f, 3.82f, 3.78f), new Vector3(3.60f, 0.96f, 0.14f), trimMat);
        MakeBoardPart("Plaque", board, new Vector3( 0.00f, 3.82f, 3.74f), new Vector3(3.44f, 0.82f, 0.12f), darkMat);

        var sign = GameObject.Find("Sign_Stall");
        if (sign != null)
        {
            sign.transform.SetPositionAndRotation(new Vector3(0f, 3.82f, 3.66f), Quaternion.identity);
            if (sign.TryGetComponent<TMPro.TextMeshPro>(out var tmp))
            {
                tmp.fontSize = 6.0f;
                tmp.color = new Color(0.98f, 0.96f, 0.90f);
            }
        }

        // 稍微降低军需官头顶名牌，使其稳稳居于角色头顶正上方
        var npc = GameObject.Find("NPC_quartermaster");
        if (npc != null)
        {
            var label = npc.transform.Find("Label");
            if (label != null) label.localPosition = new Vector3(0f, 2.15f, 0f);
        }
    }

    static void MakeBoardPart(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    // =========================================================================
    // 4. 装配 9 套 Poly Haven CC0 真实军用前哨 3D 模型（自动接地 + 自动绑定 URP 材质）
    // =========================================================================
    static void PlaceMilitaryProps()
    {
        var map = GameObject.Find("Map_Whitebox");
        if (map == null) throw new Exception("找不到 Map_Whitebox");

        var old = map.transform.Find("Real_Props");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Real_Props").transform;
        root.SetParent(map.transform, false);

        // 4.1 隐藏旧的紫色 Kenney 补给箱/掩体箱网格（保留原对象与碰撞体不动，由真实军用模型接管视觉）
        HideVisualMesh("Supply_ammo");
        HideVisualMesh("Supply_medkit");
        HideVisualMesh("Cover_1");
        HideVisualMesh("Cover_2");
        HideVisualMesh("Cover_3");
        HideVisualMesh("Armory_Crate_1");
        HideVisualMesh("Armory_Crate_2");

        // 4.2 补给站左侧弹药箱（3 只军用弹药箱呈叠放组，落在 Pad_Ammo 表面 y=0.08）
        PlaceModel("ammo_box", "Real_AmmoBox_1", root, new Vector3(-4.68f, 0.08f, 4.92f), 10f, 0.50f, addCollider: false);
        PlaceModel("ammo_box", "Real_AmmoBox_2", root, new Vector3(-4.22f, 0.08f, 5.18f), -16f, 0.50f, addCollider: false);
        PlaceModel("ammo_box", "Real_AmmoBox_3", root, new Vector3(-4.50f, 0.58f, 5.04f), 28f, 0.46f, addCollider: false);

        // 4.3 补给站右侧医疗箱（按真实比例 0.22m 高双箱叠放，稳稳落在 Pad_Medkit 上）
        PlaceModel("medical_box", "Real_MedicalBox_1", root, new Vector3(4.50f, 0.08f, 5.00f), -12f, 0.22f, addCollider: false);
        PlaceModel("medical_box", "Real_MedicalBox_2", root, new Vector3(4.52f, 0.30f, 4.98f), 18f, 0.20f, addCollider: false);

        // 4.4 军需官柜台左侧无线电台 + 后墙货架工具箱（落在柜台 y=1.16 与货架 y=1.33）
        PlaceModel("vintage_radio_transceiver", "Real_CounterRadio", root, new Vector3(-1.02f, 1.16f, 4.62f), 195f, 0.36f, addCollider: false);
        PlaceModel("metal_toolbox", "Real_ShelfToolbox", root, new Vector3(0.25f, 1.33f, 7.52f), 12f, 0.32f, addCollider: false);

        // 4.5 场地战术掩体：混凝土防撞路障 + 竖直工业油桶 + 军用木箱
        PlaceModel("concrete_road_barrier_02", "Real_Barrier_E1", root, new Vector3(6.8f, 0f, -8.3f), 162f, 1.05f, addCollider: true);
        PlaceModel("concrete_road_barrier_02", "Real_Barrier_W1", root, new Vector3(-4.0f, 0f, -10.0f), 12f, 1.05f, addCollider: true);
        PlaceModel("wooden_military_crate", "Real_YardCrate_1", root, new Vector3(5.6f, 0f, -7.2f), 25f, 0.72f, addCollider: true);
        PlaceModel("Barrel_02", "Real_Barrel_1", root, new Vector3(8.5f, 0f, -8.8f), 0f, 0.95f, addCollider: true, pitch: -90f);
        PlaceModel("Barrel_02", "Real_Barrel_2", root, new Vector3(11.8f, 0f, 7.1f), 40f, 0.95f, addCollider: true, pitch: -90f);
        PlaceModel("Barrel_02", "Real_Barrel_3", root, new Vector3(12.65f, 0f, 7.2f), 115f, 0.95f, addCollider: true, pitch: -90f);

        // 4.6 东侧前哨便携发电机（提升基地场景叙事感）
        PlaceModel("portable_generator", "Real_Generator", root, new Vector3(15.2f, 0f, -4.0f), -90f, 1.10f, addCollider: true);

        // 4.7 军械库内部军用木箱 + 工具箱（打开门即可见）
        PlaceModel("wooden_military_crate", "Real_ArmoryCrate_1", root, new Vector3(12.5f, 0f, 10.0f), 5f, 0.78f, addCollider: false);
        PlaceModel("wooden_military_crate", "Real_ArmoryCrate_2", root, new Vector3(16.0f, 0f, 10.0f), 85f, 0.78f, addCollider: false);
        PlaceModel("ammo_box", "Real_ArmoryAmmo", root, new Vector3(12.5f, 0.78f, 10.0f), 20f, 0.44f, addCollider: false);
        PlaceModel("metal_toolbox", "Real_ArmoryToolbox", root, new Vector3(16.0f, 0.78f, 10.0f), -30f, 0.32f, addCollider: false);

        // 4.8 恢复干净简洁的棚顶 LED 灯条（mounted_fluorescent_lights 含 7 组并排样板灯，不直接整包挂棚顶）
        ShowVisualMesh("CanopyLightBar");
        ShowVisualMesh("RangeLightBar");
    }

    static void ShowVisualMesh(string goName)
    {
        var go = GameObject.Find(goName);
        if (go == null) return;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            r.enabled = true;
    }

    static void HideVisualMesh(string goName)
    {
        var go = GameObject.Find(goName);
        if (go == null) return;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            r.enabled = false;
    }

    static GameObject PlaceModel(string modelFolder, string instanceName, Transform parent, Vector3 groundPos, float yaw, float targetHeight, bool addCollider, float pitch = 0f)
    {
        var go = InstantiatePolyHavenModel(modelFolder, instanceName, parent, yaw, targetHeight, pitch);
        if (go == null) return null;

        // 自动接地：把渲染包围盒最低点精确对齐 groundPos.y
        var b = CalcWorldBounds(go);
        go.transform.position += new Vector3(groundPos.x - b.center.x, groundPos.y - b.min.y, groundPos.z - b.center.z);

        if (addCollider)
        {
            b = CalcWorldBounds(go);
            var col = go.AddComponent<BoxCollider>();
            col.center = go.transform.InverseTransformPoint(b.center);
            col.size = new Vector3(
                b.size.x / Mathf.Max(0.001f, go.transform.lossyScale.x),
                b.size.y / Mathf.Max(0.001f, go.transform.lossyScale.y),
                b.size.z / Mathf.Max(0.001f, go.transform.lossyScale.z));
        }
        Debug.Log($"[RealAssets] Placed {instanceName} ({modelFolder}) size={CalcWorldBounds(go).size}");
        return go;
    }

    static GameObject PlaceCeilingModel(string modelFolder, string instanceName, Transform parent, Vector3 ceilingPos, float yaw, float targetHeight)
    {
        var go = InstantiatePolyHavenModel(modelFolder, instanceName, parent, yaw, targetHeight);
        if (go == null) return null;
        var b = CalcWorldBounds(go);
        go.transform.position += new Vector3(ceilingPos.x - b.center.x, ceilingPos.y - b.max.y, ceilingPos.z - b.center.z);
        return go;
    }

    static GameObject InstantiatePolyHavenModel(string modelFolder, string instanceName, Transform parent, float yaw, float targetHeight, float pitch = 0f)
    {
        string dir = $"{PhRoot}/Models/{modelFolder}";
        if (!Directory.Exists(dir)) { Debug.LogWarning($"[RealAssets] Missing dir: {dir}"); return null; }
        var fbxFile = Directory.GetFiles(dir, "*.fbx").FirstOrDefault();
        if (fbxFile == null) { Debug.LogWarning($"[RealAssets] Missing fbx in {dir}"); return null; }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxFile.Replace('\\', '/'));
        if (prefab == null) { Debug.LogWarning($"[RealAssets] Cannot load prefab {fbxFile}"); return null; }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = instanceName;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(pitch, yaw, 0f));

        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);

        // 绑定干净的 URP Lit PBR 材质，杜绝紫红 Shader 错配
        var mat = BuildUrpMaterialForModel(modelFolder, $"{dir}/textures");
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
        }

        if (targetHeight > 0f)
        {
            var b = CalcWorldBounds(go);
            if (b.size.y > 0.0001f)
                go.transform.localScale *= targetHeight / b.size.y;
        }
        return go;
    }

    static Material BuildUrpMaterialForModel(string modelFolder, string texDir)
    {
        string matPath = $"{PhMatDir}/PH_{modelFolder}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, matPath);
        }

        // 优先匹配主贴图（避免匹配到 accessories 子贴图）
        Texture2D diff = FindPrimaryTex(texDir, modelFolder, "_diff_");
        Texture2D nor = FindPrimaryTex(texDir, modelFolder, "_nor_gl");
        Texture2D emi = FindTex(texDir, "_emission_");

        if (diff != null) m.SetTexture("_BaseMap", diff);
        m.SetColor("_BaseColor", Color.white);
        if (nor != null)
        {
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_BumpMap", nor);
            m.SetFloat("_BumpScale", 0.9f);
        }

        bool isMetal = modelFolder.Contains("Barrel") || modelFolder.Contains("metal") ||
                       modelFolder.Contains("ammo") || modelFolder.Contains("generator") ||
                       modelFolder.Contains("radio") || modelFolder.Contains("fluorescent");
        m.SetFloat("_Metallic", isMetal ? 0.35f : 0.05f);
        m.SetFloat("_Smoothness", isMetal ? 0.42f : 0.25f);

        if (emi != null)
        {
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", emi);
            m.SetColor("_EmissionColor", new Color(2.8f, 2.7f, 2.4f));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D FindPrimaryTex(string dir, string modelName, string token)
    {
        if (!Directory.Exists(dir)) return null;
        var files = Directory.GetFiles(dir)
            .Where(f => !f.EndsWith(".meta") && Path.GetFileName(f).IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
            .OrderBy(f => Path.GetFileName(f).Contains("accessories") ? 1 : 0)
            .ThenBy(f => Path.GetFileName(f).Length)
            .ToList();
        return files.Count == 0 ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(files[0].Replace('\\', '/'));
    }

    static Bounds CalcWorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    // =========================================================================
    // 5. 重拍 4 张文档预览图（含军械库内景与近景）
    // =========================================================================
    static void CaptureScreenshots()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/img"));
        Directory.CreateDirectory(dir);
        var go = new GameObject("_ShotCam");
        var cam = go.AddComponent<Camera>();
        var uacd = go.AddComponent<UniversalAdditionalCameraData>();
        uacd.renderPostProcessing = true;
        uacd.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.17f, 0.20f);
        cam.orthographic = true; cam.orthographicSize = 20.5f;
        go.transform.SetPositionAndRotation(new Vector3(0, 40, 0), Quaternion.Euler(90, 0, 0));
        Shot(cam, Path.Combine(dir, "whitebox_top.png"), 1200, 1200);

        cam.clearFlags = CameraClearFlags.Skybox;
        cam.orthographic = false; cam.fieldOfView = 60;
        go.transform.position = new Vector3(0, 1.7f, -14);
        go.transform.LookAt(new Vector3(0, 1.5f, 6));
        Shot(cam, Path.Combine(dir, "whitebox_spawn.png"), 1600, 900);

        go.transform.position = new Vector3(-15, 16, -22);
        go.transform.LookAt(new Vector3(2, 0, 4));
        Shot(cam, Path.Combine(dir, "whitebox_overview.png"), 1600, 900);

        go.transform.position = new Vector3(-2.8f, 1.85f, 0.6f);
        go.transform.LookAt(new Vector3(0.2f, 1.35f, 5.5f));
        Shot(cam, Path.Combine(dir, "whitebox_npc_closeup.png"), 1600, 900);

        UnityEngine.Object.DestroyImmediate(go);
    }

    static void Shot(Camera cam, string path, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
    }
}
