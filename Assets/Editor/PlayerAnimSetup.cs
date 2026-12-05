using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 把 Assets/ArtSource/Actions 下的 Q 版动作帧接进 Boot.unity 的 PlayerView。
/// 菜单：Lian ▸ 5. 应用 Q 版动作帧
/// </summary>
public static class PlayerAnimSetup
{
    /// <summary>被其它 Editor 流程调用时置 true，避免提前退出编辑器。</summary>
    public static bool SuppressExit;
    const string AnimDir = "Assets/Art/Sprites/Actions";
    const string BootScene = "Assets/Scenes/Boot.unity";
    const float PPU = 145f;              // 300px 高 ≈ 2.07 格（行走帧的基准）
    const float TargetCells = 300f / 145f;

    [MenuItem("Lian/5. 应用 Q 版动作帧")]
    public static void Apply()
    {
        if (!Directory.Exists(AnimDir))
        {
            Debug.LogError("[Anim] 目录不存在: " + AnimDir);
            Finish(1);
            return;
        }

        var map = new Dictionary<string, Sprite>();
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { AnimDir });
        foreach (var g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                // 关键：PPU 按纹理实际高度反算，让每一帧都显示成 TargetCells 格高。
                // 待机帧 246px、行走帧 300px，若都写死 PPU=145，站着会比走路矮 22%。

                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null && tex.height > 0)
                    imp.spritePixelsPerUnit = tex.height / TargetCells;
                else
                    imp.spritePixelsPerUnit = PPU;
                // 脚底对齐格子中心：pivot 放到底部中点，否则 2 格高的角色会上下各溢出一格
                var ts = new TextureImporterSettings();
                imp.ReadTextureSettings(ts);
                ts.spriteAlignment = (int)SpriteAlignment.Custom;
                ts.spritePivot = new Vector2(0.5f, 0f);
                imp.SetTextureSettings(ts);
                imp.filterMode = FilterMode.Bilinear;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null) map[Path.GetFileNameWithoutExtension(path)] = sp;
        }

        var scene = EditorSceneManager.OpenScene(BootScene);
        var pv = Object.FindObjectOfType<PlayerView>();
        if (pv == null)
        {
            Debug.LogError("[Anim] Boot.unity 里找不到 PlayerView");
            Finish(1);
            return;
        }

        pv.idleFrames = PickOr(map, new[] { "idle_b", "idle_" }, 4);
        pv.walkRightFrames = Pick(map, "walk_right_", 6);
        pv.walkDownFrames = Pick(map, "walk_down_", 6);
        pv.walkLeftFrames = Pick(map, "walk_left_", 6);
        pv.walkUpFrames = Pick(map, "walk_up_", 6);
        pv.normalScale = 1f;
        pv.heavyScale = 1.15f;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log(string.Format(
            "[Anim] 已应用：idle={0} right={1} down={2} left={3} up={4}，PPU={5}",
            pv.idleFrames.Length, pv.walkRightFrames.Length, pv.walkDownFrames.Length,
            pv.walkLeftFrames.Length, pv.walkUpFrames.Length, PPU));

        Finish(0);
    }

    static Sprite[] Pick(Dictionary<string, Sprite> map, string prefix, int count)
    {
        var list = new List<Sprite>();
        for (int i = 0; i < count; i++)
        {
            Sprite sp;
            if (map.TryGetValue(prefix + i, out sp)) list.Add(sp);
            else Debug.LogWarning("[Anim] 缺少 " + prefix + i);
        }
        return list.ToArray();
    }

    static Sprite[] PickOr(Dictionary<string, Sprite> map, string[] prefixes, int count)
    {
        foreach (var p in prefixes)
        {
            bool all = true;
            for (int i = 0; i < count; i++) if (!map.ContainsKey(p + i)) { all = false; break; }
            if (all) return Pick(map, p, count);
        }
        return Pick(map, prefixes[0], count);
    }

    static void Finish(int code)
    {
        if (Application.isBatchMode && !SuppressExit) EditorApplication.Exit(code);
    }
}
