using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// 把关卡拆成独立场景：
///   Boot.unity   —— 常驻层：相机 / Canvas(UI) / Game(GameBootstrap+GameLoop+SceneFlow) / Entities
///   Game.unity   —— 表世界：Grid + CityMap Tilemap
///   Dungeon1~3   —— 三个结界：Grid + 各自 Tilemap
/// 切场景用 additive 加载关卡层，Boot 不卸载，C 逻辑状态保存在 DLL 全局里不会丢。
/// </summary>
public static class SceneSplitBuilder
{
    const string Dir = "Assets/Scenes/";

    [MenuItem("Lian/3. 拆分场景（Boot + City + 三个结界）", false, 30)]
    public static void Build()
    {
        var sprite = TilemapSceneBuilder.EnsureSprite();
        var tiles = TilemapSceneBuilder.CreateTiles(sprite);
        var paramsAsset = TilemapSceneBuilder.EnsureParamsAsset();
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");

        BuildBoot(tiles, paramsAsset);

        BuildLevel("Game", "CityMap", MapLayerView.LayerKind.City,
                   DefaultMaps.City, LianNative.MAP_W, LianNative.MAP_H, tiles);
        BuildLevel("Dungeon1", "Dg1Map", MapLayerView.LayerKind.Dungeon1,
                   DefaultMaps.Dg1, LianNative.AR_W, LianNative.AR_H, tiles);
        BuildLevel("Dungeon2", "Dg2Map", MapLayerView.LayerKind.Dungeon2,
                   DefaultMaps.Dg2, LianNative.AR_W, LianNative.AR_H, tiles);
        BuildLevel("Dungeon3", "Dg3Map", MapLayerView.LayerKind.Dungeon3,
                   DefaultMaps.Dg3, LianNative.AR_W, LianNative.AR_H, tiles);
        BuildLevel("Dungeon4", "Dg4Map", MapLayerView.LayerKind.Dungeon4,
                   DefaultMaps.Dg4, LianNative.AR_W, LianNative.AR_H, tiles);
        BuildLevel("Dungeon5", "Dg5Map", MapLayerView.LayerKind.Dungeon5,
                   DefaultMaps.Dg5, LianNative.AR_W, LianNative.AR_H, tiles);
        BuildLevel("Dungeon6", "Dg6Map", MapLayerView.LayerKind.Dungeon6,
                   DefaultMaps.Dg6, LianNative.AR_W, LianNative.AR_H, tiles);

        var list = new List<EditorBuildSettingsScene>();
        list.Add(new EditorBuildSettingsScene(Dir + "Boot.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Game.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Dungeon1.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Dungeon2.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Dungeon3.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Dungeon4.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Dungeon5.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Dungeon6.unity", true));
        EditorBuildSettings.scenes = list.ToArray();

        FixDollTiles.SuppressExit = true;
        NpcAnimSetup.SuppressExit = true;
        PlayerAnimSetup.SuppressExit = true;
        EnemyAnimSetup.SuppressExit = true;
        FixDollTiles.Run();          // 重建瓦片会把敌人/出生点瓦片的 alpha 恢复，这里补一次透明化
        NpcAnimSetup.Apply();        // 重建 Boot 会丢 npcSprite 引用，这里补一次绑定
        PlayerAnimSetup.Apply();     // 主角动画帧数组会随场景重建丢失
        EnemyAnimSetup.Apply();      // 木偶动画帧数组同理
        FixDollTiles.SuppressExit = false;
        NpcAnimSetup.SuppressExit = false;
        PlayerAnimSetup.SuppressExit = false;
        EnemyAnimSetup.SuppressExit = false;
        AssetDatabase.SaveAssets();
        Debug.Log("[Lian] 拆分场景已生成：Boot / Game / Dungeon1~6");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    /// <summary>常驻层：切换关卡时不卸载。</summary>
    static void BuildBoot(Dictionary<string, LevelTile> tiles, LianParamsAsset paramsAsset)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x0A, 0x0A, 0x10, 255);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camGo.transform.position = new Vector3(23f, 11f, -10f);
        camGo.AddComponent<CameraView>().reserveHudArea = true;

        var bootGo = new GameObject("Game");
        var boot = bootGo.AddComponent<GameBootstrap>();
        boot.paramsAsset = paramsAsset;
        boot.tileSet = new LevelTile[]
        {
            tiles["Tile_WallCity"], tiles["Tile_FloorCity"], tiles["Tile_WallDg"], tiles["Tile_FloorDg"],
            tiles["Tile_Bridge"], tiles["Tile_Gate"], tiles["Tile_Npc"], tiles["Tile_Spawn"], tiles["Tile_Exit"],
            tiles["Tile_Clue"], tiles["Tile_DollBlank"], tiles["Tile_DollRage"], tiles["Tile_DollSorrow"],
            tiles["Tile_DollFear"], tiles["Tile_DollSane"], tiles["Tile_DollBoss"],
        };
        // 入口瓦片（Gate1~6 由 GateSplitter 生成、Gate1C~6C 由 PortalArt 生成，都不在 tiles 字典里）
        boot.gateTiles = new LevelTile[6];
        boot.clearedGates = new LevelTile[6];
        for (int gi = 1; gi <= 6; gi++)
        {
            boot.gateTiles[gi - 1] = AssetDatabase.LoadAssetAtPath<LevelTile>("Assets/Art/Tiles/Tile_Gate" + gi + ".asset");
            boot.clearedGates[gi - 1] = AssetDatabase.LoadAssetAtPath<LevelTile>("Assets/Art/Tiles/Tile_Gate" + gi + "C.asset");
        }

        var loopGo = new GameObject("GameLoop");
        var loop = loopGo.AddComponent<GameLoop>();
        loop.paramsAsset = paramsAsset;
        boot.loop = loop;

        var flow = bootGo.AddComponent<SceneFlow>();
        boot.flow = flow;

        TilemapSceneBuilder.BuildUI(boot);
        var ev = TilemapSceneBuilder.BuildEntities(null, paramsAsset);
        BuildIntro(boot);

        // 常驻对象跨场景保留（Edit 模式不能直接 DontDestroyOnLoad，挂组件在运行时处理）
        bootGo.AddComponent<PersistentObject>();
        loopGo.AddComponent<PersistentObject>();
        camGo.AddComponent<PersistentObject>();
        ev.gameObject.AddComponent<PersistentObject>();
        var canvas = GameObject.Find("Canvas");
        if (canvas != null) canvas.AddComponent<PersistentObject>();
        var eventSystem = Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>();
        if (eventSystem != null) eventSystem.gameObject.AddComponent<PersistentObject>();

        EditorSceneManager.SaveScene(scene, Dir + "Boot.unity");
    }

    static Dictionary<char, LevelTile> BuildCityDict(Dictionary<string, LevelTile> t)
    {
        // 三个入口必须是三块 symbol 不同的瓦片，否则导入 C 层后三个点位都成了 '1'，永远进结界 1
        return new Dictionary<char, LevelTile>
        {
            { '#', t["Tile_WallCity"] }, { '.', t["Tile_FloorCity"] }, { '=', t["Tile_Bridge"] },
            { '1', Gate(1, t) }, { '2', Gate(2, t) }, { '3', Gate(3, t) },
            { '4', Gate(4, t) }, { '5', Gate(5, t) }, { '6', Gate(6, t) },
            { 'T', t["Tile_Npc"] }, { 'P', t["Tile_Spawn"] },
        };
    }

    /// <summary>按编号取入口瓦片；1~6 不存在时从 Tile_Gate 复制一份并写入 symbol。</summary>
    static LevelTile Gate(int n, Dictionary<string, LevelTile> t)
    {
        var path = "Assets/Art/Tiles/Tile_Gate" + n + ".asset";
        var tile = AssetDatabase.LoadAssetAtPath<LevelTile>(path);
        if (tile != null) return tile;
        var baseTile = t["Tile_Gate"];
        if (baseTile == null) return null;
        var copy = Object.Instantiate(baseTile);
        copy.name = "Tile_Gate" + n;
        copy.symbol = n.ToString();
        AssetDatabase.CreateAsset(copy, path);
        return copy;
    }

    static Dictionary<char, LevelTile> BuildDungeonDict(Dictionary<string, LevelTile> t)
    {
        return new Dictionary<char, LevelTile>
        {
            { '#', t["Tile_WallDg"] }, { '.', t["Tile_FloorDg"] }, { 'E', t["Tile_Exit"] },
            { 'C', t["Tile_Clue"] }, { 'P', t["Tile_Spawn"] },
            { 'b', t["Tile_DollBlank"] }, { 'r', t["Tile_DollRage"] }, { 's', t["Tile_DollSorrow"] },
            { 'f', t["Tile_DollFear"] }, { 'S', t["Tile_DollSane"] }, { 'B', t["Tile_DollBoss"] },
        };
    }

    /// <summary>开场动画：Canvas 下全屏 RawImage + VideoPlayer + 持久化 RenderTexture。</summary>
    static void BuildIntro(GameBootstrap boot)
    {
        const string VideoPath = "Assets/Art/Video/Intro.mp4";
        const string RtPath = "Assets/Art/Video/IntroRT.renderTexture";

        var canvas = GameObject.Find("Canvas");
        if (canvas == null) { Debug.LogWarning("[Lian] 找不到 Canvas，跳过开场动画"); return; }

        var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoPath);
        if (clip == null) { Debug.LogWarning("[Lian] 开场视频不存在：" + VideoPath); return; }

        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(RtPath);
        if (rt == null)
        {
            rt = new RenderTexture(1280, 720, 0);
            rt.name = "IntroRT";
            AssetDatabase.CreateAsset(rt, RtPath);
            AssetDatabase.SaveAssets();
        }

        // 必须是 RectTransform 并铺满 Canvas，否则 Screen 的 anchor(0,1) 无处可依，
        // RawImage 会塌成 0 尺寸 —— 这就是"视频在播但看不到画面"的直接原因。
        var go = new GameObject("Intro", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var irt = go.GetComponent<RectTransform>();
        irt.anchorMin = Vector2.zero;
        irt.anchorMax = Vector2.one;
        irt.offsetMin = Vector2.zero;
        irt.offsetMax = Vector2.zero;

        var vp = go.AddComponent<VideoPlayer>();
        vp.clip = clip;
        vp.playOnAwake = false;
        vp.isLooping = false;
        vp.waitForFirstFrame = true;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = rt;
        vp.audioOutputMode = VideoAudioOutputMode.Direct;

        var imgGo = new GameObject("Screen");
        imgGo.transform.SetParent(go.transform, false);
        var raw = imgGo.AddComponent<RawImage>();
        raw.texture = rt;
        raw.raycastTarget = false;
        var rtf = raw.rectTransform;
        rtf.anchorMin = Vector2.zero;
        rtf.anchorMax = Vector2.one;
        rtf.offsetMin = Vector2.zero;
        rtf.offsetMax = Vector2.zero;

        var intro = go.AddComponent<IntroPlayer>();
        intro.screen = raw;
        intro.playOnStart = true;
        intro.skipWithAnyKey = true;

        go.transform.SetAsLastSibling();
        boot.intro = intro;
        Debug.Log("[Lian] 开场动画已接入：" + VideoPath + "（15s，可按键跳过）");
    }

    /// <summary>单个关卡场景：只有 Grid + 一张 Tilemap。</summary>
    static void BuildLevel(string sceneName, string mapName, MapLayerView.LayerKind kind,
                           string[] rows, int w, int h, Dictionary<string, LevelTile> tiles)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var gridGo = new GameObject("Level");
        gridGo.AddComponent<Grid>();
        gridGo.AddComponent<UiPanelTag>().role = "level." + sceneName;

        var dict = kind == MapLayerView.LayerKind.City ? BuildCityDict(tiles) : BuildDungeonDict(tiles);

        var tm = TilemapSceneBuilder.MakeMap(gridGo.transform, mapName, dict, rows, w, h);
        var lv = tm.gameObject.AddComponent<MapLayerView>();
        lv.kind = kind;
        lv.hiddenAtStart = false;
        lv.tileSet = new LevelTile[]
        {
            tiles["Tile_WallCity"], tiles["Tile_FloorCity"], tiles["Tile_WallDg"], tiles["Tile_FloorDg"],
            tiles["Tile_Bridge"], tiles["Tile_Gate"], tiles["Tile_Npc"], tiles["Tile_Spawn"], tiles["Tile_Exit"],
            tiles["Tile_Clue"], tiles["Tile_DollBlank"], tiles["Tile_DollRage"], tiles["Tile_DollSorrow"],
            tiles["Tile_DollFear"], tiles["Tile_DollSane"], tiles["Tile_DollBoss"],
        };

        EditorSceneManager.SaveScene(scene, Dir + sceneName + ".unity");
    }
}
