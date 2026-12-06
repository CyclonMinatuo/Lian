using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 音频资源与组件自检：Resource 加载数量、WAV 时长、场景里是否缺 AudioListener。
/// 菜单：Lian/18. 音频自检
/// </summary>
public static class AudioCheck
{
    public static void Run()
    {
        int code = 0;
        var sb = new StringBuilder();

        var sfx = Resources.LoadAll<AudioClip>("Audio/SFX");
        var bgm = Resources.LoadAll<AudioClip>("Audio/BGM");
        var amb = Resources.LoadAll<AudioClip>("Audio/Ambience");

        sb.AppendLine("[AudioCheck] SFX=" + sfx.Length + " BGM=" + bgm.Length + " Ambience=" + amb.Length);
        foreach (var c in sfx)
            sb.AppendLine("  sfx " + c.name + "  " + c.length.ToString("F2") + "s  " +
                          c.frequency + "Hz  " + c.channels + "ch");
        foreach (var c in bgm) sb.AppendLine("  bgm " + c.name + "  " + c.length.ToString("F2") + "s");
        foreach (var c in amb) sb.AppendLine("  amb " + c.name + "  " + c.length.ToString("F2") + "s");

        if (sfx.Length != 17) { sb.AppendLine("!! 期望 17 个 SFX"); code = 1; }

        // 场景里是否已有 AudioListener（运行时 GameBootstrap 会补，这里只报告）
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
        var listeners = Object.FindObjectsOfType<AudioListener>();
        sb.AppendLine("[AudioCheck] Boot.unity AudioListener 数量 = " + listeners.Length +
                      "（0 属正常，GameBootstrap.Build 会挂到主相机上）");
        var cams = Object.FindObjectsOfType<Camera>();
        sb.AppendLine("[AudioCheck] Boot.unity Camera 数量 = " + cams.Length);

        Debug.Log(sb.ToString());
        Debug.Log("[AudioCheck] " + (code == 0 ? "OK" : "FAILED"));
        EditorApplication.Exit(code);
    }
}
