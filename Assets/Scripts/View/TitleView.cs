using UnityEngine;

/// <summary>
/// 标题画面：整屏黑底 + 标题排版，按任意键进入表世界。
/// 所有文字都在场景 Canvas 下预摆，位置/字号/文案可直接改。
/// </summary>
public class TitleView : MonoBehaviour
{
    [Header("标题画面根节点（场景里预摆，默认隐藏）")]
    public GameObject root;

    /// <summary>开场动画播放期间由 GameBootstrap 置 true，临时压住标题。</summary>
    [HideInInspector] public bool suppressed;

    public void Refresh(LianSnapshot snap)
    {
        if (root == null) return;
        bool show = snap.State == LianNative.GS_TITLE && !suppressed;
        if (root.activeSelf != show) root.SetActive(show);
    }
}
