using UnityEngine;

/// <summary>
/// 主相机的关卡适配。挂在 Main Camera 上，
/// 负责按当前地图尺寸调整正交尺寸、把 HUD 区域让出来。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class CameraView : MonoBehaviour
{
    [Header("适配参数")]
    [Tooltip("地图四周留白系数（1.04 = 留 4%）")]
    public float padding = 1.04f;

    [Tooltip("底部 HUD 的参考高度（1920x1080 下 150）")]
    public float hudReferenceHeight = 150f;

    [Tooltip("HUD 下方是否让出画面（false 则地图铺满全屏，HUD 压在图上）")]
    public bool reserveHudArea = true;

    Camera _cam;

    public Camera Cam
    {
        get
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            return _cam;
        }
    }

    /// <summary>按地图宽高适配相机。</summary>
    public void Fit(int mapW, int mapH)
    {
        var cam = Cam;
        if (cam == null) return;

        float hudPx = 0f;
        if (reserveHudArea)
        {
            float scale = Mathf.Min((float)Screen.width / 1920f, (float)Screen.height / 1080f);
            if (scale <= 0f) scale = 1f;
            hudPx = Mathf.Min(hudReferenceHeight * scale, Screen.height * 0.35f);
        }

        cam.rect = hudPx > 1f
            ? new Rect(0f, hudPx / Screen.height, 1f, 1f - hudPx / Screen.height)
            : new Rect(0f, 0f, 1f, 1f);

        float viewH = Screen.height - hudPx;
        float aspect = viewH > 1f && Screen.height > 1 ? (Screen.width / viewH) : cam.aspect;
        if (aspect <= 0.01f) aspect = 16f / 9f;

        float byH = mapH * 0.5f * padding;
        float byW = mapW * 0.5f * padding / aspect;
        cam.orthographicSize = Mathf.Max(byH, byW);
        cam.transform.position = new Vector3(mapW * 0.5f, mapH * 0.5f, -10f);
    }
}
