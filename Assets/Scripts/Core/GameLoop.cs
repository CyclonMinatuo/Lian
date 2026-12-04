using System;
using UnityEngine;

/// <summary>
/// 固定步长驱动 Native 逻辑（22 帧/秒），并把输入翻译成原版控制台语义：
///   动作键 = key（'j' 'k' 'l' ' ' 'r' 'e' 27），方向键 = keySpecial（72/80/75/77）。
/// 每个逻辑帧最多送入一个动作键 + 一个方向键，与原版 _getch 循环一致。
/// </summary>
public class GameLoop : MonoBehaviour
{
    public static GameLoop I { get; private set; }

    public LianSnapshot Snap;
    public bool Ready { get; private set; }

    [Tooltip("可调参数资产；Inspector 改动会即时下发到 Native 层")]
    public LianParamsAsset paramsAsset;

    int _appliedParamsRevision = -1;

    /// <summary>截图/调试用：暂停自动步进，改由 DebugStep 手动推进。</summary>
    public bool Paused;

    float _acc;
    int _pendKey;        // 已被按下、等待下一个逻辑帧消费的动作键
    int _pendSpecial;    // 已被按下、等待下一个逻辑帧消费的方向键
    int _lastHeldDir;    // 上一渲染帧按住的方向（用于识别"刚按下"的边沿）
    bool _initAttempted;
    string _initError;

    public string InitError => _initError;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        TryInit();
    }

    /// <summary>供编辑器工具在 Edit 模式下手动初始化（Awake 不会在 Edit 模式跑）。</summary>
    public void Init()
    {
        TryInit();
    }

    void TryInit()
    {
        if (_initAttempted) return;
        _initAttempted = true;
        try
        {
            ApplyParams();
            LianNative.Lian_Init();
            LianNative.Lian_Srand((uint)(DateTime.UtcNow.Ticks & 0x7fffffff));
            EnsureSnapshotArrays();
            LianNative.Lian_FillSnapshot(ref Snap);
            Ready = true;
        }
        catch (Exception e)
        {
            _initError = e.Message;
            Debug.LogError("[Lian] Native init failed: " + e);
        }
    }

    /// <summary>把参数资产下发到 Native；资产为空时用 C 侧默认值。</summary>
    public void ApplyParams()
    {
        if (paramsAsset == null)
        {
            _appliedParamsRevision = -1;
            return;
        }
        var p = paramsAsset.values;
        LianNative.Lian_SetParams(ref p);
        _appliedParamsRevision = paramsAsset.revision;
    }

    void EnsureSnapshotArrays()
    {
        // PtrToStructure 需要目标结构体里数组已存在才会填充；首次给默认尺寸。
        if (Snap.DgClearedFlags == null) Snap.DgClearedFlags = new int[3];
        if (Snap.Grid == null) Snap.Grid = new byte[LianNative.AR_H * (LianNative.AR_W + 1)];
        if (Snap.CityGrid == null) Snap.CityGrid = new byte[LianNative.MAP_H * (LianNative.MAP_W + 1)];
        if (Snap.DgName == null) Snap.DgName = new byte[32];
        if (Snap.Msg == null) Snap.Msg = new byte[128];
        if (Snap.DollActive == null)
        {
            Snap.DollActive = new int[LianNative.MAX_DOLLS];
            Snap.DollKind = new int[LianNative.MAX_DOLLS];
            Snap.DollX = new int[LianNative.MAX_DOLLS];
            Snap.DollY = new int[LianNative.MAX_DOLLS];
            Snap.DollHp = new int[LianNative.MAX_DOLLS];
            Snap.DollHpMax = new int[LianNative.MAX_DOLLS];
            Snap.DollAi = new int[LianNative.MAX_DOLLS];
            Snap.DollT = new int[LianNative.MAX_DOLLS];
            Snap.DollAtkCd = new int[LianNative.MAX_DOLLS];
            Snap.DollSane = new int[LianNative.MAX_DOLLS];
        }
        if (Snap.ProjActive == null)
        {
            Snap.ProjActive = new int[LianNative.MAX_PROJ];
            Snap.ProjX = new int[LianNative.MAX_PROJ];
            Snap.ProjY = new int[LianNative.MAX_PROJ];
            Snap.ProjDx = new int[LianNative.MAX_PROJ];
            Snap.ProjDy = new int[LianNative.MAX_PROJ];
            Snap.ProjDmg = new int[LianNative.MAX_PROJ];
            Snap.ProjSlow = new int[LianNative.MAX_PROJ];
        }
        if (Snap.DlgLines == null)
            Snap.DlgLines = new byte[LianNative.DIALOG_MAX_LINES * LianNative.DIALOG_LINE_LEN];
    }

    void Update()
    {
        if (!Ready) { TryInit(); return; }

        // 参数资产在 Inspector 里被改动 → 立即下发（含调小上限时的当前值收敛）
        if (paramsAsset != null && paramsAsset.revision != _appliedParamsRevision)
        {
            ApplyParams();
            LianNative.Lian_FillSnapshot(ref Snap);
        }

        if (Paused) return;
        if (Snap.State == LianNative.GS_QUIT) { QuitGame(); return; }

        // GetKeyDown 是边沿触发：先无条件收进缓冲，等下一个逻辑帧消费，
        // 否则渲染帧与 45ms 逻辑帧不对齐时按键会被整帧丢掉（表现为"按了没反应"）。
        int key, keySpecial;
        CollectInput(out key, out keySpecial);
        bool dirJustPressed = keySpecial != 0 && keySpecial != _lastHeldDir;
        _lastHeldDir = keySpecial;
        if (key != 0) _pendKey = key;
        if (keySpecial != 0) _pendSpecial = keySpecial;
        if (Snap.State == LianNative.GS_TITLE && Input.anyKeyDown && _pendKey == 0) _pendKey = 1;

        // 对话框优先：任何确认键推进 / 数字键选择（对话期间不缓存游戏输入）
        if (Snap.DlgActive != 0)
        {
            _acc = 0f;
            _pendKey = 0;
            _pendSpecial = 0;
            HandleDialogInput();
            LianNative.Lian_FillSnapshot(ref Snap);
            return;
        }

        // 逻辑按固定步长推进：即使没有输入也要跑（人偶 AI / 弹幕照常移动）
        float step = Mathf.Max(0.001f, LianNative.Lian_TickMs() / 1000f);
        _acc += Time.deltaTime;

        // 动作键 / 方向键首次按下：不等步长累满，当帧就推进一帧（按住方向不重复触发，避免逻辑帧被拉快到 60fps）
        if (_pendKey != 0 || dirJustPressed) _acc = Mathf.Max(_acc, step);

        int guard = 0;
        while (_acc >= step && guard++ < 3)
        {
            _acc -= step;
            int useKey = _pendKey;
            int useSpecial = _pendSpecial;
            _pendKey = 0;
            _pendSpecial = 0;
            LianNative.Lian_Tick(useKey, useSpecial);
            LianNative.Lian_FillSnapshot(ref Snap);
            if (Snap.DlgActive != 0) { _acc = 0f; _pendKey = 0; _pendSpecial = 0; break; }
        }
    }

    void HandleDialogInput()
    {
        int c = -1;
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) c = 1;
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) c = 2;
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) ||
                 Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Escape))
            c = 0;

        if (c < 0) return;

        if (Snap.DlgChoices != 0)
        {
            if (c >= 1) LianNative.Lian_Choose(c);
        }
        else
        {
            LianNative.Lian_Advance();
        }
    }

    /// <summary>调试/截图：手动推进一个逻辑帧（不受 Paused 影响）。</summary>
    public void DebugStep(int key, int keySpecial)
    {
        if (!Ready) { TryInit(); return; }        LianNative.Lian_Tick(key, keySpecial);
        LianNative.Lian_FillSnapshot(ref Snap);
    }

    /// <summary>调试/截图：推进对话（有选项时选 1）。</summary>
    public void DebugAdvance()
    {
        if (!Ready) return;
        if (Snap.DlgChoices != 0) LianNative.Lian_Choose(1);
        else LianNative.Lian_Advance();
        LianNative.Lian_FillSnapshot(ref Snap);
    }

    static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static void CollectInput(out int key, out int keySpecial)    {        key = 0;
        keySpecial = 0;

        // 方向键：按住持续提交（原版控制台的键盘自动重复 ≈ 每个循环都能读到重复键）
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) keySpecial = 72;       // 'H'
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) keySpecial = 80; // 'P'
        else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keySpecial = 75; // 'K'
        else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keySpecial = 77;// 'M'

        if (Input.GetKeyDown(KeyCode.J)) key = 'j';
        else if (Input.GetKeyDown(KeyCode.K)) key = 'k';
        else if (Input.GetKeyDown(KeyCode.L)) key = 'l';
        else if (Input.GetKeyDown(KeyCode.Space)) key = ' ';
        else if (Input.GetKeyDown(KeyCode.R)) key = 'r';
        else if (Input.GetKeyDown(KeyCode.E)) key = 'e';
        else if (Input.GetKeyDown(KeyCode.Escape)) key = 27;
        else if (Input.GetKeyDown(KeyCode.Return)) key = 13;
    }
}
