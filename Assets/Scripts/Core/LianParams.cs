using System;
using UnityEngine;

/// <summary>
/// 与 Native 层 <c>LianParams</c> 逐字段对应的可调参数。
/// 字段顺序必须与 Native/lian.h 的 LianParams 完全一致（全部 int，无 padding）。
/// 默认值 = 原版 C 控制台游戏的编译期常量。
/// </summary>
[Serializable]
public struct LianParams
{
    [Header("基础")]
    [Tooltip("逻辑帧毫秒（约 22fps）。原 45")]
    public int tickMs;

    [Header("玩家上限")]
    public int hpMax;
    public int stamMax;
    public int memMax;

    [Header("玩家伤害")]
    public int lightDmg;
    public int heavyDmg;

    [Header("体力消耗")]
    public int lightCost;
    public int heavyCost;
    public int dodgeCost;
    public int parryCost;

    [Header("回溯")]
    public int rewindCost;
    public int rewindCostPassive;
    public int rewindHeal;
    public int rewindInv;
    public int passiveInv;

    [Header("体力回复（空闲每帧）")]
    public int stamRegen;

    [Header("玩家移动速度")]
    [Tooltip("每 N 帧移动一次，1 = 每帧（原版）；2 = 半速")]
    public int moveEvery;
    [Tooltip("每次移动几格，1 = 原版；2 = 每帧两格")]
    public int moveSteps;

    [Tooltip("巡逻间隔（帧）：未发现玩家时每 N 帧随机走一格；0 = 关闭巡逻")]
    public int patrolEvery;

    [Header("动作时长 / 命中帧")]
    public int lightFrames;
    public int lightHitFrame;
    public int heavyFrames;
    public int heavyHitFrame;
    public int parryFrames;
    public int dodgeFrames;
    public int dodgeStepEvery;
    public int dodgeInv;

    [Header("硬直帧")]
    public int staggerLight;
    public int staggerHeavy;
    public int parryStagger;

    [Header("人偶血量（空白/怒/哀/惧/遗忘）")]
    public int dollHp0;
    public int dollHp1;
    public int dollHp2;
    public int dollHp3;
    public int dollHp4;

    [Tooltip("索敌范围：切比雪夫距离，1 = 以自己为中心的 3x3；0 = 不限制")]
    public int aggroRange;

    [Header("空白木偶")]
    public int blankEvery;
    public int blankDmg;
    public int blankCd;

    [Header("怒木偶")]
    public int rageRange;
    public int rageWindup;
    public int rageDashSteps;
    public int rageDashDmg;
    public int rageDashCd;
    public int rageEvery;
    public int rageMeleeDmg;
    public int rageMeleeCd;

    [Header("哀木偶")]
    public int sorrowRange;
    public int sorrowEvery;
    public int sorrowProjDmg;
    public int sorrowSlow;
    public int sorrowCd;
    [Tooltip("后退移动间隔（帧/格），默认 5")]
    public int sorrowMoveEvery;

    [Header("惧木偶")]
    public int fearEvery;
    [Tooltip("追击概率百分比（原版 2/3 ≈ 66）")]
    public int fearChasePercent;
    public int fearDmg;
    public int fearCd;

    [Header("遗忘 BOSS")]
    public int forgetEvery;
    public int forgetDmg;
    public int forgetCd;
    public int forgetPhaseEvery;
    public int forgetSummonCount;
    public int forgetBurstDmg;
    public int forgetTeleDmg;
    public int forgetTeleMinDist;
    public int forgetTeleTries;

    [Header("弹幕")]
    public int projStepEvery;
    public int projLife;

    [Header("减速")]
    [Tooltip("受减速时每 N 帧才允许移动一次（原 2）")]
    public int slowSkipMod;

    [Header("记忆侵蚀（百分比 0~100）")]
    public int corruptThHigh;
    public int corruptThMid;
    public int corruptThLow;
    public int corruptPHigh;
    public int corruptPMid;
    public int corruptPLow;
    public int corruptPvlow;
    public int corruptAsciiPercent;

    [Header("结局阈值（BOSS 战记忆留存）")]
    public int endingMemHigh;
    public int endingMemMid;

    [Header("线索与抉择")]
    public int clueMemory;
    public int saneMemoryGain;
    public int npcFullMemory;

    [Tooltip("消息在 HUD 上停留的逻辑帧数（原 150）")]
    public int msgT;

    /// <summary>原版默认值。</summary>
    public static LianParams Default()
    {
        return new LianParams
        {
            tickMs = 45,
            hpMax = 100, stamMax = 100, memMax = 100,
            lightDmg = 12, heavyDmg = 26,
            lightCost = 10, heavyCost = 25, dodgeCost = 20, parryCost = 15,
            rewindCost = 5, rewindCostPassive = 35, rewindHeal = 40,
            rewindInv = 10, passiveInv = 12,
            stamRegen = 3,
            moveEvery = 1,
            moveSteps = 1,
            patrolEvery = 20,
            lightFrames = 3, lightHitFrame = 2,
            heavyFrames = 8, heavyHitFrame = 4,
            parryFrames = 6,
            dodgeFrames = 6, dodgeStepEvery = 3, dodgeInv = 6,
            staggerLight = 5, staggerHeavy = 10, parryStagger = 8,
            dollHp0 = 24, dollHp1 = 40, dollHp2 = 30, dollHp3 = 26, dollHp4 = 260,
            aggroRange = 1,
            blankEvery = 5, blankDmg = 6, blankCd = 10,
            rageRange = 6, rageWindup = 3, rageDashSteps = 4, rageDashDmg = 30, rageDashCd = 12,
            rageEvery = 7, rageMeleeDmg = 12, rageMeleeCd = 10,
            sorrowRange = 5, sorrowEvery = 10, sorrowProjDmg = 8, sorrowSlow = 8, sorrowCd = 9,
            sorrowMoveEvery = 0,
            fearEvery = 3, fearChasePercent = 66, fearDmg = 6, fearCd = 9,
            forgetEvery = 10, forgetDmg = 10, forgetCd = 10,
            forgetPhaseEvery = 14,
            forgetSummonCount = 2,
            forgetBurstDmg = 10,
            forgetTeleDmg = 10,
            forgetTeleMinDist = 3,
            forgetTeleTries = 10,
            projStepEvery = 3, projLife = 36,
            slowSkipMod = 2,
            corruptThHigh = 70, corruptThMid = 50, corruptThLow = 30,
            corruptPHigh = 0, corruptPMid = 18, corruptPLow = 38, corruptPvlow = 60,
            corruptAsciiPercent = 60,
            endingMemHigh = 60, endingMemMid = 40,
            clueMemory = 8,
            saneMemoryGain = 15,
            npcFullMemory = 70,
            msgT = 150,
        };
    }
}
