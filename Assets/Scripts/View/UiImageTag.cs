using UnityEngine;
using UnityEngine.UI;

/// <summary>Image 上的标记组件（状态条填充、面板背景）。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class UiImageTag : MonoBehaviour
{
    [Tooltip("逻辑角色名，如 hud.hp.fill / dialog.background / title.background")]
    public string role = "";
    [Tooltip("这条是进度条填充（按比例缩放宽度）")]
    public bool isBarFill = false;

    Image _image;
    public Image Image { get { if (_image == null) _image = GetComponent<Image>(); return _image; } }
}
