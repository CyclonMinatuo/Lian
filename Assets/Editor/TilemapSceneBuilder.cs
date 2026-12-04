using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// 一次性构建工具：生成占位瓦片资源 + 用内置地图数据铺一张可在编辑器里继续编辑的 Tilemap 场景。
/// 生成后地图就是普通 Tilemap 对象，可以直接在 Scene 视图 / Tile Palette 里刷改。
/// 菜单：Lian / 2. 生成 Tilemap 关卡场景
/// </summary>
public static class TilemapSceneBuilder
{
    const string TilesDir = "Assets/Art/Tiles";
    const string ScenePath = "Assets/Scenes/Legacy_Game.unity";
    const string SpritePath = TilesDir + "/TileBlock.png";

    [MenuItem("Lian/2. 生成 Tilemap 关卡场景", false, 1)]
    public static void Build()
    {
        AssetsFolder(TilesDir);
        var sprite = EnsureSprite();
        var tiles = CreateTiles(sprite);
        BuildScene(tiles);
        AssetDatabase.SaveAssets();
        Debug.Log("[Lian] Tilemap 场景已生成: " + ScenePath);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    // ---------- 资源 ----------

    internal static void AssetsFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(TilesDir)) AssetDatabase.CreateFolder("Assets/Art", "Tiles");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
    }

    /// 16x16 白色方块（1px 深色描边），PPU=16 即一格一个世界单位
    internal static Sprite EnsureSprite()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        if (existing != null) return existing;

        var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                bool border = x == 0 || y == 0 || x == 15 || y == 15;
                tex.SetPixel(x, y, border ? new Color(0.55f, 0.55f, 0.6f, 1f) : Color.white);
            }
        tex.Apply();

        File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);

        var imp = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }

    struct TileDef
    {
        public string name;
        public char symbol;
        public Color color;
        public string label;
        public TileDef(string n, char s, Color c, string l) { name = n; symbol = s; color = c; label = l; }
    }

    static readonly TileDef[] Defs = new TileDef[]
    {
        new TileDef("Tile_WallCity",   '#', new Color32(0x3E,0x2C,0x2C,255), "城市·建筑"),
        new TileDef("Tile_FloorCity",  '.', new Color32(0x1C,0x1C,0x26,255), "城市·街道"),
        new TileDef("Tile_WallDg",     '#', new Color32(0x2E,0x22,0x36,255), "结界·墙"),
        new TileDef("Tile_FloorDg",    '.', new Color32(0x16,0x12,0x1C,255), "结界·地面"),
        new TileDef("Tile_Bridge",     '=', new Color32(0x28,0x3A,0x4C,255), "桥"),
        new TileDef("Tile_Gate",       '1', new Color32(0x6A,0x5A,0x2A,255), "结界入口"),
        new TileDef("Tile_Npc",        'T', new Color32(0xFF,0xB8,0x6B,255), "流浪者"),
        new TileDef("Tile_Spawn",      'P', new Color32(0x2E,0x4A,0x4E,255), "出生点（地面标记）"),
        new TileDef("Tile_Exit",       'E', new Color32(0x7F,0xFF,0x9F,255), "出口"),
        new TileDef("Tile_Clue",       'C', new Color32(0xFF,0xE0,0x8A,255), "日志碎片"),
        new TileDef("Tile_DollBlank",  'b', new Color32(0xC8,0xC8,0xD0,255), "空白人偶"),
        new TileDef("Tile_DollRage",   'r', new Color32(0xE0,0x50,0x50,255), "怒·人偶"),
        new TileDef("Tile_DollSorrow", 's', new Color32(0x50,0x90,0xE0,255), "哀·人偶"),
        new TileDef("Tile_DollFear",   'f', new Color32(0x90,0x60,0xD0,255), "惧·人偶"),
        new TileDef("Tile_DollSane",   'S', new Color32(0xE0,0xA0,0x50,255), "尚存理智"),
        new TileDef("Tile_DollBoss",   'B', new Color32(0xF0,0xC0,0x40,255), "遗忘·BOSS"),
    };

    internal static Dictionary<string, LevelTile> CreateTiles(Sprite sprite)
    {
        var map = new Dictionary<string, LevelTile>();
        foreach (var d in Defs)
        {
            string path = TilesDir + "/" + d.name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<LevelTile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<LevelTile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.color = d.color;
            tile.symbol = d.symbol.ToString();
            tile.displayName = d.label;
            EditorUtility.SetDirty(tile);
            map[d.name] = tile;
        }
        AssetDatabase.SaveAssets();
        return map;
    }

    // ---------- 场景 ----------

    internal static void BuildScene(Dictionary<string, LevelTile> t)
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
        var camView = camGo.AddComponent<CameraView>();
        camView.reserveHudArea = true;

        var gridGo = new GameObject("Level");
        var grid = gridGo.AddComponent<Grid>();
        gridGo.AddComponent<UiPanelTag>().role = "level.root";
        grid.cellSize = new Vector3(1f, 1f, 0f);

        var city = MakeMap(gridGo.transform, "CityMap",
            new Dictionary<char, LevelTile>
            {
                { '#', t["Tile_WallCity"] }, { '.', t["Tile_FloorCity"] }, { '=', t["Tile_Bridge"] },
                { '1', t["Tile_Gate"] }, { '2', t["Tile_Gate"] }, { '3', t["Tile_Gate"] },
                { 'T', t["Tile_Npc"] }, { 'P', t["Tile_Spawn"] },
            }, DefaultMaps.City, 46, 22);

        var dgTiles = new Dictionary<char, LevelTile>
            {
                { '#', t["Tile_WallDg"] }, { '.', t["Tile_FloorDg"] }, { 'E', t["Tile_Exit"] },
                { 'C', t["Tile_Clue"] }, { 'P', t["Tile_Spawn"] },
                { 'b', t["Tile_DollBlank"] }, { 'r', t["Tile_DollRage"] }, { 's', t["Tile_DollSorrow"] },
                { 'f', t["Tile_DollFear"] }, { 'S', t["Tile_DollSane"] }, { 'B', t["Tile_DollBoss"] },
            };
        var cityLayer = AttachLayer(city, MapLayerView.LayerKind.City, false);
        var dg1 = MakeMap(gridGo.transform, "Dg1Map", dgTiles, DefaultMaps.Dg1, 40, 16);
        var dg1Layer = AttachLayer(dg1, MapLayerView.LayerKind.Dungeon1, true);
        var dg2 = MakeMap(gridGo.transform, "Dg2Map", dgTiles, DefaultMaps.Dg2, 40, 16);
        var dg2Layer = AttachLayer(dg2, MapLayerView.LayerKind.Dungeon2, true);
        var dg3 = MakeMap(gridGo.transform, "Dg3Map", dgTiles, DefaultMaps.Dg3, 40, 16);
        var dg3Layer = AttachLayer(dg3, MapLayerView.LayerKind.Dungeon3, true);
        dg1.gameObject.SetActive(false);
        dg2.gameObject.SetActive(false);
        dg3.gameObject.SetActive(false);

        var paramsAsset = EnsureParamsAsset();
        var ev = BuildEntities(null, paramsAsset);

        var bootGo = new GameObject("Game");
        var boot = bootGo.AddComponent<GameBootstrap>();
        boot.cityMap = city;
        boot.dg1Map = dg1;
        boot.dg2Map = dg2;
        boot.dg3Map = dg3;
        boot.tileSet = new LevelTile[]
        {
            t["Tile_WallCity"], t["Tile_FloorCity"], t["Tile_WallDg"], t["Tile_FloorDg"],
            t["Tile_Bridge"], t["Tile_Gate"], t["Tile_Npc"], t["Tile_Spawn"], t["Tile_Exit"],
            t["Tile_Clue"], t["Tile_DollBlank"], t["Tile_DollRage"], t["Tile_DollSorrow"],
            t["Tile_DollFear"], t["Tile_DollSane"], t["Tile_DollBoss"],
        };
        boot.paramsAsset = paramsAsset;
        boot.mapLayers = new[] { cityLayer, dg1Layer, dg2Layer, dg3Layer };
        var loop = bootGo.AddComponent<GameLoop>();
        loop.paramsAsset = paramsAsset;
        boot.loop = loop;
        BuildUI(boot);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
    }

    /// <summary>
    /// 生成整套 UI（Canvas + HUD + 对话框 + 标题画面 + 报错文本）。
    /// 全部是场景里真实存在的对象，字号/位置/颜色/文案都能在 Inspector 里改。
    /// </summary>
    internal static void BuildUI(GameBootstrap boot)
    {
        var font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "微软雅黑", "SimHei", "Noto Sans CJK SC", "Arial" }, 24);

        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGo.transform;

        // ---------------- HUD ----------------
        var hud = boot.gameObject.AddComponent<HudView>();
        var bar = UIFactory.Panel(root, "BottomBar", new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 150f),
            new Color(0.03f, 0.03f, 0.05f, 0.86f));
        hud.bottomBar = bar.gameObject;

        hud.hpLabel = UIFactory.Label(bar, font, "HP", 20, Vector2.zero, new Vector2(24f, 98f),
            new Vector2(140f, 28f), TextAnchor.MiddleLeft, new Color(1f, 0.6f, 0.6f));
        hud.hpFill = UIFactory.Bar(bar, "HpBar", new Vector2(172f, 98f), 280f, 16f, new Color(0.85f, 0.2f, 0.2f));

        hud.stamLabel = UIFactory.Label(bar, font, "体力", 20, Vector2.zero, new Vector2(24f, 54f),
            new Vector2(140f, 28f), TextAnchor.MiddleLeft, new Color(0.75f, 0.9f, 0.6f));
        hud.stamFill = UIFactory.Bar(bar, "StamBar", new Vector2(172f, 54f), 280f, 16f, new Color(0.45f, 0.85f, 0.35f));

        hud.memLabel = UIFactory.Label(bar, font, "记忆", 20, Vector2.zero, new Vector2(24f, 10f),
            new Vector2(140f, 28f), TextAnchor.MiddleLeft, new Color(0.7f, 0.8f, 1f));
        hud.memFill = UIFactory.Bar(bar, "MemBar", new Vector2(172f, 10f), 280f, 16f, new Color(0.35f, 0.6f, 1f));

        hud.zoneLabel = UIFactory.Label(bar, font, "", 22, Vector2.zero, new Vector2(-24f, 98f),
            new Vector2(620f, 28f), TextAnchor.LowerRight, new Color(0.8f, 0.8f, 0.85f));
        hud.zoneLabel.rectTransform.anchorMin = new Vector2(1f, 0f);
        hud.zoneLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
        hud.zoneLabel.rectTransform.pivot = new Vector2(1f, 0f);

        hud.hint = UIFactory.Label(bar, font, "", 18, Vector2.zero, new Vector2(-24f, 54f),
            new Vector2(900f, 26f), TextAnchor.LowerRight, new Color(0.65f, 0.65f, 0.7f));
        hud.hint.rectTransform.anchorMin = new Vector2(1f, 0f);
        hud.hint.rectTransform.anchorMax = new Vector2(1f, 0f);
        hud.hint.rectTransform.pivot = new Vector2(1f, 0f);

        hud.msg = UIFactory.Label(root, font, "", 24, new Vector2(0.5f, 0f), new Vector2(0f, 168f),
            new Vector2(1400f, 36f), TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.55f));

        // ---------------- 对话框 ----------------
        var dlg = boot.gameObject.AddComponent<DialogView>();
        var dlgRt = UIFactory.Rect(root, "DialogRoot");
        dlgRt.anchorMin = new Vector2(0.5f, 0f);
        dlgRt.anchorMax = new Vector2(0.5f, 0f);
        dlgRt.pivot = new Vector2(0.5f, 0f);
        dlgRt.anchoredPosition = new Vector2(0f, 170f);
        dlgRt.sizeDelta = new Vector2(1500f, 300f);
        var dlgBg = dlgRt.gameObject.AddComponent<Image>();
        dlgBg.color = new Color(0.02f, 0.02f, 0.04f, 0.94f);
        dlgBg.raycastTarget = false;
        var dlgOutline = dlgRt.gameObject.AddComponent<Outline>();
        dlgOutline.effectColor = new Color(0.45f, 0.45f, 0.55f, 0.85f);
        dlgOutline.effectDistance = new Vector2(2f, -2f);
        dlg.root = dlgRt.gameObject;
        dlg.line = UIFactory.Label(dlgRt, font, "", 30, new Vector2(0.5f, 1f), new Vector2(0f, -40f),
            new Vector2(1400f, 150f), TextAnchor.UpperCenter, new Color(0.94f, 0.94f, 0.98f));
        dlg.line.horizontalOverflow = HorizontalWrapMode.Wrap;
        dlg.line.verticalOverflow = VerticalWrapMode.Overflow;
        dlg.choices = UIFactory.Label(dlgRt, font, "", 24, new Vector2(0.5f, 0f), new Vector2(0f, 62f),
            new Vector2(1440f, 40f), TextAnchor.MiddleCenter, new Color(0.75f, 0.85f, 1f));
        dlg.hint = UIFactory.Label(dlgRt, font, "", 20, new Vector2(0.5f, 0f), new Vector2(0f, 20f),
            new Vector2(1440f, 30f), TextAnchor.MiddleCenter, new Color(0.6f, 0.6f, 0.68f));
        dlgRt.gameObject.SetActive(false);

        // ---------------- 标题画面 ----------------
        var title = boot.gameObject.AddComponent<TitleView>();
        var titleRt = UIFactory.Rect(root, "TitleRoot");
        titleRt.anchorMin = Vector2.zero;
        titleRt.anchorMax = Vector2.one;
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;
        var titleBg = titleRt.gameObject.AddComponent<Image>();
        titleBg.color = new Color(0.02f, 0.02f, 0.035f, 1f);
        titleBg.raycastTarget = false;
        title.root = titleRt.gameObject;

        UIFactory.Label(titleRt, font, "殓", 200, new Vector2(0.5f, 0.5f), new Vector2(0f, 175f),
            new Vector2(700f, 240f), TextAnchor.MiddleCenter, new Color(0.88f, 0.9f, 0.95f));
        UIFactory.Label(titleRt, font, "以 无 我 ， 送 苍 生", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, -55f),
            new Vector2(1200f, 70f), TextAnchor.MiddleCenter, new Color(0.62f, 0.68f, 0.8f));
        UIFactory.Label(titleRt, font, "— 在这座被遗忘的桥上，你是一位殓者 —", 26,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -195f), new Vector2(1400f, 50f),
            TextAnchor.MiddleCenter, new Color(0.5f, 0.52f, 0.58f));
        UIFactory.Label(titleRt, font,
            "WASD / 方向键 移动      E 交互      J 轻击   K 重击   L 闪避   空格 弹反   R 回溯",
            22, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1600f, 40f),
            TextAnchor.MiddleCenter, new Color(0.42f, 0.44f, 0.5f));
        UIFactory.Label(titleRt, font, "按 任 意 键 开 始", 30, new Vector2(0.5f, 0f), new Vector2(0f, 60f),
            new Vector2(800f, 50f), TextAnchor.MiddleCenter, new Color(0.8f, 0.85f, 0.95f));
        titleRt.gameObject.SetActive(false);

        // ---------------- 报错文本 ----------------
        var err = UIFactory.Label(root, font, "", 22, new Vector2(0.5f, 1f), new Vector2(0f, -40f),
            new Vector2(1600f, 200f), TextAnchor.UpperCenter, new Color(1f, 0.4f, 0.4f));
        err.horizontalOverflow = HorizontalWrapMode.Wrap;

        boot.canvas = canvas;
        boot.hud = hud;
        boot.dialog = dlg;
        boot.title = title;
        boot.errorText = err;
        TagAll(canvasGo);
    }

    /// <summary>
    /// 给 UI 树里每个对象挂一个标记脚本，保证 Scene 里点开任何对象都能在 Inspector 里看到业务组件。
    /// </summary>
    internal static void TagAll(GameObject canvasRoot)
    {
        var panel = canvasRoot.AddComponent<UiPanelTag>();
        panel.role = "canvas.root";

        foreach (var t in canvasRoot.GetComponentsInChildren<Text>(true))
        {
            var tag = t.gameObject.AddComponent<UiTextTag>();
            tag.role = RoleOf(t.gameObject.name);
        }
        foreach (var i in canvasRoot.GetComponentsInChildren<Image>(true))
        {
            var tag = i.gameObject.AddComponent<UiImageTag>();
            tag.role = RoleOf(i.gameObject.name);
            tag.isBarFill = i.gameObject.name.EndsWith("Bar");
        }
    }

    internal static string RoleOf(string goName)
    {
        switch (goName)
        {
            case "HpBar": return "hud.hp.fill";
            case "StamBar": return "hud.stam.fill";
            case "MemBar": return "hud.mem.fill";
            case "BottomBar": return "hud.background";
            case "DialogRoot": return "dialog.background";
            case "TitleRoot": return "title.background";
            case "Label": return "ui.label";
            default: return "ui." + goName;
        }
    }

    internal static MapLayerView AttachLayer(Tilemap tm, MapLayerView.LayerKind kind, bool hidden)
    {
        var lv = tm.gameObject.AddComponent<MapLayerView>();
        lv.kind = kind;
        lv.hiddenAtStart = hidden;
        return lv;
    }

    /// <summary>构建 Entities 节点（玩家 / 人偶 / 血条 / 弹幕），返回 EntityView。</summary>
    internal static EntityView BuildEntities(Transform parent, LianParamsAsset paramsAsset)
    {
        ArtAssetBuilder.Ensure();
        var entGo = new GameObject("Entities");
        if (parent != null) entGo.transform.SetParent(parent, false);
        var ev = entGo.AddComponent<EntityView>();

        ev.playerSprite = MakeSpriteObject(entGo.transform, "Player", ArtAssetBuilder.Block,
            PlaceholderArt.Player, 20, 0.86f);
        {
            var pv = ev.playerSprite.gameObject.AddComponent<PlayerView>();
            pv.body = ev.playerSprite;
            pv.paramsAsset = paramsAsset;
            ev.playerView = pv;
        }

        ev.dollSprites = new SpriteRenderer[LianNative.MAX_DOLLS];
        ev.dollHpBgs = new SpriteRenderer[LianNative.MAX_DOLLS];
        ev.dollHpFills = new SpriteRenderer[LianNative.MAX_DOLLS];
        for (int i = 0; i < LianNative.MAX_DOLLS; i++)
        {
            var body = MakeSpriteObject(entGo.transform, "Doll" + i, ArtAssetBuilder.Block,
                Color.white, 10, 0.84f);
            var dv = body.gameObject.AddComponent<DollView>();
            dv.baseColor = Color.white; dv.scale = 0.84f; dv.sortingOrder = 10;
            body.enabled = false;
            ev.dollSprites[i] = body;

            var hpBg = MakeSpriteObject(entGo.transform, "DollHpBg" + i, ArtAssetBuilder.Block,
                new Color(0.1f, 0.1f, 0.1f, 0.9f), 30, 1f);
            var hpBgView = hpBg.gameObject.AddComponent<EntitySpriteView>();
            hpBgView.baseColor = new Color(0.1f, 0.1f, 0.1f, 0.9f); hpBgView.sortingOrder = 30;
            hpBg.transform.localScale = new Vector3(0.9f, 0.12f, 1f);
            hpBg.enabled = false;
            ev.dollHpBgs[i] = hpBg;

            var hpFill = MakeSpriteObject(entGo.transform, "DollHpFill" + i, ArtAssetBuilder.Block,
                new Color(1f, 0.25f, 0.25f, 1f), 31, 1f);
            var hpFillView = hpFill.gameObject.AddComponent<EntitySpriteView>();
            hpFillView.baseColor = new Color(1f, 0.25f, 0.25f, 1f); hpFillView.sortingOrder = 31;
            hpFill.transform.localScale = new Vector3(0.9f, 0.084f, 1f);
            hpFill.enabled = false;
            ev.dollHpFills[i] = hpFill;
        }

        ev.projSprites = new SpriteRenderer[LianNative.MAX_PROJ];
        for (int i = 0; i < LianNative.MAX_PROJ; i++)
        {
            var pj = MakeSpriteObject(entGo.transform, "Proj" + i, ArtAssetBuilder.Circle,
                PlaceholderArt.Proj, 25, 0.34f);
            var pvj = pj.gameObject.AddComponent<ProjView>();
            pvj.baseColor = PlaceholderArt.Proj; pvj.scale = 0.34f; pvj.sortingOrder = 25;
            pj.enabled = false;
            ev.projSprites[i] = pj;
        }
        return ev;
    }

    internal static SpriteRenderer MakeSpriteObject(Transform parent, string name, Sprite sprite,
                                           Color color, int order, float scale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        go.transform.localScale = Vector3.one * scale;
        return sr;
    }

    /// <summary>确保存在一份默认参数资产 Assets/Config/LianParams.asset，返回它。</summary>
    internal static LianParamsAsset EnsureParamsAsset()
    {
        const string dir = "Assets/Config";
        const string path = "Assets/Config/LianParams.asset";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", "Config");

        var asset = AssetDatabase.LoadAssetAtPath<LianParamsAsset>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<LianParamsAsset>();
            asset.values = LianParams.Default();
            AssetDatabase.CreateAsset(asset, path);
        }
        AssetDatabase.SaveAssets();
        return asset;
    }

    internal static Tilemap MakeMap(Transform parent, string name, Dictionary<char, LevelTile> dict,
                           string[] rows, int w, int h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tm = go.AddComponent<Tilemap>();
        var r = go.AddComponent<TilemapRenderer>();
        r.sortingOrder = -100;

        for (int y = 0; y < h; y++)
        {
            if (y >= rows.Length) break;
            string row = rows[y];
            int cellY = h - 1 - y;
            for (int x = 0; x < w; x++)
            {
                char c = x < row.Length ? row[x] : '.';
                LevelTile tile;
                if (!dict.TryGetValue(c, out tile)) tile = dict['.'];
                tm.SetTile(new Vector3Int(x, cellY, 0), tile);
            }
        }
        return tm;
    }
}
