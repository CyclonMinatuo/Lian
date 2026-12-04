using UnityEngine;
using UnityEngine.UI;

/// <summary>Text 上的标记组件：方便在 Inspector 里看到它属于哪个视图。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Text))]
public class UiTextTag : MonoBehaviour
{
    [Tooltip("逻辑角色名，如 hud.hp / hud.stam / dialog.line / title.main")]
    public string role = "";
    public string note = "";

    Text _text;
    public Text Text { get { if (_text == null) _text = GetComponent<Text>(); return _text; } }

    public void Set(string s)
    {
        if (Text != null) Text.text = s;
    }
}
