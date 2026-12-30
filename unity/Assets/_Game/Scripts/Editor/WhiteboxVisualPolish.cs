using System;
using System.IO;
using FPSDemo.View;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 白盒美术深化脚本（纯视觉，不触碰任何玩法/AI逻辑代码，不改对象名、碰撞体与 NavMesh）。
/// 包含：无缝原型贴图、建筑轮廓（墙柱/压顶/四角灯塔/补给站雨棚/军械库屋顶与枪架展示/靶场遮阳棚与分道）、
/// 地面战术标线、远景山脉天际线、风格化军需官角色白盒、门状态灯、名牌 Billboard、URP 后处理与光照。
/// 可通过菜单 Tools/Whitebox/Apply Visual Polish 幂等重跑。
/// </summary>
public static class WhiteboxVisualPolish
{
    const string ScenePath = "Assets/_Game/Scenes/NPCDemo.unity";
    const string MatDir = "Assets/_Game/Art/Whitebox";
    const string TexDir = "Assets/_Game/Art/Whitebox/Textures";
    const string BlasterAPath = "Assets/_Game/Art/Weapons/blaster-a.obj";
    const string BlasterFPath = "Assets/_Game/Art/Weapons/blaster-f.obj";
    const int IgnoreRaycastLayer = 2;

    [MenuItem("Tools/Whitebox/Apply Visual Polish")]
    public static void ApplyFromMenu() => ApplyToScene(openSceneIfNeeded: false);

    public static void ApplyFromCommandLine()
    {
        try { ApplyToScene(openSceneIfNeeded: true); }
        catch (Exception e) { Debug.LogError("[WhiteboxPolish] FAILED: " + e); EditorApplication.Exit(1); }
    }

    static void ApplyToScene(bool openSceneIfNeeded)
    {
        if (openSceneIfNeeded)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Directory.CreateDirectory(MatDir);
        Directory.CreateDirectory(TexDir);

        GenerateAllTextures();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        ConfigureTextureImporters();

        UpdateMaterials();
        AssignOuterWallMaterials();
        BuildArtDetails();
        BuildDoorStatusIndicator();
        UpgradeQuartermasterVisual();
        SetupSignsPolish();
        SetupLightingAndPostProcessing();

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        CaptureScreenshots();
        Debug.Log("[WhiteboxPolish] OK");
    }

    // =========================================================================
    // 1. 生成无缝原型与功能贴图
    // =========================================================================
    static void GenerateAllTextures()
    {
        SavePng("WB_Ground_Grid.png", MakeGroundGrid(512));
        SavePng("WB_Wall_Grid.png", MakeWallGrid(512));
        SavePng("WB_Barrier_Stripe.png", MakeHazardStripe(512));
        SavePng("WB_Door_Panel.png", MakeDoorPanel(512));
        SavePng("WB_Target_Bullseye.png", MakeTargetBullseye(512));
        SavePng("WB_Wood_Plank.png", MakeWoodPlank(512));
        SavePng("WB_Metal_Panel.png", MakeMetalPanel(512));
    }

    static void SavePng(string fileName, Texture2D tex)
    {
        File.WriteAllBytes(Path.Combine(TexDir, fileName), tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    static void ConfigureTextureImporters()
    {
        foreach (var file in Directory.GetFiles(TexDir, "*.png"))
        {
            string assetPath = file.Replace('\\', '/');
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) continue;
            bool isRepeat = !assetPath.Contains("Door_Panel") && !assetPath.Contains("Target_Bullseye");
            imp.wrapMode = isRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 8;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
        }
    }

    static Texture2D MakeGroundGrid(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGB24, false);
        var baseA = new Color(0.35f, 0.38f, 0.42f);
        var baseB = new Color(0.33f, 0.36f, 0.40f);
        var subLine = new Color(0.41f, 0.44f, 0.48f);
        var majorLine = new Color(0.50f, 0.54f, 0.59f);
        int half = s / 2;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                bool checker = (x < half) ^ (y < half);
                Color c = checker ? baseA : baseB;
                float n = (Hash(x, y) - 0.5f) * 0.025f;
                c = new Color(c.r + n, c.g + n, c.b + n);
                int mx = x % half, my = y % half;
                if (mx < 3 || mx >= half - 3 || my < 3 || my >= half - 3) c = majorLine;
                else if (Mathf.Abs(mx - half / 2) <= 1 || Mathf.Abs(my - half / 2) <= 1) c = subLine;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    static Texture2D MakeWallGrid(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGB24, false);
        var wall = new Color(0.75f, 0.76f, 0.77f);
        var seam = new Color(0.60f, 0.62f, 0.65f);
        var baseboard = new Color(0.28f, 0.31f, 0.35f);
        var trim = new Color(0.48f, 0.51f, 0.55f);
        int cell = s / 3;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float v = (float)y / s;
                Color c = v < 0.11f ? baseboard : (v > 0.95f ? trim : wall);
                float n = (Hash(x, y) - 0.5f) * 0.022f;
                c = new Color(c.r + n, c.g + n, c.b + n);
                if (v >= 0.11f && v <= 0.95f)
                {
                    if (x % cell < 2 || y % cell < 2) c = seam;
                    if (Mathf.Abs(v - 0.115f) < 0.008f) c = trim;
                }
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    static Texture2D MakeHazardStripe(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGB24, false);
        var yellow = new Color(0.88f, 0.72f, 0.15f);
        var dark = new Color(0.15f, 0.17f, 0.20f);
        var topBand = new Color(0.94f, 0.78f, 0.20f);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float v = (float)y / s;
                Color c = v > 0.86f ? topBand : (v < 0.12f ? dark : ((((x + y) / 48) % 2 == 0) ? yellow : dark));
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    static Texture2D MakeDoorPanel(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGB24, false);
        var panel = new Color(0.84f, 0.45f, 0.12f);
        var inset = new Color(0.75f, 0.39f, 0.10f);
        var frame = new Color(0.20f, 0.22f, 0.25f);
        var dark = new Color(0.14f, 0.15f, 0.18f);
        var stripe = new Color(0.90f, 0.74f, 0.18f);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = (float)x / s, v = (float)y / s;
                bool border = u < 0.07f || u > 0.93f || v < 0.04f || v > 0.95f;
                Color c = border ? frame : panel;
                if (!border)
                {
                    if (v < 0.12f) c = (((x + y) / 28) % 2 == 0) ? stripe : dark;
                    else if (Mathf.Abs(v - 0.52f) < 0.015f || Mathf.Abs(v - 0.125f) < 0.008f) c = frame;
                    else if (u > 0.14f && u < 0.86f && ((v > 0.58f && v < 0.88f) || (v > 0.18f && v < 0.46f))) c = inset;
                    else if (u > 0.80f && u < 0.90f && v > 0.43f && v < 0.51f) c = dark;
                }
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    static Texture2D MakeTargetBullseye(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGB24, false);
        var board = new Color(0.94f, 0.92f, 0.87f);
        var borderCol = new Color(0.22f, 0.24f, 0.28f);
        var red = new Color(0.82f, 0.18f, 0.16f);
        var ringDark = new Color(0.18f, 0.20f, 0.24f);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = (float)x / s, v = (float)y / s;
                if (u < 0.04f || u > 0.96f || v < 0.02f || v > 0.98f)
                { tex.SetPixel(x, y, borderCol); continue; }
                float dx = (u - 0.5f) * 0.9f;
                float dy = (v - 0.62f) * 2.0f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                Color c = board;
                if (r < 0.07f) c = red;
                else if (r < 0.14f) c = board;
                else if (r < 0.21f) c = red;
                else if (r < 0.29f) c = board;
                else if (r < 0.37f) c = ringDark;
                if (r < 0.37f && r > 0.07f && (Mathf.Abs(dx) < 0.006f || Mathf.Abs(dy) < 0.006f))
                    c = new Color(0.55f, 0.55f, 0.55f);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    static Texture2D MakeWoodPlank(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGB24, false);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int plank = y / (s / 4);
                float grain = Mathf.Sin(x * 0.05f + plank * 1.7f) * 0.025f + (Hash(x / 4, y) - 0.5f) * 0.03f;
                Color c = new Color(0.54f + grain, 0.36f + grain * 0.7f, 0.21f + grain * 0.5f);
                if (y % (s / 4) < 3) c *= 0.65f;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    static Texture2D MakeMetalPanel(int s)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGB24, false);
        var baseC = new Color(0.24f, 0.26f, 0.30f);
        var seam = new Color(0.17f, 0.19f, 0.22f);
        var bolt = new Color(0.38f, 0.40f, 0.44f);
        int cell = s / 2;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float n = (Hash(x, y) - 0.5f) * 0.02f;
                Color c = new Color(baseC.r + n, baseC.g + n, baseC.b + n);
                int mx = x % cell, my = y % cell;
                if (mx < 3 || my < 3) c = seam;
                else if ((mx == 14 || mx == cell - 14) && (my == 14 || my == cell - 14)) c = bolt;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    static float Hash(int x, int y)
    {
        int n = x * 374761393 + y * 668265263;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7fffffff) / (float)0x7fffffff;
    }

    // =========================================================================
    // 2. 材质库（全部标准 URP/Lit）
    // =========================================================================
    static void UpdateMaterials()
    {
        SetMat("WB_Ground", "WB_Ground_Grid.png", Color.white, new Vector2(20, 20), 0.16f, 0.0f);
        SetMat("WB_Wall", "WB_Wall_Grid.png", Color.white, new Vector2(2, 1), 0.15f, 0.0f);
        SetMat("WB_Wall_Mid", "WB_Wall_Grid.png", Color.white, new Vector2(3, 1), 0.15f, 0.0f);
        SetMat("WB_Wall_Outer", "WB_Wall_Grid.png", Color.white, new Vector2(12, 1), 0.15f, 0.0f);
        SetMat("WB_Barrier", "WB_Barrier_Stripe.png", Color.white, new Vector2(5, 1), 0.22f, 0.0f);
        SetMat("WB_Door", "WB_Door_Panel.png", Color.white, Vector2.one, 0.35f, 0.25f);
        SetMat("WB_Target", "WB_Target_Bullseye.png", Color.white, Vector2.one, 0.14f, 0.0f);
        SetMat("WB_Wood", "WB_Wood_Plank.png", Color.white, new Vector2(2, 1), 0.22f, 0.0f);
        SetMat("WB_Metal", "WB_Metal_Panel.png", Color.white, new Vector2(2, 2), 0.42f, 0.55f);

        SetSolidMat("WB_SteelDark", new Color(0.18f, 0.20f, 0.24f), 0.24f, 0.45f);
        SetSolidMat("WB_ConcreteTrim", new Color(0.48f, 0.50f, 0.54f), 0.16f, 0.0f);
        SetSolidMat("WB_Walkway", new Color(0.24f, 0.27f, 0.31f), 0.14f, 0.0f);
        SetSolidMat("WB_LineAmber", new Color(0.86f, 0.64f, 0.18f), 0.20f, 0.0f);
        SetSolidMat("WB_LineWhite", new Color(0.82f, 0.84f, 0.86f), 0.18f, 0.0f);
        SetSolidMat("WB_AccentOlive", new Color(0.32f, 0.38f, 0.28f), 0.22f, 0.05f);
        SetSolidMat("WB_AccentRed", new Color(0.76f, 0.20f, 0.18f), 0.25f, 0.0f);
        SetSolidMat("WB_ArmorNavy", new Color(0.18f, 0.25f, 0.38f), 0.30f, 0.15f);
        SetSolidMat("WB_ArmorOlive", new Color(0.27f, 0.34f, 0.26f), 0.26f, 0.10f);
        SetSolidMat("WB_ArmorTrim", new Color(0.82f, 0.56f, 0.16f), 0.38f, 0.35f);
        SetSolidMat("WB_Skin", new Color(0.82f, 0.68f, 0.58f), 0.20f, 0.0f);
        SetSolidMat("WB_DistantTerrain", new Color(0.38f, 0.43f, 0.46f), 0.08f, 0.0f);
        SetSolidMat("WB_DistantHill", new Color(0.42f, 0.48f, 0.54f), 0.06f, 0.0f);

        SetEmissiveMat("WB_Light_Red", new Color(0.95f, 0.16f, 0.14f), new Color(2.8f, 0.22f, 0.16f));
        SetEmissiveMat("WB_Light_Green", new Color(0.16f, 0.92f, 0.30f), new Color(0.22f, 2.5f, 0.45f));
        SetEmissiveMat("WB_Light_Warm", new Color(1.0f, 0.94f, 0.80f), new Color(2.4f, 2.1f, 1.55f));
        SetEmissiveMat("WB_Light_Cyan", new Color(0.25f, 0.88f, 0.98f), new Color(0.35f, 2.2f, 2.6f));
    }

    static Material LoadOrCreateMat(string name)
    {
        string path = $"{MatDir}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static void SetMat(string matName, string texFile, Color tint, Vector2 tiling, float smoothness, float metallic)
    {
        var m = LoadOrCreateMat(matName);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{texFile}");
        m.SetTexture("_BaseMap", tex);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
    }

    static void SetSolidMat(string matName, Color color, float smoothness, float metallic)
    {
        var m = LoadOrCreateMat(matName);
        m.SetTexture("_BaseMap", null);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(m);
    }

    static void SetEmissiveMat(string matName, Color baseColor, Color emissionHdr)
    {
        var m = LoadOrCreateMat(matName);
        m.SetTexture("_BaseMap", null);
        m.SetColor("_BaseColor", baseColor);
        m.SetFloat("_Smoothness", 0.65f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emissionHdr);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
    }

    static void AssignOuterWallMaterials()
    {
        var outerMat = LoadOrCreateMat("WB_Wall_Outer");
        var midMat = LoadOrCreateMat("WB_Wall_Mid");
        foreach (var n in new[] { "Wall_N", "Wall_S", "Wall_E", "Wall_W" }) AssignMat(n, outerMat);
        foreach (var n in new[] { "Armory_S", "Stall_Back" }) AssignMat(n, midMat);
    }

    static void AssignMat(string goName, Material mat)
    {
        var go = GameObject.Find(goName);
        if (go != null && go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
    }

    // =========================================================================
    // 3. 场景美术细节（全部放在 Map_Whitebox/Art_Details，纯视觉无碰撞不干扰 NavMesh）
    // =========================================================================
    static void BuildArtDetails()
    {
        var map = GameObject.Find("Map_Whitebox");
        if (map == null) throw new Exception("找不到 Map_Whitebox");
        var old = map.transform.Find("Art_Details");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        var root = new GameObject("Art_Details").transform;
        root.SetParent(map.transform, false);

        BuildPerimeterArchitecture(root);
        BuildCornerFloodlights(root);
        BuildSupplyStationDetails(root);
        BuildArmoryDetails(root);
        BuildShootingRangeDetails(root);
        BuildFloorMarkings(root);
        BuildSupplyPads(root);
        BuildDistantBackdrop(root);
    }

    // 围墙压顶 + 每 6m 一根建筑立柱
    static void BuildPerimeterArchitecture(Transform root)
    {
        var g = Group("Perimeter_Arch", root);
        DecoBox("Cap_N", g, new Vector3(0, 3.08f, 18), new Vector3(36.7f, 0.16f, 0.56f), "WB_ConcreteTrim");
        DecoBox("Cap_S", g, new Vector3(0, 3.08f, -18), new Vector3(36.7f, 0.16f, 0.56f), "WB_ConcreteTrim");
        DecoBox("Cap_E", g, new Vector3(18, 3.08f, 0), new Vector3(0.56f, 0.16f, 36.2f), "WB_ConcreteTrim");
        DecoBox("Cap_W", g, new Vector3(-18, 3.08f, 0), new Vector3(0.56f, 0.16f, 36.2f), "WB_ConcreteTrim");

        for (int pos = -18; pos <= 18; pos += 6)
        {
            DecoBox($"Col_N_{pos}", g, new Vector3(pos, 1.55f, 17.95f), new Vector3(0.55f, 3.16f, 0.58f), "WB_ConcreteTrim");
            DecoBox($"Col_S_{pos}", g, new Vector3(pos, 1.55f, -17.95f), new Vector3(0.55f, 3.16f, 0.58f), "WB_ConcreteTrim");
            if (Mathf.Abs(pos) < 18)
            {
                DecoBox($"Col_E_{pos}", g, new Vector3(17.95f, 1.55f, pos), new Vector3(0.58f, 3.16f, 0.55f), "WB_ConcreteTrim");
                DecoBox($"Col_W_{pos}", g, new Vector3(-17.95f, 1.55f, pos), new Vector3(0.58f, 3.16f, 0.55f), "WB_ConcreteTrim");
            }
        }
    }

    // 四角照明灯塔（拉升天际线轮廓）
    static void BuildCornerFloodlights(Transform root)
    {
        var g = Group("Floodlights", root);
        var corners = new[]
        {
            (new Vector3(-17.1f, 0,  17.1f),  135f),
            (new Vector3( 17.1f, 0, -17.1f),  -45f),
            (new Vector3(-17.1f, 0, -17.1f),   45f),
            (new Vector3( 17.1f, 0,  17.1f), -135f),
        };
        for (int i = 0; i < corners.Length; i++)
        {
            var (pos, yaw) = corners[i];
            var tower = new GameObject($"LightTower_{i + 1}").transform;
            tower.SetParent(g, false);
            tower.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));

            DecoBox("Base", tower, new Vector3(0, 0.35f, 0), new Vector3(0.7f, 0.7f, 0.7f), "WB_ConcreteTrim");
            DecoBox("Pole", tower, new Vector3(0, 3.8f, 0), new Vector3(0.20f, 7.2f, 0.20f), "WB_SteelDark");
            DecoBox("CrossBar", tower, new Vector3(0, 7.2f, 0.25f), new Vector3(1.5f, 0.14f, 0.14f), "WB_SteelDark");
            foreach (float sx in new[] { -0.48f, 0.48f })
            {
                var head = DecoBox("LampHead", tower, new Vector3(sx, 7.05f, 0.40f), new Vector3(0.42f, 0.24f, 0.26f), "WB_SteelDark");
                head.transform.localRotation = Quaternion.Euler(28f, 0, 0);
                var bulb = DecoBox("Bulb", head.transform, new Vector3(0, 0, 0.52f), new Vector3(0.84f, 0.65f, 0.08f), "WB_Light_Warm");
                bulb.layer = IgnoreRaycastLayer;
            }
        }
    }

    // 补给站雨棚、柜台终端、后墙货架与暖光照明
    static void BuildSupplyStationDetails(Transform root)
    {
        var g = Group("Stall_Details", root);
        // 钢结构雨棚 + 前撑柱 + 顶部灯箱
        var roof = DecoBox("CanopyRoof", g, new Vector3(0, 3.22f, 6.0f), new Vector3(7.2f, 0.18f, 4.7f), "WB_SteelDark");
        roof.transform.localRotation = Quaternion.Euler(-4f, 0, 0);
        DecoBox("CanopyTrimFront", g, new Vector3(0, 3.12f, 3.66f), new Vector3(7.24f, 0.22f, 0.12f), "WB_ArmorTrim");
        DecoBox("Post_FL", g, new Vector3(-3.15f, 1.55f, 4.55f), new Vector3(0.18f, 3.1f, 0.18f), "WB_SteelDark");
        DecoBox("Post_FR", g, new Vector3( 3.15f, 1.55f, 4.55f), new Vector3(0.18f, 3.1f, 0.18f), "WB_SteelDark");
        // 屋顶立式「补给站」招牌（立在雨棚前沿上方，彻底避免与棚内「军需官」名牌重叠）
        DecoBox("RoofSign_PostL", g, new Vector3(-1.35f, 3.45f, 3.78f), new Vector3(0.10f, 0.55f, 0.10f), "WB_SteelDark");
        DecoBox("RoofSign_PostR", g, new Vector3( 1.35f, 3.45f, 3.78f), new Vector3(0.10f, 0.55f, 0.10f), "WB_SteelDark");
        DecoBox("RoofSign_Frame", g, new Vector3(0f, 3.82f, 3.78f), new Vector3(3.60f, 0.96f, 0.14f), "WB_ArmorTrim");
        DecoBox("SignPlaque_Stall", g, new Vector3(0f, 3.82f, 3.74f), new Vector3(3.44f, 0.82f, 0.12f), "WB_SteelDark");

        // 棚下 LED 灯条 + 暖色补光
        DecoBox("CanopyLightBar", g, new Vector3(0, 3.06f, 5.2f), new Vector3(4.2f, 0.06f, 0.16f), "WB_Light_Warm");
        AddPointLight("Stall_PointLight", g, new Vector3(0, 2.75f, 5.1f), new Color(1.0f, 0.92f, 0.78f), 2.4f, 10.5f);

        // 柜台台面压边 + 战术终端电脑
        DecoBox("CounterTop", g, new Vector3(0, 1.12f, 4.6f), new Vector3(3.38f, 0.08f, 0.86f), "WB_SteelDark");
        var term = new GameObject("TacticalTerminal").transform;
        term.SetParent(g, false);
        term.SetPositionAndRotation(new Vector3(1.05f, 1.16f, 4.66f), Quaternion.Euler(0, -18f, 0));
        DecoBox("TermBase", term, new Vector3(0, 0.04f, 0), new Vector3(0.56f, 0.08f, 0.36f), "WB_SteelDark");
        var scr = DecoBox("TermMonitor", term, new Vector3(0, 0.28f, 0.10f), new Vector3(0.52f, 0.36f, 0.05f), "WB_SteelDark");
        scr.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
        DecoBox("TermGlow", scr.transform, new Vector3(0, 0, -0.55f), new Vector3(0.88f, 0.80f, 0.08f), "WB_Light_Cyan");

        // 后墙置物架 + 物资小箱
        DecoBox("Shelf_L", g, new Vector3(-2.0f, 1.0f, 7.55f), new Vector3(0.08f, 2.0f, 0.45f), "WB_SteelDark");
        DecoBox("Shelf_R", g, new Vector3( 2.0f, 1.0f, 7.55f), new Vector3(0.08f, 2.0f, 0.45f), "WB_SteelDark");
        foreach (float sy in new[] { 0.65f, 1.30f, 1.95f })
            DecoBox($"ShelfPlank_{sy}", g, new Vector3(0, sy, 7.55f), new Vector3(4.08f, 0.06f, 0.48f), "WB_Metal");
        DecoBox("ShelfBox_1", g, new Vector3(-1.3f, 1.50f, 7.55f), new Vector3(0.55f, 0.34f, 0.34f), "WB_AccentOlive");
        DecoBox("ShelfBox_2", g, new Vector3(-0.6f, 1.48f, 7.55f), new Vector3(0.45f, 0.30f, 0.32f), "WB_AccentOlive");
        DecoBox("ShelfBox_3", g, new Vector3( 1.2f, 1.50f, 7.55f), new Vector3(0.50f, 0.34f, 0.34f), "WB_AccentRed");
    }

    // 军械库屋顶、重型钢门框、室内照明、枪架上展示真实枪械模型
    static void BuildArmoryDetails(Transform root)
    {
        var g = Group("Armory_Details", root);
        DecoBox("ArmoryRoof", g, new Vector3(14.0f, 3.16f, 13.0f), new Vector3(8.5f, 0.28f, 10.5f), "WB_SteelDark");
        DecoBox("ArmoryRim", g, new Vector3(14.0f, 3.34f, 13.0f), new Vector3(8.6f, 0.10f, 10.6f), "WB_ConcreteTrim");
        DecoBox("DoorJamb_S", g, new Vector3(10.0f, 1.25f, 11.92f), new Vector3(0.44f, 2.52f, 0.16f), "WB_SteelDark");
        DecoBox("DoorJamb_N", g, new Vector3(10.0f, 1.25f, 14.08f), new Vector3(0.44f, 2.52f, 0.16f), "WB_SteelDark");
        DecoBox("DoorThreshold", g, new Vector3(10.0f, 0.02f, 13.0f), new Vector3(0.48f, 0.04f, 2.2f), "WB_SteelDark");
        DecoBox("SignPlaque_Armory", g, new Vector3(9.84f, 2.83f, 13.0f), new Vector3(0.05f, 0.38f, 1.45f), "WB_SteelDark");

        // 军械库室内吸顶灯
        DecoBox("ArmoryCeilingLight", g, new Vector3(14.0f, 2.98f, 13.0f), new Vector3(0.4f, 0.08f, 3.2f), "WB_Light_Warm");
        AddPointLight("Armory_PointLight", g, new Vector3(14.0f, 2.65f, 13.0f), new Color(1.0f, 0.94f, 0.84f), 2.8f, 12.0f);

        // 枪架展示 Kenney 枪械模型（纯装饰，删碰撞体）
        var bA = AssetDatabase.LoadAssetAtPath<GameObject>(BlasterAPath);
        var bF = AssetDatabase.LoadAssetAtPath<GameObject>(BlasterFPath);
        if (bA != null)
        {
            MountWeaponProp(bA, g, new Vector3(13.2f, 1.45f, 17.05f), Quaternion.Euler(0, 90, 0), 1.35f);
            MountWeaponProp(bA, g, new Vector3(13.2f, 0.85f, 17.05f), Quaternion.Euler(0, 90, 0), 1.35f);
        }
        if (bF != null)
        {
            MountWeaponProp(bF, g, new Vector3(14.8f, 1.45f, 17.05f), Quaternion.Euler(0, 90, 0), 1.25f);
            MountWeaponProp(bF, g, new Vector3(14.8f, 0.85f, 17.05f), Quaternion.Euler(0, 90, 0), 1.25f);
        }
    }

    static void MountWeaponProp(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, float scale)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, rot);
        go.transform.localScale = Vector3.one * scale;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    }

    // 靶场遮阳棚、3 通道隔板与靶背板
    static void BuildShootingRangeDetails(Transform root)
    {
        var g = Group("Range_Details", root);
        var roof = DecoBox("RangeCanopy", g, new Vector3(-8.4f, 3.12f, -2.0f), new Vector3(2.8f, 0.14f, 11.2f), "WB_SteelDark");
        roof.transform.localRotation = Quaternion.Euler(0, 0, -5f);
        DecoBox("RangeTrim", g, new Vector3(-7.0f, 3.04f, -2.0f), new Vector3(0.10f, 0.18f, 11.24f), "WB_LineAmber");
        foreach (float pz in new[] { -7.2f, -2.0f, 3.2f })
            DecoBox($"RangePost_{pz}", g, new Vector3(-7.2f, 1.52f, pz), new Vector3(0.16f, 3.04f, 0.16f), "WB_SteelDark");
        DecoBox("RangeLightBar", g, new Vector3(-8.3f, 2.98f, -2.0f), new Vector3(0.14f, 0.06f, 7.6f), "WB_Light_Warm");

        // 射击位矮隔板（置于射击线东侧，不挡靶心视线）
        foreach (float dz in new[] { -4.0f, 0.0f })
            DecoBox($"BayDivider_{dz}", g, new Vector3(-8.2f, 0.65f, dz), new Vector3(1.2f, 0.9f, 0.07f), "WB_Metal");

        // 靶子底座 + 西墙防弹背板
        foreach (float tz in new[] { -6f, -2f, 2f })
        {
            DecoBox($"TargetBase_{tz}", g, new Vector3(-16.5f, 0.05f, tz), new Vector3(0.65f, 0.10f, 1.25f), "WB_SteelDark");
            DecoBox($"Backstop_{tz}", g, new Vector3(-17.70f, 1.25f, tz), new Vector3(0.10f, 2.4f, 1.8f), "WB_SteelDark");
        }
        DecoBox("SignPlaque_Range", g, new Vector3(-17.78f, 2.65f, -2.0f), new Vector3(0.05f, 0.72f, 2.2f), "WB_SteelDark");
    }

    // 地面战术导向标线与互动提示地垫（y=0.01，无碰撞）
    static void BuildFloorMarkings(Transform root)
    {
        var g = Group("Floor_Markings", root);
        // 出生点 → 补给站主通道
        FloorQuad("Lane_Main", g, new Vector3(0, 0.01f, -5.0f), new Vector3(3.4f, 0.015f, 16.0f), "WB_Walkway");
        FloorQuad("Lane_Main_L", g, new Vector3(-1.75f, 0.014f, -5.0f), new Vector3(0.10f, 0.015f, 16.0f), "WB_LineAmber");
        FloorQuad("Lane_Main_R", g, new Vector3( 1.75f, 0.014f, -5.0f), new Vector3(0.10f, 0.015f, 16.0f), "WB_LineAmber");

        // 柜台前交互站位区
        FloorQuad("TalkZone_Pad", g, new Vector3(0, 0.012f, 3.1f), new Vector3(3.6f, 0.015f, 1.8f), "WB_Walkway");
        FloorQuad("TalkZone_Bar", g, new Vector3(0, 0.016f, 4.02f), new Vector3(3.6f, 0.015f, 0.12f), "WB_Light_Cyan");

        // 通向军械库支线（从补给站东侧绕行，不穿过柜台）
        FloorQuad("Lane_Armory_S", g, new Vector3(4.6f, 0.01f, 3.1f), new Vector3(5.6f, 0.015f, 1.8f), "WB_Walkway");
        FloorQuad("Lane_Armory_V", g, new Vector3(7.0f, 0.01f, 8.05f), new Vector3(1.8f, 0.015f, 11.7f), "WB_Walkway");
        FloorQuad("Lane_Armory_E", g, new Vector3(8.5f, 0.01f, 13.0f), new Vector3(2.8f, 0.015f, 2.2f), "WB_Walkway");

        // 靶场射击分道白线
        foreach (float lz in new[] { -4.0f, 0.0f })
            FloorQuad($"RangeLine_{lz}", g, new Vector3(-13.0f, 0.012f, lz), new Vector3(7.4f, 0.015f, 0.08f), "WB_LineWhite");
    }

    // 弹药/医疗补给箱托盘与辨识色条
    static void BuildSupplyPads(Transform root)
    {
        var g = Group("Supply_Pads", root);
        // 左侧弹药托盘
        DecoBox("Pad_Ammo", g, new Vector3(-4.5f, 0.04f, 5.0f), new Vector3(1.6f, 0.08f, 2.0f), "WB_SteelDark");
        DecoBox("Accent_Ammo", g, new Vector3(-4.5f, 0.085f, 4.08f), new Vector3(1.5f, 0.02f, 0.14f), "WB_LineAmber");
        // 右侧医疗托盘 + 红十字标记
        DecoBox("Pad_Medkit", g, new Vector3(4.5f, 0.04f, 5.0f), new Vector3(1.6f, 0.08f, 2.0f), "WB_SteelDark");
        DecoBox("Accent_Medkit", g, new Vector3(4.5f, 0.085f, 4.08f), new Vector3(1.5f, 0.02f, 0.14f), "WB_AccentRed");
    }

    // 围墙外远景地形 + 低模折面山脉环 + 远景哨塔（告别悬空虚空感与方块山）
    static void BuildDistantBackdrop(Transform root)
    {
        var g = Group("Distant_Backdrop", root);
        DecoBox("OuterGround", g, new Vector3(0, -0.35f, 0), new Vector3(360f, 0.2f, 360f), "WB_DistantTerrain");

        // 生成一圈低模多棱锥山峰（保存为资源 asset，重启场景不丢失）
        string meshPath = $"{MatDir}/WB_LowPolyMountain.asset";
        AssetDatabase.DeleteAsset(meshPath);
        var mtnMesh = BuildLowPolyPeakMesh();
        AssetDatabase.CreateAsset(mtnMesh, meshPath);
        var hillMat = LoadOrCreateMat("WB_DistantHill");

        var peaks = new[]
        {
            (new Vector3(-78, -0.3f,  88), new Vector3(44, 24, 38),  15f),
            (new Vector3(-28, -0.3f, 104), new Vector3(54, 31, 44), -12f),
            (new Vector3( 26, -0.3f, 108), new Vector3(58, 35, 46),  25f),
            (new Vector3( 82, -0.3f,  86), new Vector3(48, 27, 42), -30f),
            (new Vector3(106, -0.3f,  26), new Vector3(44, 22, 52),  10f),
            (new Vector3(104, -0.3f, -38), new Vector3(46, 25, 50), -18f),
            (new Vector3( 72, -0.3f, -94), new Vector3(50, 26, 44),  22f),
            (new Vector3(  8, -0.3f,-106), new Vector3(56, 29, 46),  -8f),
            (new Vector3(-62, -0.3f, -92), new Vector3(48, 25, 44),  32f),
            (new Vector3(-104,-0.3f, -24), new Vector3(44, 23, 52), -14f),
            (new Vector3(-102,-0.3f,  36), new Vector3(46, 26, 48),  18f),
        };
        for (int i = 0; i < peaks.Length; i++)
        {
            var (pos, scale, yaw) = peaks[i];
            var go = new GameObject($"Mountain_{i + 1}");
            go.transform.SetParent(g, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mtnMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = hillMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // 远景通讯塔（北/东北方向，出生点一眼可见）
        foreach (var tp in new[] { new Vector3(-34, 0, 52), new Vector3(42, 0, 58) })
        {
            var t = new GameObject("DistantTower").transform;
            t.SetParent(g, false);
            t.position = tp;
            DecoBox("Shaft", t, new Vector3(0, 9.5f, 0), new Vector3(1.8f, 19f, 1.8f), "WB_SteelDark");
            DecoBox("Cabin", t, new Vector3(0, 17.5f, 0), new Vector3(3.8f, 2.4f, 3.8f), "WB_ConcreteTrim");
            DecoBox("Antenna", t, new Vector3(0, 22.0f, 0), new Vector3(0.22f, 7.0f, 0.22f), "WB_SteelDark");
            DecoBox("Beacon", t, new Vector3(0, 25.6f, 0), new Vector3(0.45f, 0.45f, 0.45f), "WB_Light_Red");
        }
    }

    // 7 边不规则低模棱锥（硬边法线，呈清晰几何折面山峰）
    static Mesh BuildLowPolyPeakMesh()
    {
        const int sides = 7;
        float[] radii = { 1.0f, 0.85f, 1.15f, 0.90f, 1.08f, 0.82f, 1.05f };
        var verts = new Vector3[sides * 3];
        var tris = new int[sides * 3];
        var apex = new Vector3(0.08f, 1.0f, -0.05f);
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            float a0 = i * Mathf.PI * 2f / sides;
            float a1 = next * Mathf.PI * 2f / sides;
            var v0 = new Vector3(Mathf.Cos(a0) * radii[i], 0f, Mathf.Sin(a0) * radii[i]);
            var v1 = new Vector3(Mathf.Cos(a1) * radii[next], 0f, Mathf.Sin(a1) * radii[next]);
            int b = i * 3;
            verts[b] = apex; verts[b + 1] = v1; verts[b + 2] = v0;
            tris[b] = b; tris[b + 1] = b + 1; tris[b + 2] = b + 2;
        }
        var m = new Mesh { name = "WB_LowPolyMountain", vertices = verts, triangles = tris };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // =========================================================================
    // 4. 军械库门状态灯（保留 DoorStatusLight 公开接口）
    // =========================================================================
    static void BuildDoorStatusIndicator()
    {
        var old = GameObject.Find("Door_armory_Indicator");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);

        var root = new GameObject("Door_armory_Indicator");
        root.transform.position = new Vector3(9.78f, 2.53f, 13f);

        var housing = DecoBox("Housing", root.transform, Vector3.zero, new Vector3(0.12f, 0.20f, 0.92f), "WB_SteelDark");
        housing.layer = IgnoreRaycastLayer;

        var lamp = DecoBox("Lamp", root.transform, new Vector3(-0.055f, 0f, 0f), new Vector3(0.04f, 0.10f, 0.76f), "WB_Light_Red");
        lamp.layer = IgnoreRaycastLayer;

        var redMat = LoadOrCreateMat("WB_Light_Red");
        var greenMat = LoadOrCreateMat("WB_Light_Green");
        var comp = root.AddComponent<DoorStatusLight>();
        var so = new SerializedObject(comp);
        so.FindProperty("m_lampRenderer").objectReferenceValue = lamp.GetComponent<Renderer>();
        so.FindProperty("m_lockedMaterial").objectReferenceValue = redMat;
        so.FindProperty("m_unlockedMaterial").objectReferenceValue = greenMat;
        so.FindProperty("m_isUnlocked").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // =========================================================================
    // 5. 风格化军需官角色（只改视觉子物体，不动根碰撞体与 NavMeshAgent）
    // =========================================================================
    static void UpgradeQuartermasterVisual()
    {
        var npc = GameObject.Find("NPC_quartermaster");
        if (npc == null) return;

        // 移除旧的纯蓝胶囊与旧面罩
        foreach (var childName in new[] { "Body", "Visor" })
        {
            var old = npc.transform.Find(childName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }

        // 在 NPC 局部坐标系下建造（正面朝 +Z，NPC 根节点已转 180° 所以正对南方玩家）
        var body = new GameObject("Body").transform;
        body.SetParent(npc.transform, false);

        // 靴子 + 裤腿
        DecoBox("Boot_L", body, new Vector3(-0.14f, 0.12f, 0.03f), new Vector3(0.18f, 0.24f, 0.28f), "WB_SteelDark");
        DecoBox("Boot_R", body, new Vector3( 0.14f, 0.12f, 0.03f), new Vector3(0.18f, 0.24f, 0.28f), "WB_SteelDark");
        DecoBox("Leg_L", body, new Vector3(-0.14f, 0.52f, 0f), new Vector3(0.18f, 0.58f, 0.20f), "WB_ArmorNavy");
        DecoBox("Leg_R", body, new Vector3( 0.14f, 0.52f, 0f), new Vector3(0.18f, 0.58f, 0.20f), "WB_ArmorNavy");

        // 腰带 + 战术胸甲躯干 + 胸袋
        DecoBox("Belt", body, new Vector3(0, 0.84f, 0f), new Vector3(0.50f, 0.10f, 0.30f), "WB_SteelDark");
        DecoBox("Torso", body, new Vector3(0, 1.18f, 0f), new Vector3(0.52f, 0.60f, 0.30f), "WB_ArmorOlive");
        DecoBox("ChestPlate", body, new Vector3(0, 1.24f, 0.16f), new Vector3(0.38f, 0.34f, 0.07f), "WB_SteelDark");
        DecoBox("ChestBadge", body, new Vector3(-0.10f, 1.32f, 0.20f), new Vector3(0.10f, 0.06f, 0.02f), "WB_ArmorTrim");
        DecoBox("Backpack", body, new Vector3(0, 1.22f, -0.21f), new Vector3(0.38f, 0.44f, 0.16f), "WB_SteelDark");
        DecoBox("RadioAntenna", body, new Vector3(0.16f, 1.66f, -0.20f), new Vector3(0.025f, 0.50f, 0.025f), "WB_SteelDark");

        // 肩甲 + 双臂
        DecoBox("Shoulder_L", body, new Vector3(-0.34f, 1.38f, 0f), new Vector3(0.18f, 0.16f, 0.24f), "WB_ArmorTrim");
        DecoBox("Shoulder_R", body, new Vector3( 0.34f, 1.38f, 0f), new Vector3(0.18f, 0.16f, 0.24f), "WB_ArmorTrim");
        DecoBox("Arm_L", body, new Vector3(-0.35f, 1.05f, 0.02f), new Vector3(0.15f, 0.52f, 0.17f), "WB_ArmorNavy");
        DecoBox("Arm_R", body, new Vector3( 0.35f, 1.05f, 0.02f), new Vector3(0.15f, 0.52f, 0.17f), "WB_ArmorNavy");

        // 头部 + 战术头盔 + 发光青色护目镜
        DecoBox("Neck", body, new Vector3(0, 1.52f, 0f), new Vector3(0.14f, 0.10f, 0.14f), "WB_Skin");
        DecoBox("Head", body, new Vector3(0, 1.68f, 0f), new Vector3(0.28f, 0.28f, 0.28f), "WB_Skin");
        DecoBox("Helmet", body, new Vector3(0, 1.78f, -0.01f), new Vector3(0.34f, 0.20f, 0.35f), "WB_SteelDark");
        DecoBox("HelmetBrim", body, new Vector3(0, 1.74f, 0.16f), new Vector3(0.32f, 0.04f, 0.08f), "WB_ArmorTrim");
        DecoBox("Goggles", body, new Vector3(0, 1.68f, 0.145f), new Vector3(0.24f, 0.075f, 0.04f), "WB_Light_Cyan");

        // 名牌高度与 Billboard
        var label = npc.transform.Find("Label");
        if (label != null)
        {
            label.localPosition = new Vector3(0f, 2.22f, 0f);
            label.rotation = Quaternion.identity;
            if (label.GetComponent<BillboardLabel>() == null)
                label.gameObject.AddComponent<BillboardLabel>();
        }
    }

    // =========================================================================
    // 6. 标牌文字配色与位置微调（高对比度白/琥珀字配深钢底板）
    // =========================================================================
    static void SetupSignsPolish()
    {
        TuneSign("Sign_Stall", new Vector3(0f, 3.82f, 3.66f), 6.0f, new Color(0.98f, 0.96f, 0.90f));
        TuneSign("Sign_Armory", new Vector3(9.79f, 2.83f, 13f), 3.4f, new Color(0.98f, 0.85f, 0.45f));
        TuneSign("Sign_Range", new Vector3(-17.73f, 2.65f, -2f), 5.0f, new Color(0.98f, 0.96f, 0.90f));
        TuneSign("Sign_Ammo", new Vector3(-4.5f, 1.35f, 5f), 2.8f, new Color(1.0f, 0.88f, 0.45f));
        TuneSign("Sign_Medkit", new Vector3(4.5f, 1.35f, 5f), 2.8f, new Color(1.0f, 0.72f, 0.72f));
    }

    static void TuneSign(string name, Vector3 pos, float size, Color color)
    {
        var go = GameObject.Find(name);
        if (go == null) return;
        go.transform.position = pos;
        if (go.TryGetComponent<TextMeshPro>(out var tmp))
        {
            tmp.fontSize = size;
            tmp.color = color;
        }
    }

    // =========================================================================
    // 7. 光照、蓝天天空盒、大气雾与 URP 后处理（ACES + Bloom + FXAA）
    // =========================================================================
    static void SetupLightingAndPostProcessing()
    {
        string skyPath = $"{MatDir}/WB_Skybox.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(sky, skyPath);
        }
        sky.SetFloat("_SunSize", 0.045f);
        sky.SetFloat("_AtmosphereThickness", 0.95f);
        sky.SetColor("_SkyTint", new Color(0.42f, 0.60f, 0.86f));
        sky.SetColor("_GroundColor", new Color(0.36f, 0.40f, 0.44f));
        sky.SetFloat("_Exposure", 1.15f);
        EditorUtility.SetDirty(sky);

        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.66f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.56f, 0.58f, 0.60f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.30f, 0.33f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.68f, 0.78f, 0.88f);
        RenderSettings.fogStartDistance = 42f;
        RenderSettings.fogEndDistance = 175f;

        var dirLight = UnityEngine.Object.FindFirstObjectByType<Light>();
        if (dirLight != null && dirLight.type == LightType.Directional)
        {
            dirLight.transform.rotation = Quaternion.Euler(44f, -36f, 0f);
            dirLight.color = new Color(1.0f, 0.96f, 0.90f);
            dirLight.intensity = 1.30f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.68f;
            RenderSettings.sun = dirLight;
        }

        // URP 后处理 Profile（ACES 色调映射 + 柔和泛光 + 轻微暗角）
        string profPath = $"{MatDir}/WB_PostProfile.asset";
        AssetDatabase.DeleteAsset(profPath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, profPath);

        var tone = profile.Add<Tonemapping>(true);
        tone.mode.overrideState = true;
        tone.mode.value = TonemappingMode.ACES;

        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.overrideState = true; bloom.threshold.value = 1.05f;
        bloom.intensity.overrideState = true; bloom.intensity.value = 0.32f;
        bloom.scatter.overrideState = true; bloom.scatter.value = 0.62f;

        var colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.postExposure.overrideState = true; colorAdj.postExposure.value = 0.08f;
        colorAdj.contrast.overrideState = true; colorAdj.contrast.value = 8f;
        colorAdj.saturation.overrideState = true; colorAdj.saturation.value = 8f;

        var vig = profile.Add<Vignette>(true);
        vig.intensity.overrideState = true; vig.intensity.value = 0.16f;
        vig.smoothness.overrideState = true; vig.smoothness.value = 0.45f;
        EditorUtility.SetDirty(profile);

        var oldVol = GameObject.Find("PostProcessVolume");
        if (oldVol != null) UnityEngine.Object.DestroyImmediate(oldVol);
        var volGo = new GameObject("PostProcessVolume");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;

        // 主相机开启后处理与 FXAA 抗锯齿
        var mainCam = Camera.main;
        if (mainCam != null && mainCam.TryGetComponent<UniversalAdditionalCameraData>(out var uacd))
        {
            uacd.renderPostProcessing = true;
            uacd.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            EditorUtility.SetDirty(uacd);
        }
    }

    // =========================================================================
    // 8. 重拍文档截图（带后处理与抗锯齿）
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

        // 补给站与军需官近景
        go.transform.position = new Vector3(-2.6f, 1.85f, 0.8f);
        go.transform.LookAt(new Vector3(0.4f, 1.45f, 6.0f));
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

    // ---------- 辅助 ----------
    static Transform Group(string name, Transform parent)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false); return t;
    }

    static GameObject DecoBox(string name, Transform parent, Vector3 localPos, Vector3 scale, string matName)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = LoadOrCreateMat(matName);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject FloorQuad(string name, Transform parent, Vector3 pos, Vector3 scale, string matName)
    {
        var go = DecoBox(name, parent, pos, scale, matName);
        go.layer = IgnoreRaycastLayer;
        go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static void AddPointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }
}
