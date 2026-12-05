using UnityEditor;
using UnityEngine;

/// <summary>生成/更新六个入口瓦片 Tile_Gate1~6（symbol 分别为 1~6）。</summary>
public static class GateTiles
{
    [MenuItem("Lian/13. 生成六个入口瓦片")]
    public static void Create()
    {
        var baseTile = AssetDatabase.LoadAssetAtPath<LevelTile>("Assets/Art/Tiles/Tile_Gate.asset");
        if (baseTile == null)
        {
            Debug.LogError("[Gate] 找不到 Assets/Art/Tiles/Tile_Gate.asset");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        for (int n = 1; n <= 6; n++)
        {
            var path = "Assets/Art/Tiles/Tile_Gate" + n + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<LevelTile>(path);
            if (tile == null)
            {
                tile = Object.Instantiate(baseTile);
                tile.name = "Tile_Gate" + n;
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.symbol = n.ToString();
            EditorUtility.SetDirty(tile);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Gate] 已生成/更新 Tile_Gate1~6（symbol 1..6）");

        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
