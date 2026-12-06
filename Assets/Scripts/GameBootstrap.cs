using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Tilemaps;

/// <summary>
/// 场景唯一入口：运行时构建相机、Canvas、所有视图，并每帧驱动刷新。
/// 关卡地图由场景里的 Tilemap 提供（可在编辑器里直接刷），启动时导入 C 逻辑层。
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    public static GameBootstrap I { get; private set; }

    [Header("关卡 Tilemap（在 Scene 里编辑）")]
    public Tilemap cityMap;
    public Tilemap dg1Map;
    public Tilemap dg2Map;
    public Tilemap dg3Map;

    [Header("地形瓦片集（Tile Palette 里用）")]
    public LevelTile[] tileSet;

    [Header("可调参数（全部数值）")]
    [Tooltip("留空则使用原版默认值；有资产时 Inspector 改动在运行时即时生效")]
    public LianParamsAsset paramsAsset;

    [Tooltip("场景里预先挂好的核心循环；为空则运行时新建")]
    public GameLoop loop;

    [Header("地图层（CityMap / Dg1Map / Dg2Map / Dg3Map，各自挂 MapLayerView）")]
    public MapLayerView[] mapLayers;

    [Header("关卡场景切换（拆分场景模式）")]
    [Tooltip("由它 additive 加载 City / Dungeon1~3；留空则不切场景")]
    public SceneFlow flow;

    [Header("UI 引用（场景里预摆，全部可在 Inspector 改）")]
    public Canvas canvas;
    public HudView hud;
    public DialogView dialog;
    public TitleView title;
    public IntroPlayer intro;
    public Text errorText;

    [Header("入口瓦片（索引 0~5 = 1~6 号结界）")]
    public LevelTile[] gateTiles = new LevelTile[6];
    [Header("已散去入口瓦片（通关后替换）")]
    public LevelTile[] clearedGates = new LevelTile[6];

    Camera _cam;
    Canvas _canvas;
    Font _font;

    GameLoop _loop;
    MapView _map;
    EntityView _entities;
    HudView _hud;
    DialogView _dialog;
    TitleView _title;
    Text _errorText;
    AudioEventDetector _audio;

    const float HudRefHeight = 150f;

    public Canvas Canvas { get { return _canvas; } }
    public Camera Cam { get { return _cam; } }
    public GameLoop Loop { get { return _loop; } }
    public Font UiFont { get { return _font; } }

    void Awake()
    {
        I = this;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        Init();
    }

    void OnDestroy()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        if (I == this) I = null;
    }

    void OnSceneLoaded(UnityEngine.SceneManagement.Scene s,
                       UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (mode != UnityEngine.SceneManagement.LoadSceneMode.Additive) return;
        RebindLevel();
    }

    /// <summary>
    /// 关卡场景（additive）加载完成后重绑地图层：把新场景的 Tilemap 导入 C 逻辑层，
    /// 结界场景还要按新地图重载一次，玩家/人偶才会出现在正确位置。
    /// </summary>
    public void RebindLevel()
    {
        var layers = FindObjectsOfType<MapLayerView>();
        if (layers == null || layers.Length == 0) return;

        MapView.ImportAll(layers, tileSet);
        if (_map != null)
        {
            _map.MapLayers = layers;
            _map.BindFromLayers();
        }
        if (_loop != null && _loop.Ready)
        {
            // 当前叠加的是哪个结界场景，就把逻辑层切到那一关（只靠 ReloadDungeon 会一直停在旧关卡）
            int dgIdx = -1;
            for (int i = 0; i < layers.Length; i++)
            {
                var lv = layers[i];
                if (lv != null && lv.IsDungeon)
                {
                    if (lv.gameObject.activeInHierarchy) { dgIdx = lv.DungeonIndex; break; }
                    if (dgIdx < 0) dgIdx = lv.DungeonIndex;
                }
            }
            if (dgIdx >= 0) LianNative.Lian_LoadAndEnter(dgIdx);
            else if (_loop.Snap.State == LianNative.GS_DUNGEON) LianNative.Lian_ReloadDungeon();
            LianNative.Lian_FillSnapshot(ref _loop.Snap);
        }
        Debug.Log("[Lian] 关卡场景重绑：" + layers.Length + " 个地图层");
    }

    /// <summary>幂等初始化；编辑器工具可在 Edit 模式下手动调用。</summary>
    public void Init()
    {
        if (_cam != null) return;
        Build();
    }

    public bool Inited { get { return _cam != null; } }

    void Build()
    {
        Application.targetFrameRate = 60;

        // 关键顺序：先把场景里画好的 Tilemap 导入 C 逻辑层，再建 GameLoop（它的 Awake 会 Lian_Init）。
        var layers = mapLayers;
        if (layers == null || layers.Length == 0) layers = FindObjectsOfType<MapLayerView>();
        MapView.ImportAll(layers, tileSet);

        _cam = Camera.main;
        if (_cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            _cam = camGo.AddComponent<Camera>();
        }
        _cam.orthographic = true;
        _cam.clearFlags = CameraClearFlags.SolidColor;
        _cam.backgroundColor = PlaceholderArt.Bg;
        _cam.transform.position = new Vector3(0f, 0f, -10f);
        _cam.nearClipPlane = 0.1f;
        _cam.farClipPlane = 100f;

        // 音频监听器：工程里没有任何 AudioListener，没有它所有 AudioSource 都不会出声。
        if (_cam.GetComponent<AudioListener>() == null)
            _cam.gameObject.AddComponent<AudioListener>();

        // GameLoop：优先用场景里预先挂好的（可在 Inspector 改参数资产），没有再新建。
        _loop = loop;
        if (_loop == null)
        {
            var loopGo = new GameObject("GameLoop");
            loopGo.SetActive(false);
            _loop = loopGo.AddComponent<GameLoop>();
            if (Application.isPlaying) loopGo.SetActive(true);
            else _loop.Init();
        }
        _loop.paramsAsset = paramsAsset;

        var worldRoot = new GameObject("World");
        _map = worldRoot.AddComponent<MapView>();
        _map.Bind(cityMap, dg1Map, dg2Map, dg3Map, tileSet);
        _map.MapLayers = layers;
        _map.BindFromLayers();   // 用 MapLayers 兜底重绑 CityMap，并扫描 1~6 号入口坐标
        _map.gateTiles = gateTiles;
        _map.clearedGates = clearedGates;
        _map.Build();

        // Entities 优先复用场景里预摆好的对象（玩家/人偶/弹幕槽位可拖拽、可换图）
        var entGo = GameObject.Find("Entities");
        if (entGo == null) entGo = new GameObject("Entities");
        entGo.transform.SetParent(worldRoot.transform, false);
        _entities = entGo.GetComponent<EntityView>();
        if (_entities == null) _entities = entGo.AddComponent<EntityView>();
        _entities.Build(_map);

        // UI 全部来自场景里预摆的对象；缺了才兜底创建（不推荐，那样就不能在 Inspector 调）
        BuildCanvas();

        if (hud != null)
        {
            _hud = hud;
        }
        else
        {
            _hud = gameObject.AddComponent<HudView>();
            Debug.LogWarning("[Lian] 场景里没有 HudView，已运行时兜底创建（参数不可编辑）");
        }

        if (dialog != null)
        {
            _dialog = dialog;
        }
        else
        {
            _dialog = gameObject.AddComponent<DialogView>();
            Debug.LogWarning("[Lian] 场景里没有 DialogView，已运行时兜底创建");
        }

        if (title != null)
        {
            _title = title;
        }
        else
        {
            _title = gameObject.AddComponent<TitleView>();
            Debug.LogWarning("[Lian] 场景里没有 TitleView，已运行时兜底创建");
        }

        _errorText = errorText;

        _font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "微软雅黑", "SimHei", "Noto Sans CJK SC", "Arial" }, 24);

        if (_font == null)
            Debug.LogError("[Lian] 找不到中文字体，HUD 将无法显示中文");

        // 右上角常驻退出按钮（标题/城市/结界都能点）
        if (_canvas != null)
        {
            // UI 点击必须有 EventSystem；Boot 场景里没预置，运行时补一个
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem",
                    typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.EventSystems.StandaloneInputModule));
                if (Application.isPlaying) DontDestroyOnLoad(esGo);
                Debug.Log("[Lian] 已补 EventSystem");
            }
            QuitButton.Create(_canvas.transform, _font);
        }

        // 音频：AudioManager 常驻单例，检测器挂在 Game 上
        var audioGo = new GameObject("Audio");
        audioGo.AddComponent<AudioManager>();
        _audio = gameObject.AddComponent<AudioEventDetector>();
    }

    void BuildCanvas()
    {
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            _canvas = canvas;
            return;
        }

        Debug.LogWarning("[Lian] 场景里没有 Canvas，已运行时兜底创建（UI 不可编辑）");
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        _canvas = canvasGo.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    void Update()
    {
        Tick(Time.deltaTime);
    }

    /// <summary>刷新所有视图。若 GameLoop 还没初始化则尝试补一次。</summary>
    public void Tick(float dt)
    {
        if (_loop == null) return;
        if (!_loop.Ready)
        {
            _loop.Init();
            if (!_loop.Ready)
            {
                if (_errorText != null)
                    _errorText.text = "Native 逻辑层未加载\n" + (_loop.InitError ?? "lian64.dll 缺失或位数不匹配");
                return;
            }
        }
        if (_errorText != null && _errorText.text.Length > 0) _errorText.text = string.Empty;

        // 开场动画期间冻结逻辑，否则玩家按任意键跳过开场会连带把游戏推进到城市
        bool introPlaying = intro != null && !intro.Finished;
        _loop.Paused = introPlaying;
        if (_hud != null) _hud.SetVisible(!introPlaying);   // 开场期间把 HUD 让出来，别盖住视频

        var snap = _loop.Snap;
        // 只在真正的 Play 模式切场景；Edit 模式（截图工具）由调用方手动切
        if (flow != null && Application.isPlaying) flow.Sync(snap.State, snap.DgIdx);
        _map.Refresh(snap);
        _entities.Refresh(snap);
        _hud.Refresh(snap);
        _dialog.Refresh(snap);
        _title.suppressed = introPlaying;   // 开场动画没播完前压住标题
        _title.Refresh(snap);
        // 开场动画期间不驱动音频事件：BGM / 环境音要等视频播完才开始
        if (_audio != null && !introPlaying) _audio.Detect(snap);
        UpdateCamera(snap);
    }

    void UpdateCamera(LianSnapshot snap)
    {
        if (_cam == null || _map == null) return;

        float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        float hudPx = HudRefHeight * Mathf.Max(0.5f, scale);
        hudPx = Mathf.Min(hudPx, Screen.height * 0.4f);

        float viewH = Mathf.Max(1f, Screen.height - hudPx);
        float rectH = viewH / Mathf.Max(1f, Screen.height);
        _cam.rect = new Rect(0f, hudPx / Mathf.Max(1f, Screen.height), 1f, rectH);

        float aspect = Screen.width / viewH;
        float mapW = _map.MapW;
        float mapH = _map.MapH;
        float sizeByH = mapH * 0.5f * 1.04f;
        float sizeByW = mapW * 0.5f / Mathf.Max(0.01f, aspect) * 1.04f;
        _cam.orthographicSize = Mathf.Max(sizeByH, sizeByW);
        _cam.transform.position = new Vector3(mapW * 0.5f, mapH * 0.5f, -10f);
    }
}
