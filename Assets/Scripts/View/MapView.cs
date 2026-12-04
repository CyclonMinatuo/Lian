using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 地图层：由场景里的 Tilemap 驱动（不再运行时生成贴图）。
/// 关卡在 Scene 视图里用 Tile Palette 直接刷，Build 时把 Tilemap 内容按 symbol
/// 读成字符网格导入 C 逻辑层，做到"编辑器里画什么，逻辑就走什么"。
/// </summary>
public class MapView : MonoBehaviour
{
    [Header("关卡 Tilemap（Scene 里可编辑）")]
    public Tilemap CityMap;
    public Tilemap Dg1Map;
    public Tilemap Dg2Map;
    public Tilemap Dg3Map;

    [Header("地形瓦片集")]
    public LevelTile[] TileSet;

    [Tooltip("场景里的四张地图层；MapView 按它切显示")]
    public MapLayerView[] MapLayers;

    readonly Dictionary<char, LevelTile> _tiles = new Dictionary<char, LevelTile>();
    int _shownState = -99, _shownDg = -99;

    public int MapW { get; private set; } = LianNative.MAP_W;
    public int MapH { get; private set; } = LianNative.MAP_H;

    public void Bind(Tilemap city, Tilemap dg1, Tilemap dg2, Tilemap dg3, LevelTile[] tiles)
    {
        CityMap = city; Dg1Map = dg1; Dg2Map = dg2; Dg3Map = dg3;
        TileSet = tiles;
        EnsureDict();
    }

    /// <summary>按 MapLayers 里的 MapLayerView 重新绑定四张地图（关卡场景 additive 加载后调用）。</summary>
    public void BindFromLayers()
    {
        if (MapLayers == null) return;
        for (int i = 0; i < MapLayers.Length; i++)
        {
            var lv = MapLayers[i];
            if (lv == null) continue;
            switch (lv.kind)
            {
                case MapLayerView.LayerKind.City: CityMap = lv.Tilemap; break;
                case MapLayerView.LayerKind.Dungeon1: Dg1Map = lv.Tilemap; break;
                case MapLayerView.LayerKind.Dungeon2: Dg2Map = lv.Tilemap; break;
                case MapLayerView.LayerKind.Dungeon3: Dg3Map = lv.Tilemap; break;
            }
            if (lv.tileSet == null || lv.tileSet.Length == 0) lv.tileSet = TileSet;
        }
        _shownState = -99; _shownDg = -99;   // 强制下一帧重新切显隐
        EnsureDict();
    }

    public void Build()
    {
        EnsureDict();
    }

    void EnsureDict()
    {
        if (_tiles.Count > 0 || TileSet == null) return;
        foreach (var t in TileSet)
            if (t != null && !_tiles.ContainsKey(t.SymbolChar)) _tiles[t.SymbolChar] = t;
    }

    /// <summary>
    /// 读取场景 Tilemap 并导入 C 逻辑层。**必须在 Lian_Init 之前调用**，
    /// 否则 init_game 已经用内置地图初始化过了。
    /// 地图层通过各自的 MapLayerView 声明身份，改场景里的 Tilemap 就等于改逻辑数据。
    /// </summary>
    public static void ImportAll(MapLayerView[] layers, LevelTile[] tiles)
    {
        if (layers == null) return;
        for (int i = 0; i < layers.Length; i++)
        {
            var lv = layers[i];
            if (lv == null || lv.Tilemap == null) continue;
            if (lv.kind == MapLayerView.LayerKind.City)
                LianNative.Lian_LoadCity(ReadGrid(lv.Tilemap, LianNative.MAP_W, LianNative.MAP_H),
                                         LianNative.MAP_W, LianNative.MAP_H);
            else
                LianNative.Lian_LoadDungeon(lv.DungeonIndex,
                    ReadGrid(lv.Tilemap, LianNative.AR_W, LianNative.AR_H),
                    LianNative.AR_W, LianNative.AR_H);
        }
    }

    /// <summary>兼容旧签名。</summary>
    public static void ImportAll(Tilemap city, Tilemap dg1, Tilemap dg2, Tilemap dg3,
                                 LevelTile[] tiles)
    {
        var list = new System.Collections.Generic.List<MapLayerView>();
        AddLayer(list, city, MapLayerView.LayerKind.City);
        AddLayer(list, dg1, MapLayerView.LayerKind.Dungeon1);
        AddLayer(list, dg2, MapLayerView.LayerKind.Dungeon2);
        AddLayer(list, dg3, MapLayerView.LayerKind.Dungeon3);
        ImportAll(list.ToArray(), tiles);
    }

    static void AddLayer(System.Collections.Generic.List<MapLayerView> list, Tilemap tm,
                         MapLayerView.LayerKind kind)
    {
        if (tm == null) return;
        var lv = tm.GetComponent<MapLayerView>();
        if (lv == null) lv = tm.gameObject.AddComponent<MapLayerView>();
        lv.kind = kind;
        if (lv.Tilemap == null) return;
        list.Add(lv);
    }

    static byte[] ReadGrid(Tilemap tm, int w, int h)
    {
        var buf = new byte[w * h];
        for (int y = 0; y < h; y++)
        {
            int cellY = h - 1 - y;          // C 侧第 0 行在顶部，Tilemap 向下为负
            int off = y * w;
            for (int x = 0; x < w; x++)
            {
                var t = tm.GetTile<LevelTile>(new Vector3Int(x, cellY, 0));
                buf[off + x] = (byte)(t != null ? t.SymbolChar : '.');
            }
        }
        return buf;
    }

    /// <summary>字符网格 (x,y) → 世界坐标中心（y 轴翻转：C 侧第 0 行在顶部）。</summary>
    public Vector3 TileToWorld(int x, int y)
    {
        return new Vector3(x + 0.5f, MapH - 1 - y + 0.5f, 0f);
    }

    public void Refresh(LianSnapshot snap)
    {
        bool city = snap.State == LianNative.GS_CITY || snap.State == LianNative.GS_TITLE;
        MapW = city ? LianNative.MAP_W : LianNative.AR_W;
        MapH = city ? LianNative.MAP_H : LianNative.AR_H;

        int dg = city ? -1 : snap.DgIdx;
        if (snap.State == _shownState && dg == _shownDg) return;
        _shownState = snap.State; _shownDg = dg;

        SetActive(CityMap, city);
        SetActive(Dg1Map, dg == 0);
        SetActive(Dg2Map, dg == 1);
        SetActive(Dg3Map, dg == 2);
    }

    static void SetActive(Tilemap tm, bool on)
    {
        if (tm == null) return;
        if (tm.gameObject.activeSelf != on) tm.gameObject.SetActive(on);
    }

    /// <summary>把地图网格 dump 成字符串，供调试/日志使用。</summary>
    public string Dump(LianSnapshot snap)
    {
        bool city = snap.State == LianNative.GS_CITY || snap.State == LianNative.GS_TITLE;
        int w = city ? LianNative.MAP_W : LianNative.AR_W;
        int h = city ? LianNative.MAP_H : LianNative.AR_H;
        var sb = new StringBuilder();
        var grid = city ? snap.CityGrid : snap.Grid;
        for (int y = 0; y < h; y++)
        {
            int off = y * w;
            for (int x = 0; x < w; x++) sb.Append(off + x < grid.Length ? (char)grid[off + x] : '.');
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
