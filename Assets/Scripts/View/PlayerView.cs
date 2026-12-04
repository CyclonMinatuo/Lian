using UnityEngine;

/// <summary>
/// 挂在场景 Player 对象上：调整玩家外观/手感，并在 Inspector 里实时看到玩家状态。
/// 游戏数值（上限、伤害、消耗、速度）在 Game 对象的 LianParams 里改；
/// 这里只管"玩家这个对象本身"看起来和手感如何。
/// </summary>
[DisallowMultipleComponent]
public class PlayerView : MonoBehaviour
{
    [Header("外观")]
    [Tooltip("玩家身体渲染器；留空则用本对象上的 SpriteRenderer")]
    public SpriteRenderer body;
    [Tooltip("朝向立绘：0=朝右 1=朝下(正面) 2=朝左 3=朝上(背面)；留空则始终用 body 当前的 sprite")]
    public Sprite[] facingSprites = new Sprite[4];
    public Color normalColor = new Color(1f, 1f, 1f, 1f);
    [Tooltip("弹反成功时的颜色")]
    public Color parryColor = new Color(0.6f, 1f, 0.9f, 1f);
    [Tooltip("受击无敌闪烁的颜色")]
    public Color hitFlashColor = Color.white;
    [Tooltip("常态缩放")]
    [Range(0.1f, 3f)] public float normalScale = 1f;
    [Tooltip("重击时的放大倍数")]
    [Range(0.1f, 3f)] public float heavyScale = 1.15f;

    [Header("动画帧（Q 版，留空则退回 facingSprites 静态图）")]
    [Tooltip("待机呼吸循环")]
    public Sprite[] idleFrames = new Sprite[0];
    [Tooltip("朝右行走循环")]
    public Sprite[] walkRightFrames = new Sprite[0];
    [Tooltip("朝下行走循环")]
    public Sprite[] walkDownFrames = new Sprite[0];
    [Tooltip("朝左行走循环")]
    public Sprite[] walkLeftFrames = new Sprite[0];
    [Tooltip("朝上行走循环")]
    public Sprite[] walkUpFrames = new Sprite[0];
    [Tooltip("待机呼吸每秒帧数")]
    [Min(0.2f)] public float idleFps = 4f;
    [Tooltip("行走循环每秒帧数")]
    [Min(1f)] public float walkFps = 12f;
    [Tooltip("松手后继续播行走帧的时长（秒）")]
    [Min(0f)] public float walkHold = 0.16f;

    public Sprite[] WalkSet(int face)
    {
        switch (face)
        {
            case 0: return walkRightFrames;
            case 1: return walkDownFrames;
            case 2: return walkLeftFrames;
            default: return walkUpFrames;
        }
    }

    [Header("手感")]
    [Tooltip("轻击前冲的距离（格）")]
    [Range(0f, 1f)] public float lightLunge = 0.12f;
    [Tooltip("重击前冲的距离（格）")]
    [Range(0f, 1f)] public float heavyLunge = 0.22f;
    [Tooltip("闪避时的透明度")]
    [Range(0f, 1f)] public float dodgeAlpha = 0.4f;

    [Header("移动速度")]
    [Tooltip("每 N 帧移动一次，1 = 每帧（原版速度）；2 = 半速")]
    [Min(1)] public int moveEvery = 1;
    [Tooltip("每次移动几格，1 = 原版；2 = 每帧两格")]
    [Min(1)] public int moveSteps = 1;

    [Header("数值参数（只读引用，方便跳转）")]
    public LianParamsAsset paramsAsset;

    [Header("运行时状态（自动刷新，只读）")]
    public int hp;
    public int hpMax;
    public int stam;
    public int stamMax;
    public int memory;
    public int memMax;
    public Vector2Int tile;
    public int facing;
    public string action = "";

    public SpriteRenderer Body
    {
        get
        {
            if (body != null) return body;
            body = GetComponent<SpriteRenderer>();
            if (body == null) body = gameObject.AddComponent<SpriteRenderer>();
            return body;
        }
    }

    public string ActionText { get { return action; } }

    int _lastEvery = -1, _lastSteps = -1;
    void Awake()
    {
        /* 场景里的 Inspector 值即权威；_last 置 -1 让 Update 首帧写回参数资产。
           不要在这里从参数资产反向覆盖——那会把 Inspector 刚改的值吃掉。 */
        if (moveEvery < 1) moveEvery = 1;
        if (moveSteps < 1) moveSteps = 1;
        _lastEvery = -1;
        _lastSteps = -1;
    }

    void Update()
    {
        /* 场景值权威：Inspector 改了就写回参数资产，GameLoop 下一帧下发到 C 层。
           靠 _last 变化检测即可——Update 每帧跑，Awake 后的首帧必定同步一次。 */
        if (moveEvery < 1) moveEvery = 1;
        if (moveSteps < 1) moveSteps = 1;
        if (moveEvery == _lastEvery && moveSteps == _lastSteps) return;
        _lastEvery = moveEvery;
        _lastSteps = moveSteps;
        if (paramsAsset == null) return;
        paramsAsset.values.moveEvery = moveEvery;
        paramsAsset.values.moveSteps = moveSteps;
        paramsAsset.revision++;
    }

    /// <summary>每帧由 EntityView 调用，刷新只读状态。</summary>
    public void Refresh(LianSnapshot s)
    {
        hp = s.Hp; hpMax = s.HpMax;
        stam = s.Stam; stamMax = s.StamMax;
        memory = s.Memory; memMax = s.MemMax;
        tile = new Vector2Int(s.PX, s.PY);
        facing = s.PFace;
        switch (s.PAct)
        {
            case LianNative.ST_LIGHT: action = "轻击"; break;
            case LianNative.ST_HEAVY: action = "重击"; break;
            case LianNative.ST_DODGE: action = "闪避"; break;
            case LianNative.ST_PARRY: action = "弹反"; break;
            case LianNative.ST_STAGGER: action = "硬直"; break;
            default: action = "待机"; break;
        }
    }
}
