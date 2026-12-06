using UnityEngine;

/// <summary>
/// 实体层：玩家、人偶、弹幕、血条。全部用占位 sprite 的对象池实现，
/// 每帧从快照同步位置，并对位置做插值以获得 60fps 顺滑移动。
/// </summary>
public class EntityView : MonoBehaviour
{
    [Header("场景内实体（可在 Inspector 里换图 / 改色 / 改大小；留空则运行时自动生成）")]
    public SpriteRenderer playerSprite;
    public SpriteRenderer npcSprite;
    [Tooltip("玩家对象上的 PlayerView；有它时外观/手感全部以 PlayerView 为准")]
    public PlayerView playerView;

    [Tooltip("人偶身体，长度固定 10")]
    public SpriteRenderer[] dollSprites = new SpriteRenderer[LianNative.MAX_DOLLS];
    [Tooltip("人偶血条底")]
    public SpriteRenderer[] dollHpBgs = new SpriteRenderer[LianNative.MAX_DOLLS];
    [Tooltip("人偶血条填充")]
    public SpriteRenderer[] dollHpFills = new SpriteRenderer[LianNative.MAX_DOLLS];

    [Tooltip("弹幕圆点，长度固定 32")]
    public SpriteRenderer[] projSprites = new SpriteRenderer[LianNative.MAX_PROJ];

    MapView _map;

    SpriteRenderer _player;
    SpriteRenderer _npc;
    NpcView _npcView;
    Vector3 _playerPos;

    // 玩家动画播放状态
    float _walkT;
    float _idleT;
    float _lastMoveAt = -999f;
    int _moveFrames;
    Vector3 _lunge;                // 攻击前冲的当前偏移（插值逼近）
    float _scaleSmooth = 1f;       // 缩放的平滑值（重击会放大，直接跳会抖）
    Vector2Int _lastTile;
    bool _tileInit;

    // 怒木偶冲刺补间：逻辑上一次瞬移最多 rageDashSteps 格，直接赋值看起来是"闪现"。
    // 只对 DK_RAGE 生效，BOSS 的传送保持瞬移（那是设计上的消失-出现）。
    [Header("怒木偶冲刺补间（秒，0=关闭）")]
    public float dashLerpTime = 0.12f;
    readonly Vector3[] _dashFrom = new Vector3[LianNative.MAX_DOLLS];
    readonly Vector3[] _dashTo = new Vector3[LianNative.MAX_DOLLS];
    readonly Vector3[] _dashPos = new Vector3[LianNative.MAX_DOLLS];
    readonly float[] _dashT = new float[LianNative.MAX_DOLLS];
    readonly bool[] _dashInit = new bool[LianNative.MAX_DOLLS];

    class DollVis
    {
        public SpriteRenderer Body;
        public SpriteRenderer HpBg;
        public SpriteRenderer HpFill;
        public DollView View;
        public Vector3 Pos;
        public bool Visible;
    }

    readonly DollVis[] _dolls = new DollVis[LianNative.MAX_DOLLS];
    readonly SpriteRenderer[] _projs = new SpriteRenderer[LianNative.MAX_PROJ];
    readonly Vector3[] _projPos = new Vector3[LianNative.MAX_PROJ];

    const float HpBarW = 0.9f;
    const float HpBarH = 0.12f;
    // 血条统一用 1 世界单位的方块（Block sprite / PlaceholderArt.Square），按世界单位直接缩放

    public void Build(MapView map)
    {
        _map = map;

        _player = playerSprite != null ? playerSprite : NewSprite("Player", PlaceholderArt.Square, PlaceholderArt.Player, 20);
        if (playerSprite == null) _player.transform.localScale = Vector3.one * 0.86f;

        _npc = npcSprite != null ? npcSprite : NewSprite("Npc", PlaceholderArt.Square, PlaceholderArt.Npc, 15);
        _npcView = _npc.GetComponent<NpcView>();
        if (_npcView == null) _npcView = _npc.gameObject.AddComponent<NpcView>();
        _npc.enabled = false;

        for (int i = 0; i < _dolls.Length; i++)
        {
            var v = new DollVis();
            v.Body = Pick(dollSprites, i, "Doll" + i, PlaceholderArt.Square, Color.white, 10);
            v.View = EnsureView<DollView>(v.Body);
            if (v.Body.transform.localScale == Vector3.one) v.Body.transform.localScale = Vector3.one * 0.86f;
            v.HpBg = Pick(dollHpBgs, i, "DollHpBg" + i, PlaceholderArt.Square, new Color(0.1f, 0.1f, 0.1f, 0.9f), 30);
            v.HpFill = Pick(dollHpFills, i, "DollHpFill" + i, PlaceholderArt.Square, new Color(1f, 0.3f, 0.3f, 1f), 31);
            v.View.hpBarBg = v.HpBg;
            v.View.hpBarFill = v.HpFill;
            if (v.HpBg.transform.localScale == Vector3.one) v.View.ApplyBar();
            v.View.Apply();
            v.Body.enabled = false;
            v.HpBg.enabled = false;
            v.HpFill.enabled = false;
            _dolls[i] = v;
        }

        for (int i = 0; i < _projs.Length; i++)
        {
            var s = Pick(projSprites, i, "Proj" + i, PlaceholderArt.Circle, PlaceholderArt.Proj, 25);
            var pv = EnsureView<ProjView>(s);
            if (s.transform.localScale == Vector3.one) s.transform.localScale = Vector3.one * 0.34f;
            pv.Apply();
            s.enabled = false;
            _projs[i] = s;
        }
    }

    /// <summary>确保对象上有指定视图组件（没有就加一个）。</summary>
    static T EnsureView<T>(SpriteRenderer sr) where T : EntitySpriteView
    {
        var v = sr.GetComponent<T>();
        if (v == null) v = sr.gameObject.AddComponent<T>();
        return v;
    }

    /// <summary>优先取场景里已摆好的对象，没有才新建。</summary>
    SpriteRenderer Pick(SpriteRenderer[] arr, int i, string name, Sprite sprite, Color color, int order)
    {
        if (arr != null && i < arr.Length && arr[i] != null) return arr[i];
        return NewSprite(name, sprite, color, order);
    }

    SpriteRenderer NewSprite(string name, Sprite sprite, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    public void Refresh(LianSnapshot snap)
    {
        if (_map == null) return;
        bool inGame = snap.State == LianNative.GS_CITY || snap.State == LianNative.GS_DUNGEON;
        _player.enabled = inGame;
        foreach (var d in _dolls) { if (d != null) d.Visible = false; }
        foreach (var p in _projs) p.enabled = false;
        if (!inGame) return;

        UpdatePlayer(snap);
        UpdateDolls(snap);
        UpdateProjs(snap);
        UpdateNpc(snap);
    }

    /// <summary>老大爷只在城里出现，位置从城市网格里的 'T' 自动找。</summary>
    void UpdateNpc(LianSnapshot snap)
    {
        bool show = snap.State == LianNative.GS_CITY;
        _npc.enabled = show;
        if (!show) return;

        int stride = LianNative.MAP_W + 1;
        int tx = -1, ty = -1;
        for (int y = 0; y < LianNative.MAP_H && tx < 0; y++)
            for (int x = 0; x < LianNative.MAP_W; x++)
                if (snap.CityGrid[y * stride + x] == (byte)'T') { tx = x; ty = y; break; }
        if (tx < 0) { _npc.enabled = false; return; }

        var frames = _npcView != null ? _npcView.frames : null;
        bool hasFrames = frames != null && frames.Length > 0;
        _npc.transform.position = _map.TileToWorld(tx, ty) + new Vector3(0f, _npcView != null ? _npcView.yOffset : 0f, 0f);

        if (hasFrames)
        {
            int fi = (int)(Time.time * Mathf.Max(0.5f, _npcView.fps)) % frames.Length;
            _npc.sprite = frames[fi];
            _npc.color = _npcView.tint;
            _npc.transform.localScale = Vector3.one * Mathf.Max(0.1f, _npcView.scale);
        }
        else
        {
            _npc.sprite = PlaceholderArt.Square;
            _npc.color = PlaceholderArt.Npc;
            _npc.transform.localScale = Vector3.one * 0.86f;
        }
    }

    void UpdatePlayer(LianSnapshot snap)
    {
        Vector3 target = _map.TileToWorld(snap.PX, snap.PY);

        PlayerView pv = playerView;

        // 攻击前冲：用插值逼近目标偏移。直接加减会让角色在攻击起始/结束帧各瞬跳 0.12~0.22 格，
        // 视觉上就是抽搐；这里每帧只走 45% 的差值。
        Vector3 lungeTarget = Vector3.zero;
        if (snap.PAct == LianNative.ST_LIGHT || snap.PAct == LianNative.ST_HEAVY)
        {
            float push = snap.PAct == LianNative.ST_HEAVY
                ? (pv != null ? pv.heavyLunge : 0.22f)
                : (pv != null ? pv.lightLunge : 0.12f);
            int f = snap.PFace;
            lungeTarget = new Vector3(LianNativeFdx(f), LianNativeFdy(f)) * push;
        }
        _lunge = Vector3.Lerp(_lunge, lungeTarget, 0.45f);
        target += _lunge;

        // 位置与逻辑格严格同步（不做格间插值）：插值会让视觉位置滞后逻辑位置约 1 格，
        // 玩家看起来在离墙一格处停下，就是"未知空气墙"。这里只对攻击前冲做平滑。
        _playerPos = target;
        _player.transform.position = _playerPos;

        float scale = snap.PAct == LianNative.ST_HEAVY
            ? (pv != null ? pv.heavyScale : 1.1f)
            : (pv != null ? pv.normalScale : 0.86f);
        _scaleSmooth = Mathf.Lerp(_scaleSmooth <= 0f ? scale : _scaleSmooth, scale, 0.4f);
        _player.transform.localScale = Vector3.one * _scaleSmooth;

        Color c = pv != null ? pv.normalColor : PlaceholderArt.Player;
        if (snap.PAct == LianNative.ST_DODGE) c.a = pv != null ? pv.dodgeAlpha : 0.4f;
        else if (snap.PInvT > 0 && (snap.Frame & 1) == 0) c = pv != null ? pv.hitFlashColor : Color.white;
        else if (snap.PAct == LianNative.ST_PARRY) c = pv != null ? pv.parryColor : new Color(0.6f, 1f, 0.9f, 1f);
        _player.color = c;

        // 动画帧：走路按时间播（每格换帧会因逻辑 22 格/秒而抖成一片），
        // 用"最近 walkHold 秒内移动过"判定走路状态，否则播待机呼吸。
        if (pv != null && pv.body != null)
        {
            int face = Mathf.Clamp(snap.PFace, 0, 3);
            Sprite[] walk = pv.WalkSet(face);
            bool hasWalk = walk != null && walk.Length > 0;
            bool hasIdle = pv.idleFrames != null && pv.idleFrames.Length > 0;

            int moved = 0;
            if (_tileInit)
                moved = Mathf.Abs(snap.PX - _lastTile.x) + Mathf.Abs(snap.PY - _lastTile.y);
            _tileInit = true;
            _lastTile = new Vector2Int(snap.PX, snap.PY);

            if (moved > 0)
            {
                _lastMoveAt = Time.time;
                _idleT = 0f;
                _moveFrames = 12;          // 12 帧（约 0.2 秒）内保持走路状态，覆盖 45ms 一格的逻辑步频
            }
            else if (_moveFrames > 0)
            {
                _moveFrames--;
            }

            bool moving = moved > 0 || _moveFrames > 0;

            Sprite sp = null;
            if (snap.PAct != LianNative.ST_IDLE)
            {
                sp = hasWalk ? walk[0] : (hasIdle ? pv.idleFrames[0] : null);
            }
            else if (moving && hasWalk)
            {
                _walkT += Time.deltaTime;
                int idx = (int)(_walkT * Mathf.Max(1f, pv.walkFps)) % walk.Length;
                sp = walk[idx];
            }
            else if (hasIdle)
            {
                _idleT += Time.deltaTime;
                int idx = (int)(_idleT * Mathf.Max(0.2f, pv.idleFps)) % pv.idleFrames.Length;
                sp = pv.idleFrames[idx];
            }
            else if (pv.facingSprites != null && pv.facingSprites.Length >= 4)
            {
                sp = pv.facingSprites[face];
            }

            if (sp != null && pv.body.sprite != sp) pv.body.sprite = sp;
        }

        if (pv != null) pv.Refresh(snap);
    }

    void UpdateDolls(LianSnapshot snap)
    {
        for (int i = 0; i < LianNative.MAX_DOLLS && i < snap.DollActive.Length; i++)
        {
            var v = _dolls[i];
            bool active = snap.DollActive[i] != 0;
            if (!active)
            {
                v.Body.enabled = false;
                v.HpBg.enabled = false;
                v.HpFill.enabled = false;
                continue;
            }

            Vector3 target = _map.TileToWorld(snap.DollX[i], snap.DollY[i]);
            bool isRage = snap.DollKind[i] == LianNative.DK_RAGE;

            /* 怒木偶冲刺是逻辑层一次瞬移（最多 rageDashSteps 格）。
               直接在渲染上跳过去就是"闪现"，这里做一次短补间：位移超过 1.5 格
               视为冲刺，用 dashLerpTime 滑过去。BOSS 传送不受影响。 */
            if (!_dashInit[i])
            {
                _dashInit[i] = true;
                _dashPos[i] = target;
                _dashT[i] = 1f;
            }
            else if (isRage && dashLerpTime > 0f)
            {
                if (Vector3.Distance(_dashPos[i], target) > 1.5f)
                {
                    _dashFrom[i] = _dashPos[i];
                    _dashTo[i] = target;
                    _dashT[i] = 0f;
                }
                if (_dashT[i] < 1f)
                {
                    _dashT[i] = Mathf.Min(1f, _dashT[i] + Time.deltaTime / dashLerpTime);
                    _dashPos[i] = Vector3.Lerp(_dashFrom[i], _dashTo[i], _dashT[i]);
                }
                else
                {
                    _dashPos[i] = target;
                }
            }
            else
            {
                _dashPos[i] = target;
                _dashT[i] = 1f;
            }

            v.Pos = _dashPos[i];   // 冲刺时显示位置短暂滞后逻辑位置，结束后完全对齐

            bool boss = snap.DollKind[i] == LianNative.DK_FORGET;
            var dv = v.View;
            var frames = dv != null ? dv.FramesFor(snap.DollKind[i]) : null;
            bool useFrames = frames != null && frames.Length > 0;
            float size = useFrames ? 1f : (boss ? 1.5f : (dv != null && dv.scale > 0f ? dv.scale : 0.84f));
            bool isSane = snap.DollSane[i] != 0;
            Color c = useFrames
                ? Color.white                                                        // 有立绘就别染色，否则 BOSS 会被染成金色
                : (dv != null ? dv.ColorFor(snap.DollKind[i]) : PlaceholderArt.DollColor(snap.DollKind[i]));
            if (snap.DollAi[i] == 99) c = Color.Lerp(c, Color.white, 0.65f);   // 硬直
            if (isSane) c = new Color(0.62f, 0.95f, 0.86f, 0.55f);   // 中立木偶：半透明青绿，一眼可辨

            v.Body.enabled = true;
            v.Body.transform.position = v.Pos;
            v.Body.transform.localScale = Vector3.one * size;
            if (useFrames)
            {
                // 帧素材已按 PPU 统一成 2 格高，这里只换图，不再缩放
                int fi = (int)(Time.time * Mathf.Max(0.5f, dv.idleFps)) % frames.Length;
                v.Body.sprite = frames[fi];
                v.Body.color = c;   // 只做硬直/受击色染，正常态是白色
            }
            else
            {
                v.Body.sprite = PlaceholderArt.Square;
                v.Body.color = c;
            }

            int hpMax = Mathf.Max(1, snap.DollHpMax[i]);
            float ratio = Mathf.Clamp01(snap.DollHp[i] / (float)hpMax);
            float barY = useFrames ? (boss ? 4.45f : 2.12f) : (boss ? 1.05f : 0.62f);
            Vector3 barPos = v.Pos + new Vector3(0f, barY, 0f);
            float barW = dv != null ? dv.hpBarWidth : HpBarW;
            float barH = dv != null ? dv.hpBarHeight : HpBarH;
            float thick = dv != null ? dv.hpBarFillThickness : 0.7f;
            float w = boss ? barW * 2f : barW;

            v.HpBg.enabled = !isSane;   // 中立木偶不显示血条，避免被当成可打目标
            v.HpBg.transform.position = barPos;
            v.HpBg.transform.localScale = new Vector3(w, barH, 1f);
            if (dv != null) v.HpBg.color = dv.hpBarBgColor;

            v.HpFill.enabled = !isSane;
            v.HpFill.color = boss
                ? new Color(1f, 0.82f, 0.2f, 1f)
                : (dv != null ? dv.hpBarFillColor : new Color(1f, 0.25f, 0.25f, 1f));
            v.HpFill.transform.localScale = new Vector3(Mathf.Max(0.001f, w * ratio), barH * thick, 1f);
            v.HpFill.transform.position = barPos + new Vector3(-w * (1f - ratio) * 0.5f, 0f, 0f);
        }
    }

    void UpdateProjs(LianSnapshot snap)
    {
        for (int i = 0; i < LianNative.MAX_PROJ && i < snap.ProjActive.Length; i++)
        {
            if (snap.ProjActive[i] == 0) continue;
            Vector3 target = _map.TileToWorld(snap.ProjX[i], snap.ProjY[i]);
            _projPos[i] = target;
            var s = _projs[i];
            s.enabled = true;
            s.transform.position = _projPos[i];
        }
    }

    static float LianNativeFdx(int face)
    {
        switch (face) { case 0: return 1f; case 1: return 0f; case 2: return -1f; default: return 0f; }
    }

    static float LianNativeFdy(int face)
    {
        switch (face) { case 0: return 0f; case 1: return -1f; case 2: return 0f; default: return 1f; }
    }
}
