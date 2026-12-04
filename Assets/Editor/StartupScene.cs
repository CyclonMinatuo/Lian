using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 编辑器启动时自动打开 Boot 场景（开始界面），
/// 避免上次关掉编辑器时停在某个关卡场景、下次直接进关卡。
/// 只在本进程第一次域重载时执行一次。
/// </summary>
[InitializeOnLoad]
public static class StartupScene
{
    const string BootPath = "Assets/Scenes/Boot.unity";

    static StartupScene()
    {
        if (SessionState.GetBool("Lian.StartupDone", false)) return;
        SessionState.SetBool("Lian.StartupDone", true);
        EditorApplication.delayCall += TryOpen;
    }

    [MenuItem("Lian/9. 打开开始界面场景", priority = 9)]
    public static void OpenManually()
    {
        if (EditorApplication.isPlaying) return;
        EditorSceneManager.OpenScene(BootPath);
    }

    static void TryOpen()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), BootPath))) return;

        var scene = SceneManager.GetActiveScene();
        if (scene.path == BootPath) return;

        EditorSceneManager.OpenScene(BootPath);
        Debug.Log("[Lian] 已自动打开开始界面场景 Boot.unity");
    }
}
