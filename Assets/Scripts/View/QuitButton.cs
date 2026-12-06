using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 右上角常驻的「退出」按钮。
/// 编辑器里点它停止 Play；打包后调用 Application.Quit()。
/// 用代码创建（不走场景），这样任意场景/分辨率都能用；样式可在 Inspector 里改。
/// </summary>
public class QuitButton : MonoBehaviour
{
    public Font font;
    public int fontSize = 20;
    public Color textColor = new Color(0.82f, 0.84f, 0.90f, 1f);
    public Color backgroundColor = new Color(0.16f, 0.16f, 0.20f, 0.85f);

    public static QuitButton Create(Transform parent, Font font)
    {
        var go = new GameObject("QuitButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -20f);
        rt.sizeDelta = new Vector2(104f, 40f);

        var img = go.GetComponent<Image>();
        img.color = new Color(0.16f, 0.16f, 0.20f, 0.85f);
        img.raycastTarget = true;

        var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        txtGo.transform.SetParent(go.transform, false);
        var trt = (RectTransform)txtGo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        var text = txtGo.GetComponent<Text>();
        text.text = "退出";
        text.font = font;
        text.fontSize = 20;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.82f, 0.84f, 0.90f, 1f);
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        var qb = go.AddComponent<QuitButton>();
        qb.font = font;
        go.GetComponent<Button>().onClick.AddListener(qb.Quit);

        Debug.Log("[Quit] 退出按钮已创建");
        return qb;
    }

    public void Quit()
    {
        Debug.Log("[Quit] 退出游戏");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
