using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FPSDemo.View;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>
/// 白盒演示场景生成器：以 LearingScenes 为底（保留玩家/UI/GameManager 接线），
/// 删除旧环境，按 Docs/01-白盒地图设计.md 的坐标生成单区域、单 NPC 的白盒。
/// 冻结规则：布局定稿后不再运行本脚本，否则会覆盖手工改动。
/// </summary>
public static class WhiteboxBuilder
{
    const string SrcScene = "Assets/_Game/Scenes/LearingScenes.unity";
    const string DstScene = "Assets/_Game/Scenes/NPCDemo.unity";
    const string GenDir = "Assets/_Game/Scenes/NPCDemo";
    const string MatDir = "Assets/_Game/Art/Whitebox";
    const string CratePath = "Assets/_Game/Art/Props/crate-medium.obj";
    const string FontPath = "Assets/_Game/Fonts/SourceHanSansCN-Regular SDF.asset";
    const string MainMenuPrefab = "Assets/_Game/Resources/UI/MainMenuPanel.prefab";
    const int IgnoreRaycastLayer = 2; // 触发区必须在此层，否则会挡住射击射线与落地检测

    static readonly Dictionary<string, Material> s_mats = new Dictionary<string, Material>();
    static TMP_FontAsset s_font;
    static GameObject s_crate;

    [MenuItem("Tools/Whitebox/Build NPC Demo Scene")]
    static void BuildFromMenu()
    {
        if (File.Exists(DstScene) &&
            !EditorUtility.DisplayDialog("重新生成白盒", $"{DstScene} 已存在，重新生成会覆盖其中的手工改动。继续？", "覆盖", "取消"))
            return;
        Build();
    }

    // 命令行入口：Unity -batchmode -executeMethod WhiteboxBuilder.BuildFromCommandLine -quit
    public static void BuildFromCommandLine()
    {
        try { Build(); }
        catch (Exception e) { Debug.LogError("[Whitebox] FAILED: " + e); EditorApplication.Exit(1); }
    }

    static void Build()
    {
        StripLoginButton();
        Directory.CreateDirectory(GenDir);
        Directory.CreateDirectory(MatDir);
        s_mats.Clear();
        s_font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        s_crate = AssetDatabase.LoadAssetAtPath<GameObject>(CratePath);
        if (s_font == null || s_crate == null) throw new Exception("缺少字体或木箱模型");

        AssetDatabase.DeleteAsset(DstScene);
        if (!AssetDatabase.CopyAsset(SrcScene, DstScene)) throw new Exception("复制场景失败");
        var scene = EditorSceneManager.OpenScene(DstScene, OpenSceneMode.Single);

        foreach (var name in new[] { "Ground", "Wall_L", "Wall_R", "Cube (1)", "NetManager" })
        {
            var go = GameObject.Find(name);
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        var map = new GameObject("Map_Whitebox");
        BuildEnvironment(map.transform);
        BuildArmory(map.transform);
        BuildProps(map.transform);
        var npc = BuildNpc();
        var door = BuildDoor();
        BuildZones();
        BuildTargets();
        BuildSigns();
        CleanSfxPlayerMesh();
        PlacePlayer();

        var surface = map.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        string navPath = $"{GenDir}/NavMesh-Map_Whitebox.asset";
        AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(surface.navMeshData, navPath);

        EditorSceneManager.SaveScene(scene);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(DstScene, true),
            new EditorBuildSettingsScene(SrcScene, true),
        };
        AssetDatabase.SaveAssets();

        CaptureScreenshots();
        Debug.Log($"[Whitebox] OK scene={DstScene} npc={npc.name} door={door.name} " +
                  $"navmesh={(surface.navMeshData != null)} objects={map.GetComponentsInChildren<Transform>().Length}");
    }

    // ---------- 区域：地面 + 围墙 + 补给站 ----------
    static void BuildEnvironment(Transform root)
    {
        Box("Ground", root, new Vector3(0, -0.1f, 0), new Vector3(40, 0.2f, 40), "Ground");
        Box("Wall_N", root, new Vector3(0, 1.5f, 18), new Vector3(36.4f, 3, 0.4f), "Wall");
        Box("Wall_S", root, new Vector3(0, 1.5f, -18), new Vector3(36.4f, 3, 0.4f), "Wall");
        Box("Wall_E", root, new Vector3(18, 1.5f, 0), new Vector3(0.4f, 3, 36), "Wall");
        Box("Wall_W", root, new Vector3(-18, 1.5f, 0), new Vector3(0.4f, 3, 36), "Wall");

        var stall = Group("Stall_Quartermaster", root);
        Box("Counter", stall, new Vector3(0, 0.55f, 4.6f), new Vector3(3.2f, 1.1f, 0.7f), "Wood");
        Box("Stall_Back", stall, new Vector3(0, 1.5f, 8), new Vector3(6.6f, 3, 0.3f), "Wall");
        Box("Stall_L", stall, new Vector3(-3.15f, 1.5f, 6.5f), new Vector3(0.3f, 3, 3), "Wall");
        Box("Stall_R", stall, new Vector3(3.15f, 1.5f, 6.5f), new Vector3(0.3f, 3, 3), "Wall");
    }

    // ---------- 军械库：东北角小房间，西墙开门 ----------
    static void BuildArmory(Transform root)
    {
        var g = Group("Armory", root);
        Box("Armory_W_S", g, new Vector3(10, 1.5f, 10), new Vector3(0.3f, 3, 4), "Wall");
        Box("Armory_W_N", g, new Vector3(10, 1.5f, 16), new Vector3(0.3f, 3, 4), "Wall");
        Box("Armory_Lintel", g, new Vector3(10, 2.75f, 13), new Vector3(0.3f, 0.5f, 2), "Wall");
        Box("Armory_S", g, new Vector3(14, 1.5f, 8), new Vector3(8.3f, 3, 0.3f), "Wall");
        Box("WeaponRack", g, new Vector3(14, 1, 17.4f), new Vector3(3, 2, 0.5f), "Metal");
        Crate("Armory_Crate_1", g, new Vector3(12.5f, 0, 10), 0);
        Crate("Armory_Crate_2", g, new Vector3(16, 0, 10), 90);
    }

    // ---------- 补给箱 / 掩体 / 射击线 ----------
    static void BuildProps(Transform root)
    {
        var g = Group("Props", root);
        Crate("Supply_ammo", g, new Vector3(-4.5f, 0, 5), 0);
        Crate("Supply_medkit", g, new Vector3(4.5f, 0, 5), 0);
        Crate("Cover_1", g, new Vector3(6, 0, -8), 0);
        Crate("Cover_2", g, new Vector3(7.6f, 0, -8.6f), 35);
        Crate("Cover_3", g, new Vector3(-4, 0, -10), 90);
        Box("FiringLine", g, new Vector3(-9, 0.5f, -2), new Vector3(0.3f, 1, 10), "Barrier");
    }

    // ---------- NPC：军需官（胶囊白盒 + 面罩标朝向 + 头顶名牌） ----------
    static GameObject BuildNpc()
    {
        var npc = new GameObject("NPC_quartermaster");
        npc.transform.SetPositionAndRotation(new Vector3(0, 0, 6), Quaternion.Euler(0, 180, 0));
        var col = npc.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, 1, 0); col.height = 2; col.radius = 0.4f;
        var agent = npc.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f; agent.height = 2; agent.speed = 2.5f;

        var body = Prim(PrimitiveType.Capsule, "Body", npc.transform, new Vector3(0, 1, 0), new Vector3(0.8f, 1, 0.8f), "Npc");
        UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
        var visor = Prim(PrimitiveType.Cube, "Visor", npc.transform, new Vector3(0, 1.6f, 0.33f), new Vector3(0.5f, 0.15f, 0.2f), "Visor");
        UnityEngine.Object.DestroyImmediate(visor.GetComponent<Collider>());
        Label("Label", npc.transform, new Vector3(0, 2.4f, 0), Quaternion.identity, "军需官", 3);
        return npc;
    }

    static GameObject BuildDoor()
    {
        var door = Prim(PrimitiveType.Cube, "Door_armory", null, new Vector3(10, 1.25f, 13), new Vector3(0.2f, 2.5f, 2), "Door");
        var obs = door.AddComponent<NavMeshObstacle>();
        obs.shape = NavMeshObstacleShape.Box; obs.size = Vector3.one; obs.carving = true;
        return door;
    }

    // 触发区：客户端据此填 context.location；嵌套时取更小的区域（armory 优先于 outpost）
    static void BuildZones()
    {
        var g = new GameObject("Zones").transform;
        Zone("Zone_outpost", g, new Vector3(0, 1.5f, 0), new Vector3(36, 3, 36));
        Zone("Zone_armory", g, new Vector3(14, 1.5f, 13), new Vector3(8, 3, 10));
        new GameObject("SpawnPoint").transform.SetPositionAndRotation(new Vector3(0, 1.08f, -14), Quaternion.identity);
    }

    // 复用原场景里挂 Target 的靶子，挪到西侧靶场，不足 3 个就克隆
    static void BuildTargets()
    {
        var targets = UnityEngine.Object.FindObjectsByType<Target>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList();
        if (targets.Count == 0) throw new Exception("原场景中没有 Target");
        var parent = new GameObject("Targets").transform;
        var zs = new[] { -6f, -2f, 2f };
        for (int i = 0; i < zs.Length; i++)
        {
            var t = i < targets.Count ? targets[i] : UnityEngine.Object.Instantiate(targets[0]);
            t.name = $"Target_{i + 1}";
            t.transform.SetParent(parent);
            t.transform.SetPositionAndRotation(new Vector3(-16.5f, 1f, zs[i]), Quaternion.identity);
            t.transform.localScale = new Vector3(0.25f, 2f, 0.9f);
            var r = t.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = Mat("Target");
        }
        for (int i = zs.Length; i < targets.Count; i++) UnityEngine.Object.DestroyImmediate(targets[i].gameObject);
    }

    static void BuildSigns()
    {
        var g = new GameObject("Signs").transform;
        Label("Sign_Stall", g, new Vector3(0, 2.55f, 7.82f), Quaternion.identity, "补给站", 6, true);
        Label("Sign_Armory", g, new Vector3(9.82f, 2.75f, 13), Quaternion.Euler(0, 90, 0), "军械库", 4.5f, true);
        Label("Sign_Range", g, new Vector3(-17.75f, 2.5f, -2), Quaternion.Euler(0, -90, 0), "靶场", 6, true);
        Label("Sign_Ammo", g, new Vector3(-4.5f, 1.4f, 5), Quaternion.identity, "弹药", 3f);
        Label("Sign_Medkit", g, new Vector3(4.5f, 1.4f, 5), Quaternion.identity, "医疗", 3f);
    }

    // 原 LearingScenes 的 SfxPlayer 挂了多余的 Cube 渲染/碰撞组件，只保留音频组件
    static void CleanSfxPlayerMesh()
    {
        var sfx = GameObject.Find("SfxPlayer");
        if (sfx == null) return;
        foreach (var c in new Component[] { sfx.GetComponent<MeshRenderer>(), sfx.GetComponent<MeshFilter>(), sfx.GetComponent<Collider>() })
            if (c != null) UnityEngine.Object.DestroyImmediate(c);
    }

    static void PlacePlayer()
    {
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerView>();
        if (player == null) throw new Exception("原场景中没有 PlayerView");
        player.transform.SetPositionAndRotation(new Vector3(0, 1.08f, -14), Quaternion.identity);
    }

    // 删掉主菜单里指向已移除登录功能的按钮（幂等）
    static void StripLoginButton()
    {
        var root = PrefabUtility.LoadPrefabContents(MainMenuPrefab);
        int removed = 0;
        foreach (var b in root.GetComponentsInChildren<Button>(true))
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                if (b.onClick.GetPersistentMethodName(i) == "OnLoginClicked")
                { UnityEngine.Object.DestroyImmediate(b.gameObject); removed++; break; }
        if (removed > 0) PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefab);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log($"[Whitebox] login buttons removed: {removed}");
    }

    // ---------- 截图：俯视 + 出生点视角，写进 Docs/img 供文档引用 ----------
    static void CaptureScreenshots()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Docs/img"));
        Directory.CreateDirectory(dir);
        var go = new GameObject("_ShotCam");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.17f, 0.2f);

        cam.orthographic = true; cam.orthographicSize = 20.5f;
        go.transform.SetPositionAndRotation(new Vector3(0, 40, 0), Quaternion.Euler(90, 0, 0));
        Shot(cam, Path.Combine(dir, "whitebox_top.png"), 1200, 1200);

        cam.orthographic = false; cam.fieldOfView = 60;
        cam.backgroundColor = new Color(0.58f, 0.72f, 0.86f);
        go.transform.position = new Vector3(0, 1.7f, -14);
        go.transform.LookAt(new Vector3(0, 1.4f, 6));
        Shot(cam, Path.Combine(dir, "whitebox_spawn.png"), 1600, 900);

        go.transform.position = new Vector3(-15, 16, -22);
        go.transform.LookAt(new Vector3(2, 0, 4));
        Shot(cam, Path.Combine(dir, "whitebox_overview.png"), 1600, 900);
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

    // ---------- 工具 ----------
    static Transform Group(string name, Transform parent)
    {
        var t = new GameObject(name).transform; t.SetParent(parent); return t;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, string mat)
        => Prim(PrimitiveType.Cube, name, parent, pos, size, mat);

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, string mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = Mat(mat);
        return go;
    }

    // Kenney crate-medium 原始尺寸约 0.55×0.37×1.0m，放大 1.5 倍；碰撞盒按渲染包围盒算
    static void Crate(string name, Transform parent, Vector3 pos, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(s_crate);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        go.transform.localScale = Vector3.one * 1.5f;
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        var col = go.AddComponent<BoxCollider>();
        col.center = go.transform.InverseTransformPoint(b.center);
        var rot = Quaternion.Inverse(go.transform.rotation);
        var local = rot * b.size; // 只绕 Y 旋转，取绝对值即可还原轴向尺寸（45° 时略偏大，可接受）
        col.size = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z)) / 1.5f;
    }

    static void Zone(string name, Transform parent, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name) { layer = IgnoreRaycastLayer };
        go.transform.SetParent(parent);
        go.transform.position = center;
        var c = go.AddComponent<BoxCollider>();
        c.isTrigger = true; c.size = size;
    }

    static void Label(string name, Transform parent, Vector3 localPos, Quaternion worldRot, string text, float size, bool dark = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.rotation = worldRot;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.font = s_font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = dark ? new Color(0.12f, 0.14f, 0.18f) : Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(6, 1.5f);
    }

    static Material Mat(string key)
    {
        if (s_mats.TryGetValue(key, out var m)) return m;
        var color = key switch
        {
            "Ground" => new Color(0.42f, 0.44f, 0.46f),
            "Wall" => new Color(0.72f, 0.72f, 0.70f),
            "Wood" => new Color(0.55f, 0.38f, 0.22f),
            "Metal" => new Color(0.25f, 0.27f, 0.30f),
            "Door" => new Color(0.95f, 0.55f, 0.10f),
            "Barrier" => new Color(0.90f, 0.78f, 0.20f),
            "Npc" => new Color(0.20f, 0.45f, 0.85f),
            "Visor" => new Color(0.10f, 0.10f, 0.12f),
            "Target" => new Color(0.95f, 0.92f, 0.85f),
            _ => Color.magenta,
        };
        string path = $"{MatDir}/WB_{key}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(m);
        s_mats[key] = m;
        return m;
    }
}
