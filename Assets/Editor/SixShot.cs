using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>截四个新结界（Dungeon1~6 中的 4/5/6 各一张，外带 Dungeon1 对照）。</summary>
public static class SixShot
{
    [MenuItem("Lian/14. 截图：六个结界")]
    public static void Run()
    {
        int code = 0;
        try { RunInner(); }
        catch (System.Exception e)
        {
            Debug.LogError("[SixShot] FAILED " + e);
            code = 1;
        }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static void RunInner()
    {
        var dir = Path.Combine(Application.dataPath, "../Screenshots");
        Directory.CreateDirectory(dir);

        EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Dungeon1.unity", OpenSceneMode.Additive);

        var boot = Object.FindObjectOfType<GameBootstrap>();
        if (boot == null) throw new System.Exception("GameBootstrap not found");
        if (boot.intro != null) boot.intro.playOnStart = false;   // 截图不需要开场动画
        boot.Init();
        var loop = boot.Loop;
        if (loop == null) throw new System.Exception("GameLoop missing");
        loop.Init();
        if (!loop.Ready) throw new System.Exception("GameLoop not ready: " + loop.InitError);
        loop.Paused = true;
        boot.Tick(0.016f);

        for (int idx = 0; idx < 6; idx++)
        {
            // 切到该关的场景（先关掉除 Boot 外的所有层）
            SwitchLevel(boot, "Dungeon" + (idx + 1));
            boot.Tick(0.016f);
            loop.DebugAdvance();
            boot.Tick(0.016f);
            CaptureTool.Shot(boot, loop, "d" + (idx + 1));
            Debug.Log("[SixShot] Dungeon" + (idx + 1) + " state=" + loop.Snap.State + " dg=" + loop.Snap.DgIdx);
        }

        Debug.Log("[SixShot] all done -> " + dir);
    }

    static void SwitchLevel(GameBootstrap boot, string sceneName)
    {
        for (int i = UnityEngine.SceneManagement.SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (s.name != "Boot") EditorSceneManager.CloseScene(s, true);
        }
        EditorSceneManager.OpenScene("Assets/Scenes/" + sceneName + ".unity", OpenSceneMode.Additive);
        boot.RebindLevel();
    }
}
