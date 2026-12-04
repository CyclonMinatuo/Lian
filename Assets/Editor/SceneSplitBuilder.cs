using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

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

        var list = new List<EditorBuildSettingsScene>();
        list.Add(new EditorBuildSettingsScene(Dir + "Boot.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Game.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Dungeon1.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Dungeon2.unity", true));
        list.Add(new EditorBuildSettingsScene(Dir + "Dungeon3.unity", true));
        EditorBuildSettings.scenes = list.ToArray();

        AssetDatabase.SaveAssets();
        Debug.Log("[Lian] 拆分场景已生成：Boot / Game / Dungeon1~3");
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

        var loopGo = new GameObject("GameLoop");
        var loop = loopGo.AddComponent<GameLoop>();
        loop.paramsAsset = paramsAsset;
        boot.loop = loop;

        var flow = bootGo.AddComponent<SceneFlow>();
        boot.flow = flow;

        TilemapSceneBuilder.BuildUI(boot);
        var ev = TilemapSceneBuilder.BuildEntities(null, paramsAsset);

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
            { 'T', t["Tile_Npc"] }, { 'P', t["Tile_Spawn"] },
        };
    }

    static LevelTile Gate(int n, Dictionary<string, LevelTile> t)
    {
        var path = "Assets/Art/Tiles/Tile_Gate" + n + ".asset";
        var tile = AssetDatabase.LoadAssetAtPath<LevelTile>(path);
        return tile != null ? tile : t["Tile_Gate"];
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
