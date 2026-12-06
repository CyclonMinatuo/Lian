using UnityEngine;

/// <summary>
/// 每帧对比前后两份快照，把状态变化翻译成音效事件。
/// 逻辑层不需要任何改动，音频完全由表现层驱动。
/// </summary>
public class AudioEventDetector : MonoBehaviour
{
    public AudioManager audioMgr;

    bool _init;
    int _lastHp;
    int _lastRewinds;
    int _lastClue;
    int _lastState;
    int _lastAct;
    int _lastDlgActive;
    int _bossPhase = -1;
    string _lastBgm;
    string _lastAmb;
    readonly int[] _lastDollHp = new int[LianNative.MAX_DOLLS];
    readonly int[] _lastCleared = new int[6];

    public void Detect(LianSnapshot s)
    {
        if (!_init) { Reset(s); return; }

        UpdateMusic(s);

        if (s.Hp < _lastHp) Play("sfx_hit_player");

        for (int i = 0; i < LianNative.MAX_DOLLS; i++)
        {
            if (s.DollActive[i] == 0) continue;
            if (s.DollHp[i] < _lastDollHp[i]) Play("sfx_hit_wood");
        }

        if (s.PAct != _lastAct)
        {
            if (s.PAct == LianNative.ST_LIGHT) Play("sfx_light_swing");
            else if (s.PAct == LianNative.ST_HEAVY) Play("sfx_heavy_swing");
            else if (s.PAct == LianNative.ST_DODGE) Play("sfx_dodge");
            else if (s.PAct == LianNative.ST_PARRY) Play("sfx_parry");
        }

        if (s.PRewinds > _lastRewinds) Play("sfx_rewind");

        if (s.State == LianNative.GS_DUNGEON && _lastState != LianNative.GS_DUNGEON)
            Play("sfx_gate_enter");
        else if (s.State == LianNative.GS_CITY && _lastState == LianNative.GS_DUNGEON)
            Play("sfx_gate_exit");

        for (int i = 0; i < 6 && i < s.DgClearedFlags.Length; i++)
        {
            if (s.DgClearedFlags[i] != 0 && _lastCleared[i] == 0) Play("sfx_cleared");
            _lastCleared[i] = s.DgClearedFlags[i];
        }

        if (s.ClueCount > _lastClue) Play("sfx_clue");

        for (int i = 0; i < LianNative.MAX_DOLLS; i++)
        {
            if (s.DollActive[i] == 0 || s.DollKind[i] != LianNative.DK_FORGET) continue;
            float ratio = s.DollHpMax[i] > 0 ? (float)s.DollHp[i] / s.DollHpMax[i] : 0f;
            int phase = ratio > 0.666f ? 0 : (ratio > 0.333f ? 1 : 2);
            if (_bossPhase >= 0 && phase != _bossPhase) Play("sfx_boss_phase");
            _bossPhase = phase;
        }

        // 只在“打开”时播一声作为提示；逐字音由 DialogView 的打字机负责，避免重复
        if (s.DlgActive != 0 && _lastDlgActive == 0)
            Play("sfx_dialog_blip");

        _lastHp = s.Hp;
        _lastRewinds = s.PRewinds;
        _lastClue = s.ClueCount;
        _lastState = s.State;
        _lastAct = s.PAct;
        _lastDlgActive = s.DlgActive;
        for (int i = 0; i < LianNative.MAX_DOLLS; i++) _lastDollHp[i] = s.DollHp[i];
    }

    /// <summary>按游戏状态切换 BGM 与环境音；同一时刻只保留一条</summary>
    void UpdateMusic(LianSnapshot s)
    {
        var mgr = audioMgr != null ? audioMgr : AudioManager.Instance;
        if (mgr == null) return;

        string bgm;
        string amb;
        switch (s.State)
        {
            case LianNative.GS_TITLE:
                bgm = "bgm_city";  amb = null;   /* 雨声已移除 */
                break;
            case LianNative.GS_CITY:
                bgm = "bgm_city";  amb = null;   /* 雨声已移除 */
                break;
            case LianNative.GS_DUNGEON:
                bool boss = BossAlive(s);
                bgm = boss ? "bgm_boss" : "bgm_dungeon";
                amb = "amb_void";
                break;
            case LianNative.GS_ENDING:
                bgm = "bgm_ending"; amb = null;
                break;
            default:
                bgm = null; amb = null;
                break;
        }

        if (bgm != _lastBgm)
        {
            mgr.PlayBgm(bgm);
            _lastBgm = bgm;
        }
        if (amb != _lastAmb)
        {
            mgr.PlayAmb(amb);
            _lastAmb = amb;
        }
    }

    static bool BossAlive(LianSnapshot s)
    {
        for (int i = 0; i < LianNative.MAX_DOLLS; i++)
            if (s.DollActive[i] != 0 && s.DollKind[i] == LianNative.DK_FORGET) return true;
        return false;
    }

    void Reset(LianSnapshot s)
    {
        _lastHp = s.Hp;
        _lastRewinds = s.PRewinds;
        _lastClue = s.ClueCount;
        _lastState = s.State;
        _lastAct = s.PAct;
        _lastDlgActive = s.DlgActive;
        _bossPhase = -1;
        _lastBgm = null;
        _lastAmb = null;
        for (int i = 0; i < LianNative.MAX_DOLLS; i++) _lastDollHp[i] = s.DollHp[i];
        for (int i = 0; i < 6 && i < s.DgClearedFlags.Length; i++)
            _lastCleared[i] = s.DgClearedFlags[i];
        _init = true;
    }

    void Play(string name)
    {
        if (audioMgr != null) audioMgr.PlaySfx(name);
        else if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(name);
    }
}
