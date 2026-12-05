using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 把 Assets/Art/Sprites/Enemies 下的敌人动作帧接进 Boot.unity 的 DollView。
/// 菜单：Lian ▸ 6. 应用敌人动作帧
///
/// 处理要点：
///  1) PPU 按纹理高度反算（height / 2.069），让 263~322px 的四套素材都显示成 2.07 格；
///  2) pivot 放底部中点，敌人脚底贴格子中心；
///  3) 每帧统一按 Time.time 循环播放，不用 Animator。
/// </summary>
public static class EnemyAnimSetup
{
    /// <summary>被其它 Editor 流程调用时置 true，避免提前退出编辑器。</summary>
    public static bool SuppressExit;
    const string EnemyDir = "Assets/Art/Sprites/Enemies";
    const string BootScene = "Assets/Scenes/Boot.unity";
    const float TargetCells = 300f / 145f;   // 与玩家 walk 帧同一基准：2.069 格
    const float BossCells = 4.2f;            // 最终 BOSS 显示高度（格）

    /// <summary>按文件名决定显示高度：boss_* 用 4.2 格，其余 2.069 格。</summary>
    static float CellsFor(string assetPath)
    {
        return Path.GetFileName(assetPath).StartsWith("boss_") ? BossCells : TargetCells;
    }

    [MenuItem("Lian/6. 应用敌人动作帧")]
    public static void Apply()
    {
        if (!Directory.Exists(EnemyDir))
        {
            Debug.LogError("[Enemy] 目录不存在: " + EnemyDir);
            Finish(1);
            return;
        }

        var groups = new Dictionary<string, List<Sprite>>();
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { EnemyDir });
        foreach (var g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;

                // 用 PNG 文件头读真实像素高，别用 AssetDatabase.LoadAssetAtPath：
                // 首次导入时纹理可能还没落地，所有路径会拿到同一个 256×256 占位对象。
                var size = PngSize(path);
                imp.spritePixelsPerUnit = size.y > 0 ? size.y / CellsFor(path) : 145f;

                var ts = new TextureImporterSettings();
                imp.ReadTextureSettings(ts);
                ts.spriteAlignment = (int)SpriteAlignment.Custom;
                ts.spritePivot = new Vector2(0.5f, 0f);
                imp.SetTextureSettings(ts);
                imp.filterMode = Path.GetFileName(path).StartsWith("boss_") ? FilterMode.Point : FilterMode.Bilinear;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }

            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) continue;

            string name = Path.GetFileNameWithoutExtension(path);   // enemy_blank_0
            int cut = name.LastIndexOf('_');
            if (cut <= 0) continue;
            string kind = name.Substring(0, cut);                    // enemy_blank
            if (!groups.ContainsKey(kind)) groups[kind] = new List<Sprite>();
            groups[kind].Add(sp);
        }

        foreach (var kv in groups)
            kv.Value.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        var scene = EditorSceneManager.OpenScene(BootScene);
        var dolls = Object.FindObjectsOfType<DollView>();
        if (dolls == null || dolls.Length == 0)
        {
            Debug.LogError("[Enemy] Boot.unity 里找不到 DollView");
            Finish(1);
            return;
        }

        var blank = Get(groups, "enemy_blank");
        var rage = Get(groups, "enemy_rage");
        var sorrow = Get(groups, "enemy_sorrow");
        var fear = Get(groups, "enemy_fear");
        var forget = Get(groups, "boss_forget");

        foreach (var dv in dolls)
        {
            dv.blankFrames = blank;
            dv.rageFrames = rage;
            dv.sorrowFrames = sorrow;
            dv.fearFrames = fear;
            dv.forgetFrames = forget;
            dv.idleFps = 4f;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log(string.Format(
            "[Enemy] 已应用到 {0} 个 DollView：blank={1} rage={2} sorrow={3} fear={4} forget={5}",
            dolls.Length, blank.Length, rage.Length, sorrow.Length, fear.Length, forget.Length));

        Finish(0);
    }

    static Sprite[] Get(Dictionary<string, List<Sprite>> map, string key)
    {
        List<Sprite> list;
        if (map.TryGetValue(key, out list)) return list.ToArray();
        Debug.LogWarning("[Enemy] 缺少分组 " + key);
        return new Sprite[0];
    }

    /// <summary>读 PNG 的 IHDR 拿宽高（大端 4 字节，偏移 16/20）。</summary>
    static Vector2Int PngSize(string assetPath)
    {
        try
        {
            var bytes = File.ReadAllBytes(assetPath);
            if (bytes.Length < 24) return Vector2Int.zero;
            int w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            return new Vector2Int(w, h);
        }
        catch
        {
            return Vector2Int.zero;
        }
    }

    static void Finish(int code)
    {
        if (Application.isBatchMode && !SuppressExit) EditorApplication.Exit(code);
    }
}
