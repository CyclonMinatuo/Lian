using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 一张关卡地图层。挂在 CityMap / Dg1Map / Dg2Map / Dg3Map 上，
/// 声明它是哪张地图、初始是否隐藏；MapView 按这里的信息绑定和切换。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Tilemap))]
public class MapLayerView : MonoBehaviour
{
    public enum LayerKind
    {
        City = 0,
        Dungeon1 = 1,
        Dungeon2 = 2,
        Dungeon3 = 3,
        Dungeon4 = 4,
        Dungeon5 = 5,
        Dungeon6 = 6,
    }

    [Header("这是哪张地图")]
    public LayerKind kind = LayerKind.City;

    [Header("绑定")]
    [Tooltip("对应 LevelTile 资源集；留空则用 GameBootstrap 上的 tileSet")]
    public LevelTile[] tileSet;

    [Header("运行行为")]
    [Tooltip("进 Play 时默认隐藏（结界层一般勾上）")]
    public bool hiddenAtStart = false;

    Tilemap _tilemap;

    public Tilemap Tilemap
    {
        get
        {
            if (_tilemap == null) _tilemap = GetComponent<Tilemap>();
            return _tilemap;
        }
    }

    public bool IsDungeon { get { return kind != LayerKind.City; } }

    /// <summary>城市场景用 1，结界用 2/3/4（与 C 侧 dg idx + 1 对齐）。</summary>
    public int DungeonIndex { get { return (int)kind - 1; } }
}
