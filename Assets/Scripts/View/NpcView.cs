using UnityEngine;

/// <summary>
/// 城里老大爷（地图上的 'T'）的待机动画。
/// 位置由 EntityView 按城市 Tilemap 里的 'T' 自动定位，策划改了地图它自己会跟过去。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class NpcView : MonoBehaviour
{
    [Header("待机帧（留空则用色块）")]
    public Sprite[] frames;

    [Tooltip("播放速度（帧/秒）")]
    [Min(0.5f)] public float fps = 3f;

    [Tooltip("整体缩放；1 = 素材原尺寸（已按 PPU 统一成约 2 格高）")]
    [Min(0.1f)] public float scale = 1f;

    public Color tint = Color.white;

    [Tooltip("相对格子的竖直偏移（格），正值向上")]
    public float yOffset = 0f;
}
