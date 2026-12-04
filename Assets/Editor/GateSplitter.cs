using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

/// <summary>
/// 修复：三个结界入口（1/2/3）共用同一个 Tile_Gate（symbol = "1"），
/// 导致进任何入口都导向结界 1。
/// 本工具生成 Tile_Gate1 / Tile_Gate2 / Tile_Gate3 三个外观相同、symbol 不同的瓦片，
/// 并只替换城市场景里对应格子的瓦片，其余地图内容一律不动。
/// </summary>
public static class GateSplitter
{
    const string TileDir = "Assets/Art/Tiles";
    const string ScenePath = "Assets/Scenes/Game.unity";

    [MenuItem("Lian/11. 拆分结界入口瓦片（1/2/3）", false, 11)]
    public static void Run()
    {
        var baseTile = AssetDatabase.LoadAssetAtPath<LevelTile>(TileDir + "/Tile_Gate.asset");
        if (baseTile == null) { Debug.LogError("[Gate] 找不到 Tile_Gate.asset"); Finish(1); return; }

        // 1) 生成三个带不同 symbol 的瓦片（已存在的覆盖更新）
        var gates = new LevelTile[3];
        for (int i = 0; i < 3; i++)
        {
            string path = TileDir + "/Tile_Gate" + (i + 1) + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<LevelTile>(path);
            bool isNew = t == null;
            if (isNew) t = ScriptableObject.CreateInstance<LevelTile>();
            t.sprite = baseTile.sprite;
            t.color = baseTile.color;
            t.transform = baseTile.transform;
            t.flags = baseTile.flags;
            t.colliderType = baseTile.colliderType;
            t.symbol = (i + 1).ToString();
            t.displayName = "结界入口 " + (i + 1);
            if (isNew) AssetDatabase.CreateAsset(t, path); else EditorUtility.SetDirty(t);
            gates[i] = t;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Gate] 已生成 Tile_Gate1/2/3（symbol = 1/2/3）");

        // 2) 打开城市场景，只改三个入口格子
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var layer = null as MapLayerView;
        foreach (var go in scene.GetRootGameObjects())
        {
            var lv = go.GetComponentInChildren<MapLayerView>(true);
            if (lv != null && lv.kind == MapLayerView.LayerKind.City) { layer = lv; break; }
        }
        if (layer == null) { Debug.LogError("[Gate] 城市场景里没找到 kind=City 的 MapLayerView"); Finish(1); return; }

        var tm = layer.GetComponent<Tilemap>();
        var rows = DefaultMaps.City;
        int h = rows.Length, w = rows[0].Length;
        int changed = 0;
        for (int y = 0; y < h; y++)
        {
            string row = rows[y];
            for (int x = 0; x < w && x < row.Length; x++)
            {
                char c = row[x];
                if (c != '1' && c != '2' && c != '3') continue;
                tm.SetTile(new Vector3Int(x, h - 1 - y, 0), gates[c - '1']);
                changed++;
                Debug.Log(string.Format("[Gate] ({0},{1}) 字符 '{2}' -> Tile_Gate{3}", x, y, c, c));
            }
        }
        tm.RefreshAllTiles();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Gate] 已替换 " + changed + " 个入口格子并保存场景");
        Finish(0);
    }

    static void Finish(int code)
    {
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
