using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Edit 模式截图：不进入 Play（batchmode 下 EnterPlaymode 会卡住），
/// 直接手动调用 GameBootstrap.Init() 与 GameLoop.DebugStep 构造画面，
/// 再把 Overlay Canvas 临时切成 ScreenSpaceCamera、用一个专用 UI 相机叠到同一张 RT 上。
/// </summary>
public static class CaptureTool
{
    const int W = 1920, H = 1080, HudPx = 150;
    const int UiLayer = 5;

    static Camera _uiCam;

    static string Dir { get { return Path.Combine(Application.dataPath, "../Screenshots"); } }

    [MenuItem("Lian/2. Capture Screens")]
    public static void Run()
    {
        int code = 0;
        try { RunInner(); }
        catch (System.Exception e)
        {
            Debug.LogError("[Capture] FAILED " + e);
            code = 1;
        }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static void RunInner()
    {
        Directory.CreateDirectory(Dir);
        EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
        // 关卡层单独成场景：Edit 模式截图时手动叠加，和运行时 additive 加载一致
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Additive);

        var boot = Object.FindObjectOfType<GameBootstrap>();
        if (boot == null) throw new System.Exception("GameBootstrap not found in scene");

        // 截图不需要开场动画，直接判定为已播完
        if (boot.intro != null) boot.intro.playOnStart = false;

        boot.Init();
        var loop = boot.Loop;
        if (loop == null) throw new System.Exception("GameLoop missing after Init");
        loop.Init();
        if (!loop.Ready) throw new System.Exception("GameLoop not ready: " + loop.InitError);
        loop.Paused = true;

        boot.Tick(0.016f);
        Shot(boot, loop, "01_title");

        loop.DebugStep('j', 0);
        boot.Tick(0.016f);
        Shot(boot, loop, "02_city");

        loop.DebugStep(0, 77); loop.DebugStep(0, 77);
        loop.DebugStep(0, 77); loop.DebugStep(0, 77);
        loop.DebugStep(0, 80);
        loop.DebugStep('e', 0);
        boot.Tick(0.016f);
        Shot(boot, loop, "03_dungeon_intro");

        loop.DebugAdvance();
        loop.DebugAdvance();
        // 进入结界：把关卡层切到 Dungeon1（运行时由 SceneFlow 自动切）
        SwitchLevel(boot, "Dungeon1");
        boot.Tick(0.016f);
        Shot(boot, loop, "04_dungeon");

        loop.DebugStep(0, 77); loop.DebugStep(0, 77);
        boot.Tick(0.016f);
        Shot(boot, loop, "05_dungeon_move");

        Debug.Log("[Capture] all done, " + Dir);
    }

    /// <summary>Edit 模式下手动切换关卡层（模拟运行时的 SceneFlow）。</summary>
    static void SwitchLevel(GameBootstrap boot, string sceneName)
    {
        for (int i = UnityEngine.SceneManagement.SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (s.name != "Boot")
                EditorSceneManager.CloseScene(s, true);
        }
        EditorSceneManager.OpenScene("Assets/Scenes/" + sceneName + ".unity",
                                    OpenSceneMode.Additive);
        boot.RebindLevel();
    }

    static Camera EnsureUiCam()
    {
        if (_uiCam != null) return _uiCam;
        var go = new GameObject("CaptureUiCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 540f;          // 1080 逻辑高 → 1 unit = 1 px
        cam.clearFlags = CameraClearFlags.Depth;
        cam.cullingMask = 1 << UiLayer;       // 只画 UI 层
        cam.depth = 10f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 100f;
        cam.rect = new Rect(0f, 0f, 1f, 1f);
        go.transform.position = new Vector3(0f, 0f, -10f);
        _uiCam = cam;
        return cam;
    }

    static void SetLayerRecursive(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i), layer);
    }

    internal static void Shot(GameBootstrap boot, GameLoop loop, string name)
    {
        var cam = boot.Cam;
        var canvas = boot.Canvas;
        if (cam == null || canvas == null) throw new System.Exception("camera/canvas missing");

        var snap = loop.Snap;
        bool inDungeon = snap.State == LianNative.GS_DUNGEON;
        int mapW = inDungeon ? 40 : 46;
        int mapH = inDungeon ? 16 : 22;

        var uiCam = EnsureUiCam();

        // 保存状态
        var oldMode = canvas.renderMode;
        var oldCam = canvas.worldCamera;
        var oldPlane = canvas.planeDistance;
        var oldRect = cam.rect;
        var oldAspect = cam.aspect;
        var oldSize = cam.orthographicSize;
        var oldPos = cam.transform.position;

        // 地图相机：视口占上方 (H-HudPx)，底部 150px 留给 HUD
        float viewH = H - HudPx;
        float aspect = W / viewH;
        cam.rect = new Rect(0f, HudPx / (float)H, 1f, viewH / H);
        cam.aspect = aspect;
        float sizeByH = mapH * 0.5f * 1.04f;
        float sizeByW = mapW * 0.5f / aspect * 1.04f;
        cam.orthographicSize = Mathf.Max(sizeByH, sizeByW);
        cam.transform.position = new Vector3(mapW * 0.5f, mapH * 0.5f, oldPos.z);

        // UI：把 Canvas 及其子物体挪到 UI 层，交给专用正交相机全屏渲染
        SetLayerRecursive(canvas.transform, UiLayer);
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = uiCam;
        canvas.planeDistance = 1f;
        uiCam.orthographicSize = H * 0.5f;
        Canvas.ForceUpdateCanvases();

        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 1;

        // 1) 地图
        var prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = null;

        // 2) UI 叠加（Depth 清深，保颜色）
        uiCam.targetTexture = rt;
        uiCam.Render();
        uiCam.targetTexture = null;
        Canvas.ForceUpdateCanvases();

        // 3) 读回
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;

        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        Debug.Log("[Capture] saved " + name + ".png  state=" + snap.State + " map=" + mapW + "x" + mapH);

        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);

        // 还原
        cam.rect = oldRect;
        cam.aspect = oldAspect;
        cam.orthographicSize = oldSize;
        cam.transform.position = oldPos;
        canvas.renderMode = oldMode;
        canvas.worldCamera = oldCam;
        canvas.planeDistance = oldPlane;
    }
}
