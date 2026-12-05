using UnityEngine;

/// <summary>
/// 可调参数资产。在 Project 里右键 Create/Lian/参数配置 生成，
/// 或在菜单 Lian ▸ 3. 生成默认参数资产 自动创建后被场景引用。
/// Inspector 里改任意数值，游戏运行中会即时下发到 Native 层。
/// </summary>
[CreateAssetMenu(fileName = "LianParams", menuName = "Lian/参数配置", order = 1)]
public class LianParamsAsset : ScriptableObject
{
    [Tooltip("游戏全部可调数值，修改后运行时立即生效")]
    public LianParams values = LianParams.Default();

    /// <summary>Inspector 每次改动递增，GameLoop 据此判断是否需要重新下发。</summary>
    [HideInInspector] public int revision;

    void OnEnable()
    {
        /* 老资产没有移速字段（序列化成 0），这里补成原版速度 */
        if (values.moveEvery < 1) values.moveEvery = 1;
        if (values.moveSteps < 1) values.moveSteps = 1;
        if (values.sorrowMoveEvery < 1) values.sorrowMoveEvery = 5;
        if (values.aggroRange < 0) values.aggroRange = 1;
    }

    void OnValidate()
    {
        if (values.moveEvery < 1) values.moveEvery = 1;
        if (values.moveSteps < 1) values.moveSteps = 1;
        revision++;
    }

    /// <summary>把当前数值一次性重置为原版默认值（只改内存，需 SaveAssets 落盘）。</summary>
    public void ResetToDefault()
    {
        values = LianParams.Default();
        revision++;
    }
}
