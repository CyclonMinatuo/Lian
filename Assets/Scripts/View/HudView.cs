using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD 层：生命 / 体力 / 记忆三条状态栏 + 消息提示 + 结界名。
/// 所有控件都在场景 Canvas 下预先摆好，这里只按帧填充内容；
/// 字号、位置、颜色、宽度都可以在 Inspector 里直接改。
/// </summary>
public class HudView : MonoBehaviour
{
    [Header("底部状态栏")]
    public GameObject bottomBar;
    public Text hpLabel;
    public Image hpFill;
    public Text stamLabel;
    public Image stamFill;
    public Text memLabel;
    public Image memFill;

    [Header("右侧信息")]
    public Text zoneLabel;
    public Text hint;

    [Header("飘字消息（底栏上方）")]
    public Text msg;

    /// <summary>开场动画期间整层隐藏，避免盖住视频。</summary>
    public void SetVisible(bool visible)
    {
        if (bottomBar != null && bottomBar.activeSelf != visible) bottomBar.SetActive(visible);
        if (zoneLabel != null && zoneLabel.gameObject.activeSelf != visible) zoneLabel.gameObject.SetActive(visible);
        if (hint != null && hint.gameObject.activeSelf != visible) hint.gameObject.SetActive(visible);
        if (msg != null && msg.gameObject.activeSelf != visible) msg.gameObject.SetActive(visible);
    }

    public void Refresh(LianSnapshot snap)
    {
        if (hpLabel == null) return;

        hpLabel.text = "HP " + snap.Hp + "/" + snap.HpMax;
        stamLabel.text = "体力 " + snap.Stam;
        memLabel.text = "记忆 " + snap.Memory + "/" + Mathf.Max(1, snap.MemMax);

        SetBar(hpFill, snap.Hp / (float)Mathf.Max(1, snap.HpMax));
        SetBar(stamFill, snap.Stam / (float)Mathf.Max(1, snap.StamMax));
        SetBar(memFill, snap.Memory / (float)Mathf.Max(1, snap.MemMax));

        bool inDg = snap.State == LianNative.GS_DUNGEON;
        if (zoneLabel != null) zoneLabel.text = inDg ? snap.DgNameText : "表世界 · 桥";
        if (hint != null)
        {
            hint.text = inDg
                ? "WASD/方向键 移动    J 轻击  K 重击  L 闪避  空格 弹反  R 回溯"
                : "WASD/方向键 移动    E 交互    R 回溯";
            hint.text += "    碎片 " + snap.ClueCount + "/3";
        }

        if (msg != null)
        {
            bool showMsg = snap.MsgT > 0 && !string.IsNullOrEmpty(snap.MsgText);
            msg.text = showMsg ? snap.MsgText : string.Empty;
        }
    }

    /// <summary>填充块按父节点宽度等比缩放（父节点宽度可在 Scene 里随便改）。</summary>
    static void SetBar(Image img, float ratio)
    {
        if (img == null) return;
        var parent = img.transform.parent as RectTransform;
        float baseW = parent != null && parent.rect.width > 1f ? parent.rect.width : 280f;
        var rt = img.rectTransform;
        rt.sizeDelta = new Vector2(Mathf.Max(0.5f, baseW * Mathf.Clamp01(ratio)), 0f);
    }
}
