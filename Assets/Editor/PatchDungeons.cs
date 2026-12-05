using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// 只重绘 Dungeon3~6 的 Tilemap 内容，不动场景结构与其他对象。
// 用于 lian.c 的地图数据改动后同步到场景（比全量重建安全）。
public static class PatchDungeons
{
    [MenuItem("Lian/15. 同步结界 3~6 地图")]
    public static void Run()
    {
        var dict = LoadTileDict();
        PatchOne("Dungeon3", DefaultMaps.Dg3, dict);
        PatchOne("Dungeon4", DefaultMaps.Dg4, dict);
        PatchOne("Dungeon5", DefaultMaps.Dg5, dict);
        PatchOne("Dungeon6", DefaultMaps.Dg6, dict);
        AssetDatabase.SaveAssets();
        Debug.Log("[Patch] Dungeon3~6 已按 DefaultMaps 重绘");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static Dictionary<char, LevelTile> LoadTileDict()
    {
        var dict = new Dictionary<char, LevelTile>();
        var names = new Dictionary<string, char>
        {
            { "Tile_WallCity", '#' }, { "Tile_FloorCity", '.' }, { "Tile_Bridge", '=' },
            { "Tile_Gate1", '1' }, { "Tile_Gate2", '2' }, { "Tile_Gate3", '3' },
            { "Tile_Gate4", '4' }, { "Tile_Gate5", '5' }, { "Tile_Gate6", '6' },
            { "Tile_Npc", 'T' },
            { "Tile_WallDg", 'W' },          // 占位，下面单独映射
            { "Tile_FloorDg", 'F' },
            { "Tile_Exit", 'E' }, { "Tile_Clue", 'C' }, { "Tile_Spawn", 'P' },
            { "Tile_DollBlank", 'b' }, { "Tile_DollRage", 'r' }, { "Tile_DollSorrow", 's' },
            { "Tile_DollFear", 'f' }, { "Tile_DollSane", 'S' }, { "Tile_DollBoss", 'B' },
        };
        foreach (var kv in names)
        {
            var t = AssetDatabase.LoadAssetAtPath<LevelTile>("Assets/Art/Tiles/" + kv.Key + ".asset");
            if (t != null) dict[kv.Value] = t;
            else Debug.LogWarning("[Patch] 缺瓦片 " + kv.Key);
        }

        // 结界里 '#' 用 Tile_WallDg、'.' 用 Tile_FloorDg
        var wallDg = AssetDatabase.LoadAssetAtPath<LevelTile>("Assets/Art/Tiles/Tile_WallDg.asset");
        var floorDg = AssetDatabase.LoadAssetAtPath<LevelTile>("Assets/Art/Tiles/Tile_FloorDg.asset");
        if (wallDg != null) dict['#'] = wallDg;
        if (floorDg != null) dict['.'] = floorDg;
        return dict;
    }

    static void PatchOne(string sceneName, string[] rows, Dictionary<char, LevelTile> dict)
    {
        string path = "Assets/Scenes/" + sceneName + ".unity";
        if (!File.Exists(path))
        {
            Debug.LogWarning("[Patch] 场景不存在: " + path);
            return;
        }
        var scene = EditorSceneManager.OpenScene(path);
        Tilemap tm = Object.FindObjectOfType<Tilemap>();
        if (tm == null)
        {
            Debug.LogWarning("[Patch] " + sceneName + " 里没有 Tilemap");
            return;
        }

        tm.ClearAllTiles();
        LevelTile floor;
        dict.TryGetValue('.', out floor);
        for (int y = 0; y < rows.Length; y++)
        {
            int cellY = rows.Length - 1 - y;
            string row = rows[y];
            for (int x = 0; x < row.Length; x++)
            {
                char c = row[x];
                LevelTile t;
                if (!dict.TryGetValue(c, out t)) t = floor;
                if (t != null) tm.SetTile(new Vector3Int(x, cellY, 0), t);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Patch] " + sceneName + " 重绘完成（" + rows.Length + " 行）");
    }
}
