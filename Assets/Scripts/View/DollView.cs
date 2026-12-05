using UnityEngine;

/// <summary>
/// 人偶外观。挂在 Doll0~Doll9 上，同时管血条的两块颜色/尺寸。
/// </summary>
[DisallowMultipleComponent]
public class DollView : EntitySpriteView
{
    [Header("按种类着色")]
    public Color blankColor = new Color(0.85f, 0.85f, 0.88f, 1f);
    public Color rageColor = new Color(1f, 0.27f, 0.27f, 1f);
    public Color sorrowColor = new Color(0.40f, 0.62f, 1f, 1f);
    public Color fearColor = new Color(0.70f, 0.42f, 1f, 1f);
    public Color forgetColor = new Color(1f, 0.90f, 0.40f, 1f);

    /// <summary>按 DollKind 取颜色（0=blank 1=rage 2=sorrow 3=fear 4=forget）。</summary>
    public Color ColorFor(int kind)
    {
        switch (kind)
        {
            case 1: return rageColor;
            case 2: return sorrowColor;
            case 3: return fearColor;
            case 4: return forgetColor;
            default: return blankColor;
        }
    }

    [Header("血条")]
    public float hpBarWidth = 0.9f;
    public float hpBarHeight = 0.12f;
    public Color hpBarBgColor = new Color(0.1f, 0.1f, 0.1f, 0.9f);
    public Color hpBarFillColor = new Color(1f, 0.25f, 0.25f, 1f);

    [Tooltip("血条中间填充的相对高度（占条的百分比）")]
    [Range(0.2f, 1f)] public float hpBarFillThickness = 0.7f;

    [Header("动作帧（留空则用色块）")]
    public Sprite[] blankFrames;
    public Sprite[] rageFrames;
    public Sprite[] sorrowFrames;
    public Sprite[] fearFrames;
    [Tooltip("最终 BOSS「遗忘」")]
    public Sprite[] forgetFrames;

    [Tooltip("待机帧播放速度（帧/秒）")]
    [Min(0.5f)] public float idleFps = 4f;

    /// <summary>按 DollKind 取待机帧；没有素材的种类返回 null（退回色块）。</summary>
    public Sprite[] FramesFor(int kind)
    {
        switch (kind)
        {
            case 0: return blankFrames;
            case 1: return rageFrames;
            case 2: return sorrowFrames;
            case 3: return fearFrames;
            case 4: return forgetFrames;
            default: return null;
        }
    }

    [Header("血条对象（留空则按名字找 DollHpBg{i} / DollHpFill{i}）")]
    public SpriteRenderer hpBarBg;
    public SpriteRenderer hpBarFill;

    public void ApplyBar()
    {
        if (hpBarBg != null)
        {
            var bgView = hpBarBg.GetComponent<EntitySpriteView>();
            hpBarBg.color = bgView != null ? bgView.baseColor : hpBarBgColor;
            hpBarBg.transform.localScale = new Vector3(hpBarWidth, hpBarHeight, 1f);
        }
        if (hpBarFill != null)
        {
            var fillView = hpBarFill.GetComponent<EntitySpriteView>();
            hpBarFill.color = fillView != null ? fillView.baseColor : hpBarFillColor;
            hpBarFill.transform.localScale = new Vector3(hpBarWidth, hpBarHeight * hpBarFillThickness, 1f);
        }
    }
}
