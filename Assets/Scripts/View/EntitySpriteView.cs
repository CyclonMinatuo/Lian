using UnityEngine;

/// <summary>
/// 场景内实体精灵的通用外观配置。挂在 Doll / Proj / 血条对象上，
/// 让你在 Inspector 里改基础颜色、缩放、层级，运行时不会被逻辑覆盖。
/// </summary>
[DisallowMultipleComponent]
public class EntitySpriteView : MonoBehaviour
{
    [Header("基础外观（运行时不覆盖）")]
    [Tooltip("基础颜色；状态色（硬直闪白、闪避半透明）在它之上计算")]
    public Color baseColor = Color.white;

    [Tooltip("0 = 保留 Transform 当前缩放；>0 则用它")]
    public float scale = 0f;

    public int sortingOrder = 0;

    [Header("状态色")]
    public Color hitFlashColor = Color.white;
    public Color stunColor = new Color(1f, 1f, 1f, 0.85f);

    SpriteRenderer _sr;

    public SpriteRenderer Renderer
    {
        get
        {
            if (_sr != null) return _sr;
            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            return _sr;
        }
    }

    void Awake()
    {
        Apply();
    }

    /// <summary>把 Inspector 上的设置写回 SpriteRenderer（只在 Awake / 手动调用时执行）。</summary>
    public void Apply()
    {
        var sr = Renderer;
        sr.color = baseColor;
        sr.sortingOrder = sortingOrder;
        if (scale > 0f)
            transform.localScale = Vector3.one * scale;
    }

    /// <summary>按状态取最终颜色：基础色 → 硬直闪白 → 其他。</summary>
    public Color ResolveColor(bool stunned)
    {
        if (stunned) return stunColor;
        return baseColor;
    }
}
