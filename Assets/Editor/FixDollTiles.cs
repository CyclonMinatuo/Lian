using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 敌人瓦片（b/r/s/f/S/B）和出生点瓦片（P）只承担"告诉逻辑层这里有什么"，
/// 视觉上已经有实体立绘了，所以把它们的颜色压透明，避免地图上多出一块色块底座。
///
/// 菜单：Lian ▸ 7. 敌人瓦片透明化
/// </summary>
public static class FixDollTiles
{
    static readonly string[] Names =
    {
        "Tile_DollBlank", "Tile_DollRage", "Tile_DollSorrow",
        "Tile_DollFear", "Tile_DollSane", "Tile_DollBoss",
        "Tile_Spawn", "Tile_Npc",
    };

    [MenuItem("Lian/7. 敌人瓦片透明化")]
    public static void Run()
    {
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
            if (tile.color.a > 0.001f)
            {
                tile.color = new Color(tile.color.r, tile.color.g, tile.color.b, 0f);
                EditorUtility.SetDirty(tile);
                changed.Add(name);
            }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Tiles] 已透明化 " + changed.Count + " 个瓦片：" + string.Join(", ", changed.ToArray()));

        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
