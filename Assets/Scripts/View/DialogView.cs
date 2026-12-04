using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 对话层：逐行显示（与原版 _getch 阻塞对话同节奏），由 GameLoop 送入 Advance/Choose。
/// 面板与文字全部在场景 Canvas 下预摆，字号/位置/宽度/颜色可直接改。
/// </summary>
public class DialogView : MonoBehaviour
{
    [Header("对话框（场景里预摆）")]
    public GameObject root;
    public Text line;
    public Text choices;
    public Text hint;

    [Header("选项文案（可改）")]
    public string choiceText =
        "[1] 直接入殓（记忆 -10，获得线索）        [2] 寻找别的解法（记忆 +15）";

    public void Refresh(LianSnapshot snap)
    {
        if (root == null) return;

        bool show = snap.DlgActive != 0;
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) return;

        if (line != null) line.text = snap.DialogLine(snap.DlgI);

        if (snap.DlgChoices != 0)
        {
            if (choices != null) { choices.gameObject.SetActive(true); choices.text = choiceText; }
            if (hint != null) hint.text = "按 1 / 2 选择";
        }
        else
        {
            if (choices != null) choices.gameObject.SetActive(false);
            if (hint != null) hint.text = snap.DlgI < snap.DlgN - 1 ? "空格 / 回车 继续" : "空格 / 回车 关闭";
        }
    }
}
