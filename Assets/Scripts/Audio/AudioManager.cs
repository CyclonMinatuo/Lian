using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 音效播放器。SFX 从 Resources/Audio/SFX 按文件名加载，BGM/Ambience 从 Resources/Audio/BGM|Ambience 加载。
/// 场景里不需要预摆 AudioSource，Build 时创建一个即可。
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("音量")]
    [Range(0f, 1f)] public float masterVolume = 0.85f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float bgmVolume = 0.32f;
    [Range(0f, 1f)] public float ambVolume = 0.22f;

    [Header("行为")]
    [Tooltip("对话打开时 BGM 压低到该比例")]
    [Range(0f, 1f)] public float duckFactor = 0.45f;
    public float duckFade = 0.3f;
    public float bgmCrossFade = 0.6f;

    const int PoolSize = 8;

    readonly Dictionary<string, AudioClip> _sfx = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, AudioClip> _bgmClips = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, AudioClip> _ambClips = new Dictionary<string, AudioClip>();

    AudioSource[] _pool;
    AudioSource _bgmA;
    AudioSource _bgmB;
    AudioSource _amb;
    int _next;
    bool _usingA = true;
    bool _ducked;
    Coroutine _bgmRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (Application.isPlaying) DontDestroyOnLoad(gameObject);   // Edit 模式（截图工具）禁止调用

        foreach (var c in Resources.LoadAll<AudioClip>("Audio/SFX")) _sfx[c.name] = c;
        foreach (var c in Resources.LoadAll<AudioClip>("Audio/BGM")) _bgmClips[c.name] = c;
        foreach (var c in Resources.LoadAll<AudioClip>("Audio/Ambience")) _ambClips[c.name] = c;

        _pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var go = new GameObject("Sfx" + i);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 1f;
            _pool[i] = s;
        }

        _bgmA = gameObject.AddComponent<AudioSource>();
        _bgmB = gameObject.AddComponent<AudioSource>();
        _amb = gameObject.AddComponent<AudioSource>();
        foreach (var s in new[] { _bgmA, _bgmB, _amb })
        {
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
        }

        Debug.Log(string.Format("[Audio] 载入 SFX {0} / BGM {1} / Amb {2}",
            _sfx.Count, _bgmClips.Count, _ambClips.Count));
    }

    // ---------------- SFX ----------------

    public void PlaySfx(string name)
    {
        PlaySfx(name, 1f);
    }

    /// <summary>带音量倍率的播放（打字机逐字音这类高频音效需要压低）。</summary>
    public void PlaySfx(string name, float volumeScale)
    {
        AudioClip clip;
        if (!_sfx.TryGetValue(name, out clip) || clip == null) return;
        var s = _pool[_next];
        _next = (_next + 1) % PoolSize;
        s.pitch = 1f + Random.Range(-0.05f, 0.05f);
        s.clip = clip;
        s.volume = masterVolume * sfxVolume * Mathf.Clamp01(volumeScale);
        s.Play();
    }

    public void PlaySfx(AudioClip clip)
    {
        if (clip == null) return;
        var s = _pool[_next];
        _next = (_next + 1) % PoolSize;
        s.pitch = 1f + Random.Range(-0.05f, 0.05f);
        s.clip = clip;
        s.volume = masterVolume * sfxVolume;
        s.Play();
    }

    // ---------------- BGM ----------------

    public void PlayBgm(string name)
    {
        if (string.IsNullOrEmpty(name)) { StopBgm(); return; }
        AudioClip clip;
        if (!_bgmClips.TryGetValue(name, out clip) || clip == null)
        {
            Debug.LogWarning("[Audio] 找不到 BGM: " + name);
            return;
        }
        var from = _usingA ? _bgmA : _bgmB;
        var to = _usingA ? _bgmB : _bgmA;
        if (to.clip == clip && to.isPlaying) return;

        to.clip = clip;
        to.volume = 0f;
        to.Play();

        if (_bgmRoutine != null) StopCoroutine(_bgmRoutine);
        _bgmRoutine = StartCoroutine(CrossFade(from, to, bgmCrossFade));
        _usingA = !_usingA;
    }

    IEnumerator CrossFade(AudioSource from, AudioSource to, float dur)
    {
        float target = masterVolume * bgmVolume * (_ducked ? duckFactor : 1f);
        float t = 0f;
        float fromStart = from.volume;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            to.volume = target * k;
            from.volume = fromStart * (1f - k);
            yield return null;
        }
        to.volume = target;
        from.volume = 0f;
        from.Stop();
        _bgmRoutine = null;
    }

    public void DuckBgm(bool duck)
    {
        if (_ducked == duck) return;
        _ducked = duck;
        StartCoroutine(DuckTo(masterVolume * bgmVolume * (duck ? duckFactor : 1f)));
    }

    IEnumerator DuckTo(float target)
    {
        float t = 0f;
        float a0 = _bgmA.volume, b0 = _bgmB.volume;
        while (t < duckFade)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duckFade);
            _bgmA.volume = Mathf.Lerp(a0, target, k);
            _bgmB.volume = Mathf.Lerp(b0, target, k);
            yield return null;
        }
    }

    // ---------------- Ambience ----------------

    public void PlayAmb(string name)
    {
        if (string.IsNullOrEmpty(name)) { StopAmb(); return; }
        AudioClip clip;
        if (!_ambClips.TryGetValue(name, out clip) || clip == null)
        {
            Debug.LogWarning("[Audio] 找不到环境音: " + name);
            return;
        }
        if (_amb.clip == clip && _amb.isPlaying) return;
        _amb.clip = clip;
        _amb.volume = masterVolume * ambVolume;
        _amb.Play();
    }

    public void StopAmb() { _amb.Stop(); }

    /// <summary>停止 BGM（两个交叉淡入源都停）</summary>
    public void StopBgm()
    {
        if (_bgmA != null) _bgmA.Stop();
        if (_bgmB != null) _bgmB.Stop();
    }
}
