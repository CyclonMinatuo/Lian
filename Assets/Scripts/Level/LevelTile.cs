using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 关卡地形瓦片。symbol 是传给 C 逻辑层的字符（与 Native/lian.c 的字符表一致）：
/// '#' 墙 / '.' 地面 / '=' 桥 / '1''2''3' 结界入口 / 'T' 流浪者 / 'P' 出生点
/// 'E' 出口 / 'C' 日志碎片 / 'b''r''s''f' 人偶 / 'S' 理智人偶 / 'B' 最终 BOSS
/// 在 Tile Palette 里刷格子 = 直接编辑 C 逻辑用到的地图数据，所见即所得。
/// 注意：symbol 用 string 而不是 char —— Unity 不序列化 char 字段。
/// </summary>
[CreateAssetMenu(menuName = "Lian/Level Tile", fileName = "Tile_")]
public class LevelTile : Tile
{
    [Tooltip("传给 C 逻辑层的字符（只取第一个字符）")]
    public string symbol = ".";

    [Tooltip("给关卡编辑器看的中文名")]
    public string displayName = "";

    /// <summary>传给 C 的那一个字符；空则按地面 '.' 处理。</summary>
    public char SymbolChar
    {
        get { return string.IsNullOrEmpty(symbol) ? '.' : symbol[0]; }
    }
}
