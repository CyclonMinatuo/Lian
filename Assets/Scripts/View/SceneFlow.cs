using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 关卡场景切换：C 逻辑层只有一个内存状态，城市/结界分别落在独立 .unity 场景里。
/// 本组件常驻（DontDestroyOnLoad），监听逻辑状态变化，additive 加载对应关卡场景并卸载旧的。
/// </summary>
[DisallowMultipleComponent]
public class SceneFlow : MonoBehaviour
{
    public static SceneFlow I { get; private set; }

    [Header("场景名")]
    public string cityScene = "Game";
    public string dungeonScenePrefix = "Dungeon";

    [Tooltip("切换时是否卸载上一个关卡场景")]
    public bool unloadPrevious = true;

    string _loaded;          // 当前加载的关卡场景名
    bool _loading;
    int _lastState = -99;
    int _lastDg = -99;

    public string LoadedScene { get { return _loaded; } }
    public bool Loading { get { return _loading; } }

    void Awake()
    {
        if (I != null && I != this) { Destroy(this); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    /// <summary>GameBootstrap 每帧调用：状态变了就切场景。</summary>
    public void Sync(int state, int dgIdx)
    {
        if (_loading) return;
        if (state == _lastState && dgIdx == _lastDg) return;
        _lastState = state; _lastDg = dgIdx;

        string want = Wanted(state, dgIdx);
        if (string.IsNullOrEmpty(want) || want == _loaded) return;
        Switch(want);
    }

    string Wanted(int state, int dgIdx)
    {
        /* 开始界面（标题）不加载任何关卡：Boot 只有标题，按任意键进入游戏后才切 Game */
        if (state == LianNative.GS_TITLE) return null;
        if (state == LianNative.GS_CITY) return cityScene;
        if (state == LianNative.GS_DUNGEON) return dungeonScenePrefix + (dgIdx + 1);
        return null;   // 结局/退出：留在当前场景
    }

    void Switch(string sceneName)
    {
        // 注意：batchmode / Editor 下 Application.CanStreamedLevelBeLoaded 不可靠，
        // 直接尝试加载，失败时由 LoadSceneAsync 返回 null 兜底。
        _loading = true;
        string old = _loaded;
        _loaded = sceneName;

        if (unloadPrevious && !string.IsNullOrEmpty(old) && old != sceneName)
        {
            var un = SceneManager.UnloadSceneAsync(old);
            if (un != null) un.completed += _ => LoadNew(sceneName);
            else LoadNew(sceneName);
        }
        else
        {
            LoadNew(sceneName);
        }
    }

    void LoadNew(string sceneName)
    {
        var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (op == null) { _loading = false; return; }
        op.completed += _ =>
        {
            _loading = false;
            Debug.Log("[SceneFlow] 已加载关卡场景: " + sceneName);
        };
    }
}
