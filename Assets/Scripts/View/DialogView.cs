using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 对话层：逐行显示（与原版 _getch 阻塞对话同节奏），由 GameLoop 送入 Advance/Choose。
/// 面板与文字全部在场景 Canvas 下预摆，字号/位置/宽度/颜色可直接改。
/// 打字机效果：一行文字逐字出现，每 N 个字播一声提示音。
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

    [Header("打字机")]
    [Tooltip("每个字的间隔（秒）")]
    [Range(0.005f, 0.2f)] public float typeInterval = 0.035f;
    [Tooltip("每几个字播一次提示音（0 = 不播）")]
    [Range(0, 8)] public int sfxEveryChars = 2;
    [Tooltip("逐字音的音量倍率")]
    [Range(0f, 1f)] public float typeSfxVolume = 0.4f;
    [Tooltip("提示音名称（Resources/Audio/SFX 下）")]
    public string typeSfxName = "sfx_dialog_blip";

    int _lineIndex = -1;
    string _full = "";
    int _shown;
    float _timer;

    public void Refresh(LianSnapshot snap)
    {
        if (root == null) return;

        bool show = snap.DlgActive != 0;
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) { _lineIndex = -1; return; }

        // 换行：重置打字进度
        if (snap.DlgI != _lineIndex)
        {
            _lineIndex = snap.DlgI;
            _full = snap.DialogLine(snap.DlgI) ?? "";
            _shown = 0;
            _timer = 0f;
        }

        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f)
        {
            // Edit 模式（batchmode 截图）没有时间推进，直接整行显示
            _shown = _full.Length;
        }
        else if (_shown < _full.Length)
        {
            _timer += dt;
            int guard = 0;
            while (_timer >= typeInterval && _shown < _full.Length && guard++ < 512)
            {
                _timer -= typeInterval;
                _shown++;
                if (sfxEveryChars > 0 && (_shown % sfxEveryChars) == 0
                    && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx(typeSfxName, typeSfxVolume);
                }
            }
        }

        if (line != null)
        {
            int n = Mathf.Clamp(_shown, 0, _full.Length);
            line.text = n >= _full.Length ? _full : _full.Substring(0, n);
        }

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
