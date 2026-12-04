using UnityEngine;

/// <summary>纯容器上的标记组件（Canvas 根、Level 根等）。</summary>
[DisallowMultipleComponent]
public class UiPanelTag : MonoBehaviour
{
    [Tooltip("逻辑角色名，如 canvas.root / level.root")]
    public string role = "";
    public string note = "";
}
