using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// uGUI 搭建小工具。只在「生成场景」（Editor 工具）和兜底路径里用；
/// 游戏运行时不会调用它——所有 UI 都是场景里已有的对象。
/// </summary>
public static class UIFactory
{
    public static RectTransform Rect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static RectTransform Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 anchoredPos, Vector2 size, Color color)
    {
        var rt = Rect(parent, name);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    public static Text Label(Transform parent, Font font, string text, int size, Vector2 anchor,
        Vector2 anchoredPos, Vector2 boxSize, TextAnchor align, Color color)
    {
        var rt = Rect(parent, "Label");
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = boxSize;
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.text = text;
        t.alignment = align;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>左下角锚定的进度条底+填充块（pivot 在左边，宽度即比例）。</summary>
    public static Image Bar(Transform parent, string name, Vector2 anchoredPos, float maxW, float h, Color color)
    {
        var bg = Rect(parent, name + "Bg");
        bg.anchorMin = Vector2.zero;
        bg.anchorMax = Vector2.zero;
        bg.pivot = Vector2.zero;
        bg.anchoredPosition = anchoredPos;
        bg.sizeDelta = new Vector2(maxW, h);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0.12f, 0.12f, 0.15f, 0.95f);
        bgImg.raycastTarget = false;

        var fill = Rect(bg, name + "Fill");
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(0f, 0.5f);
        fill.anchoredPosition = Vector2.zero;
        fill.sizeDelta = new Vector2(maxW, 0f);
        var img = fill.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }
}
