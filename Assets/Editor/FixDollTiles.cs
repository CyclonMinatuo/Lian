using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 敌人瓦片（b/r/s/f/S/B）和出生点瓦片（P/T）只承担"告诉逻辑层这里有什么"，
/// 视觉上已经有实体立绘了。
///
/// 注意：只把 Tile.color 的 alpha 设 0 并不能让瓦片消失——Tilemap 渲染时
/// tint 的 alpha 不参与剔除，结果是一块变暗的方块。正确做法是把 sprite 换成
/// 全透明贴图，这样 Tilemap 根本不画东西。
///
/// 菜单：Lian ▸ 7. 敌人瓦片透明化
/// </summary>
public static class FixDollTiles
{
    /// <summary>被其它 Editor 流程调用时置 true，避免提前退出编辑器。</summary>
    public static bool SuppressExit;

    static readonly string[] Names =
    {
        "Tile_DollBlank", "Tile_DollRage", "Tile_DollSorrow",
        "Tile_DollFear", "Tile_DollSane", "Tile_DollBoss",
        "Tile_Spawn", "Tile_Npc",
    };

    const string EmptyPath = "Assets/Art/Tiles/Tile_Empty.png";

    [MenuItem("Lian/7. 敌人瓦片透明化")]
    public static void Run()
    {
        var empty = EnsureEmptySprite();
        var changed = new List<string>();
        foreach (var name in Names)
        {
            string path = "Assets/Art/Tiles/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<LevelTile>(path);
            if (tile == null)
            {
                Debug.LogWarning("[Tiles] 找不到 " + path);
                continue;
            }

            bool dirty = false;
            if (tile.sprite != empty)
            {
                tile.sprite = empty;
                dirty = true;
            }
            if (tile.color.a > 0.001f)
            {
                tile.color = new Color(tile.color.r, tile.color.g, tile.color.b, 0f);
                dirty = true;
            }
            if (dirty)
            {
                EditorUtility.SetDirty(tile);
                changed.Add(name);
            }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Tiles] 已透明化 " + changed.Count + " 个瓦片：" + string.Join(", ", changed.ToArray()));

        if (Application.isBatchMode && !SuppressExit) EditorApplication.Exit(0);
    }

    static Sprite EnsureEmptySprite()
    {
        if (!File.Exists(EmptyPath))
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var px = new Color32[16 * 16];
            tex.SetPixels32(px);                       // 默认全 0，即完全透明
            tex.Apply();
            File.WriteAllBytes(EmptyPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(EmptyPath, ImportAssetOptions.ForceSynchronousImport);
        }

        var imp = AssetImporter.GetAtPath(EmptyPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16f;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(EmptyPath);
    }
}
