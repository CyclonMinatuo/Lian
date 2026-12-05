using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// 开场动画：游戏开始前全屏播放一段视频，播完（或按键跳过）后交给标题画面。
/// 视频、播放目标、是否可跳过都在 Inspector 里改。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(VideoPlayer))]
public class IntroPlayer : MonoBehaviour
{
    [Header("画面")]
    [Tooltip("全屏显示视频的 RawImage（挂在 Canvas 下，层级要最高）")]
    public RawImage screen;

    [Header("播放设置")]
    [Tooltip("勾掉则一进游戏就跳过开场，直接显示标题")]
    public bool playOnStart = true;

    [Tooltip("按任意键可跳过开场")]
    public bool skipWithAnyKey = true;

    [Tooltip("播放结束后自动隐藏画面并放行标题")]
    public bool hideWhenDone = true;

    VideoPlayer _vp;
    bool _done;
    float _t;

    /// <summary>开场是否已结束（结束或跳过都算）。标题画面据此决定能否出现。</summary>
    public bool Finished { get { return _done || !playOnStart; } }

    void Awake()
    {
        _vp = GetComponent<VideoPlayer>();
        _vp.playOnAwake = false;
        _vp.isLooping = false;
        _vp.waitForFirstFrame = true;
        // APIOnly：直接拿 VideoPlayer 解出来的 texture 给 RawImage。
        // 之前用 RenderTexture 模式，视频确实在播（时长走完、loopPointReached 触发），
        // 但画面始终没进 RT，表现为全程黑屏 —— APIOnly 是 Unity 对 RawImage 的推荐做法。
        _vp.renderMode = VideoRenderMode.APIOnly;
        _vp.loopPointReached += OnLoopPointReached;
        _vp.prepareCompleted += OnPrepared;
    }

    void OnDestroy()
    {
        if (_vp == null) return;
        _vp.loopPointReached -= OnLoopPointReached;
        _vp.prepareCompleted -= OnPrepared;
    }

    void Start()
    {
        if (!playOnStart) { Finish(); return; }
        if (_vp.clip == null)
        {
            Debug.LogWarning("[Intro] 没有视频片段，直接跳过开场");
            Finish();
            return;
        }
        if (screen != null) screen.gameObject.SetActive(true);
        Debug.Log("[Intro] 开始准备 clip=" + _vp.clip.name + " 时长=" + _vp.clip.length.ToString("F2") + "s RT=" + (_vp.targetTexture != null ? _vp.targetTexture.name : "null"));
        _vp.Prepare();
    }

    void Update()
    {
        if (_done) return;
        _t += Time.unscaledDeltaTime;

        // 解码失败或文件缺失时不要让玩家永远卡在黑屏
        if (!_vp.isPlaying && _t > 6f)
        {
            Debug.LogWarning("[Intro] 视频准备超时（6s），跳过开场");
            Finish();
            return;
        }

        // 还没出画面就不响应按键，否则进游戏瞬间的按键会把开场吞掉
        if (!_vp.isPlaying || _vp.frame < 2) return;

        if (skipWithAnyKey && Input.anyKeyDown) Finish();
    }

    void OnPrepared(VideoPlayer vp)
    {
        Debug.Log("[Intro] 准备完成，开始播放  texture=" + (vp.texture != null ? vp.texture.width + "x" + vp.texture.height : "null") + "  screen=" + (screen != null ? screen.name : "null"));
        if (screen != null && vp.texture != null) screen.texture = vp.texture;
        if (!_done) vp.Play();
    }

    void OnLoopPointReached(VideoPlayer vp)
    {
        Debug.Log("[Intro] 播放结束，进入标题");
        Finish();
    }

    void Finish()
    {
        if (_done) return;
        _done = true;
        if (_vp != null) _vp.Stop();
        if (hideWhenDone && screen != null) screen.gameObject.SetActive(false);
    }

    /// <summary>给编辑器/截图流程用：强制判定为已结束，不再占用画面。</summary>
    public void ForceFinish()
    {
        Finish();
    }
}
