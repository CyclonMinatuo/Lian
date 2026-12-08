using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Windows 打包入口。菜单：Lian / 20. 构建 Windows 包
/// 命令行：Unity.exe -batchmode -quit -projectPath O:/Unity/Lian -executeMethod BuildGame.Run -logFile .../build.log
/// </summary>
public static class BuildGame
{
    const string OutDir = "Build";
    const string ExeName = "Lian.exe";

    [MenuItem("Lian/20. 构建 Windows 包")]
    public static void Run()
    {
        // 1. 收集启用的场景
        var scenes = new List<string>();
        foreach (var s in EditorBuildSettings.scenes)
            if (s.enabled) scenes.Add(s.path);

        if (scenes.Count == 0)
        {
            Debug.LogError("[Build] EditBuildSettings 里没有启用的场景，中止");
            Exit(1);
            return;
        }
        Debug.Log("[Build] 场景 " + scenes.Count + " 个: " + string.Join(", ", scenes));

        // 2. 玩家设置
        PlayerSettings.companyName = "Lian";
        PlayerSettings.productName = "殓";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;

        // 3. 输出目录
        Directory.CreateDirectory(OutDir);
        string exe = Path.Combine(OutDir, ExeName);
        Debug.Log("[Build] 输出 " + Path.GetFullPath(exe));

        // 4. 构建
        var opts = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = exe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };

        var report = BuildPipeline.BuildPlayer(opts);
        var sum = report.summary;

        Debug.Log(string.Format(
            "[Build] 结果={0} 大小={1:F1} MB 耗时={2:F0} s 错误={3} 警告={4}",
            sum.result, sum.totalSize / 1048576f, sum.totalTime.TotalSeconds,
            sum.totalErrors, sum.totalWarnings));

        if (sum.result == BuildResult.Succeeded)
            Debug.Log("[Build] 成功: " + Path.GetFullPath(exe));
        else
            Debug.LogError("[Build] 失败，详见上方日志");

        Exit(sum.result == BuildResult.Succeeded ? 0 : 1);
    }

    static void Exit(int code)
    {
        // 只在 batchmode 下退出，避免从菜单点的时候把编辑器关掉
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
