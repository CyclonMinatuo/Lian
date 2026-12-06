/* ============================================================
 *  lian.c —— 《殓》纯 C 逻辑层（单文件实现）
 *
 *  由原控制台版 main.c / world.c / entities.c 合并改造而来：
 *   - 去除 windows.h / conio.h / 控制台渲染，只保留规则与数据
 *   - 阻塞式 dialog() 改为非阻塞 DialogState 状态机
 *   - 新增 Lian_* 导出 API 供 Unity (C# P/Invoke) 驱动
 *
 *  原版所有数值、AI 分支、文本内容保持 1:1。
 * ============================================================ */
#include "lian.h"
#include <stdio.h>   /* 仅用 snprintf 拼文本，不做任何控制台输出 */

/* ================= 全局 ================= */
Game G;
char cityGrid[MAP_H][MAP_W + 1];

/* ================= 可调参数 ================= */
LianParams GP;
static int gParamsReady = 0;

void Lian_DefaultParams(LianParams* o)
{
    if (!o) return;
    memset(o, 0, sizeof(*o));
    o->tickMs = 45;

    o->hpMax = 100; o->stamMax = 100; o->memMax = 100;

    o->lightDmg = 12; o->heavyDmg = 26;

    o->lightCost = 10; o->heavyCost = 25; o->dodgeCost = 20; o->parryCost = 15;

    o->rewindCost = 5; o->rewindCostPassive = 35;
    o->rewindHeal = 40;
    o->rewindInv = 10; o->passiveInv = 12;

    o->stamRegen = 3;
    o->moveEvery = 1; o->moveSteps = 1;
    o->patrolEvery = 20;

    o->lightFrames = 3; o->lightHitFrame = 2;
    o->heavyFrames = 8; o->heavyHitFrame = 4;
    o->parryFrames = 6;
    o->dodgeFrames = 6; o->dodgeStepEvery = 3; o->dodgeInv = 6;

    o->staggerLight = 5; o->staggerHeavy = 10; o->parryStagger = 8;

    o->dollHp0 = 24; o->dollHp1 = 40; o->dollHp2 = 30; o->dollHp3 = 26; o->dollHp4 = 260;

    o->aggroRange = 1;   /* 3x3 索敌 */

    o->blankEvery = 5; o->blankDmg = 6; o->blankCd = 10;

    o->rageRange = 6; o->rageWindup = 3; o->rageDashSteps = 4; o->rageDashDmg = 30; o->rageDashCd = 12;
    o->rageEvery = 7; o->rageMeleeDmg = 12; o->rageMeleeCd = 10;

    o->sorrowRange = 5; o->sorrowEvery = 10; o->sorrowProjDmg = 8; o->sorrowSlow = 8; o->sorrowCd = 9;
    o->sorrowMoveEvery = 0;   /* 0 = 炮台，不移动（字段保留兼容旧资产）*/

    o->fearEvery = 3; o->fearChasePercent = 66; o->fearDmg = 6; o->fearCd = 9;

    o->forgetEvery = 10; o->forgetDmg = 10; o->forgetCd = 10;
    o->forgetPhaseEvery = 14;
    o->forgetSummonCount = 2;
    o->forgetBurstDmg = 10;
    o->forgetTeleDmg = 10;
    o->forgetTeleMinDist = 3;
    o->forgetTeleTries = 10;

    o->projStepEvery = 3; o->projLife = 36;

    o->slowSkipMod = 2;

    o->corruptThHigh = 70; o->corruptThMid = 50; o->corruptThLow = 30;
    o->corruptPHigh = 0; o->corruptPMid = 18; o->corruptPLow = 38; o->corruptPvlow = 60;
    o->corruptAsciiPercent = 60;

    o->endingMemHigh = 60; o->endingMemMid = 40;

    o->clueMemory = 8;
    o->saneMemoryGain = 15;
    o->npcFullMemory = 70;
    o->msgT = 150;
}

void Lian_SetParams(const LianParams* in)
{
    if (!in) return;
    GP = *in;
    gParamsReady = 1;
    /* 旧资产缺这两个字段时会序列化成 0，这里兜底成原版速度 */
    if (GP.moveEvery < 1) GP.moveEvery = 1;
    if (GP.moveSteps < 1) GP.moveSteps = 1;
    if (GP.patrolEvery < 0) GP.patrolEvery = 0;
    /* 上限类参数直接作用到当前玩家（避免调小上限后血量仍超） */
    if (G.p.hp > GP.hpMax) G.p.hp = GP.hpMax;
    if (G.p.stam > GP.stamMax) G.p.stam = GP.stamMax;
    if (G.p.memory > GP.memMax) G.p.memory = GP.memMax;
    G.p.hpMax = GP.hpMax;
    G.p.stamMax = GP.stamMax;
}

void Lian_GetParams(LianParams* out)
{
    if (!out) return;
    if (!gParamsReady) { Lian_DefaultParams(&GP); gParamsReady = 1; }
    *out = GP;
}

int Lian_ParamsSize(void)
{
    return (int)sizeof(LianParams);
}

/* 所有对外入口都先确保参数已初始化为默认值 */
static void ensure_params(void)
{
    if (!gParamsReady) { Lian_DefaultParams(&GP); gParamsReady = 1; }
}


/* 外部关卡数据：由 Unity 侧从 Tilemap 导入，覆盖内置 CITY_SRC / DG1-3。
   导入后引擎按"所见即所得"处理——不再强制补边界墙，编辑器画什么就是什么。 */
static char cityOverride[MAP_H][MAP_W + 1];
static int  cityOverrideValid = 0;
static char dgOverride[CITY_DUNGEONS][AR_H][AR_W + 1];
static int  dgOverrideValid[CITY_DUNGEONS];
const int FDX[4] = { 1, 0, -1, 0 };
const int FDY[4] = { 0, 1, 0, -1 };

/* ================= 表世界地图数据 ================= */
/* # 建筑  . 街道  = 桥  1/2/3 异常点位(结界入口)  T 流浪者  P 出生点 */
static const char* CITY_SRC[MAP_H] = {
"##############################################",
"#............................................#",
"#..####..########....####......####..........#",
"#..####..########....####......####..........#",
"#..............#.....................#.......#",
"#.....P............................4.........#",
"#..####..====..####....####....####...####...#",
"#........=1=..................................",
"#........====....######......######....####..#",
"#................######......######.....5....#",
"#..####..........######......######....####..#",
"#..####...T..............................#...#",
"#.........====........####....####...........#",
"#.........=2=........####....####....####....#",
"#..####...====.......................####....#",
"#..####..........................####........#",
"#.......######....######..........####..####.#",
"#.......######....######.......6........####.#",
"#..####..........................####........#",
"#..........=====..............................",
"#..........=3=............####....####.......#",
"##############################################",
};

/* ================= 结界布局数据 ================= */
/* # 墙  . 地面  P 出生  E 出口  C 日志碎片
   b 空白木偶  r 怒木偶  s 哀木偶  f 惧木偶
   S 尚存理智的哀木偶(抉择点)  B 最终BOSS */
static const char* DG1[AR_H] = {
"########################################",
"#....................####..............#",
"#..b....................#..............#",
"#........P..............#....b.........#",
"#.......................#..............#",
"#..####.........####....#......r.......#",
"#..####.........####............#......#",
"#...............#...............#......#",
"#...#####.......#....b..........#...E..#",
"#...#............................#.....#",
"#...#...C...####......####......#..b...#",
"#..###.................####.....#......#",
"#......................................#",
"#..####....####....####.....####.......#",
"#......................................#",
"########################################",
};
static const char* DG2[AR_H] = {
"########################################",
"#...####........####.........####......#",
"#...####........####.........####..s...#",
"#......................................#",
"#......P....#######.............f......#",
"#...........#.....#....................#",
"#..s........#..C..#.......####.........#",
"#...........#.....#.......####.........#",
"#....####...#######....................#",
"#....####...........S...........b......#",
"#......................................#",
"#..####......####.........####.........#",
"#......................................#",
"#....f...........####............E.....#",
"#................####..........#.......#",
"########################################",
};
static const char* DG3[AR_H] = {
"########################################",
"#..####........####.........####.......#",
"#......................................#",
"#....f..........................f......#",
"#......................................#",
"#..####.......######......####.........#",
"#.............#....#...................#",
"#......P......#....#...................#",
"#.............######...................#",
"#..####........................####....#",
"#......................................#",
"#....b.........................b.......#",
"#..####........####.........####.......#",
"#......................................#",
"#...........E..........................#",
"########################################",
};

static const char* DG4[AR_H] = {
"########################################",
"#....####..........####..........####..#",
"#....####..........####..........####..#",
"#......................................#",
"#..P.......s...............s...........#",
"#....####....####....####....####......#",
"#....####....####....####....####......#",
"#......................................#",
"#............C.........s...............#",
"#......................................#",
"#....####....####....####....####......#",
"#....####....####....####....####......#",
"#...........b..............f......r....#",
"#......................................#",
"#..........b..................E........#",
"########################################",
};

static const char* DG5[AR_H] = {
"########################################",
"#......................................#",
"#..####....####....####....####...####.#",
"#..####....####....####....####...####.#",
"#......................................#",
"#..P.......s..........s........s.......#",
"#......................................#",
"#....####....####....####....####......#",
"#....####....####....####....####......#",
"#......................................#",
"#..........C...........s...............#",
"#......................................#",
"#....####....####....####....####......#",
"#....####....####....####....####......#",
"#..........f.........b.........E.......#",
"########################################",
};

static const char* DG6[AR_H] = {
"########################################",
"#......................................#",
"#..####..............####..............#",
"#..####..............####..............#",
"#...........s..............s...........#",
"#......................................#",
"#......................................#",
"#................B.....................#",
"#......................................#",
"#......................................#",
"#...........s..............s...........#",
"#..####..............####..............#",
"#..####..............####..............#",
"#..P.......C....................E......#",
"#......................................#",
"########################################",
};

static const char* DG_NAMES[CITY_DUNGEONS] =
{ "里世界 · 桥下巷道", "里世界 · 旧广播站", "里世界 · 天台结界",
  "里世界 · 废弃诊室", "里世界 · 停电车站", "里世界 · 钟楼" };

static const char* CLUE_TEXT[CITY_DUNGEONS] = {
    "【日志残页1】\"……楼下的争吵声已经第三晚了。我盯着天花板，\n"
    "   天花板却先盯着我。它的轮廓像一个人偶……\"",
    "【日志残页2】\"广播站旧喇叭半夜自己响了。放的是晚安曲，\n"
    "   可收音机十年前就断了电。有人在替谁说晚安……\"",
    "【日志残页3】\"我看清它了。它不是从外面来的。\n"
    "   它是我忘掉的那些事，叠在一起，站了起来。\"　——最后一页，字迹是你的。",
    "【日志残页4】\"诊室的长椅上坐着六个人，谁也没有挂号单。\n"
    "   叫号器一直念我的名字，念到第七遍时，我才发现自己没在排队。\"",
    "【日志残页5】\"末班车每天零点十七分进站，从来没人下车，也从来不关门。\n"
    "   站台的钟停在同一秒。我记得那一秒我在等谁，却想不起她叫什么。\"",
    "【日志残页6】\"钟楼里没有钟。只有一个人在缝一件不像自己的衣服，\n"
    "   缝一针，就忘掉一件事。她抬起头，是我。\"　——扉页，字迹和你一样。",
};

/* ================= 对话文本 ================= */
static const char* NPC_L1[] = {
    "流浪者: 桥上那位白衣老者？……你还在提他？",
    "流浪者: 可这桥上，从来就没有什么老者啊。",
    "流浪者: 你手里那把刀……缠着白布？快收起来！",
    "流浪者: 结界在变多。人们睡不着，怒气无处安放。",
    "流浪者: 清掉结界里的人偶，现实的怪事才会停。",
};
static const char* NPC_L2[] = {
    "流浪者: 你的脸……我好像在哪见过？",
    "流浪者: 想不起来了。最近，谁都像见过，谁都像没见过。",
};
static const char* SANE_L[] = {
    "人偶(头顶\"哀\"字，却跪在地上): 别……别过来……",
    "人偶: 我还记得。我记得她站在阳台上收衣服，",
    "人偶: 记得雨里有皂角味。我不想去伤害谁……",
    "入殓刀在鞘中轻颤，发出极轻的嗡鸣。",
};
static const char* DUNGEON_INTRO[] = {
    "你握住刀柄。世界像水面一样裂开——",
    "你越过了那道看不见的线。",
};

static const char* END_A[] = {
    "【结局·以无我，送苍生】",
    "【遗忘】散成漫天白屑，落在你肩上，像一场迟来的雪。",
    "结界一层层散去。现实里的城市，灯火恢复了人的温度。",
    "你想起自己的名字，想起桥上的风。",
    "刀鞘上铭文映着月光：以无我，送苍生。",
    "——这一世的殓者，终于被人记住了。",
};
static const char* END_B[] = {
    "【结局·半张脸的名字】",
    "城恢复了安静。有人在网上发帖：好像有个拿刀的人救了我们？",
    "你想附上一句\"是我\"，却发现自己想不起完整名字。",
    "记忆里只剩三样东西：桥、白布、和刀鞘上的八个字。",
    "以无我，送苍生。",
};
static const char* END_C[] = {
    "【结局·轮回】",
    "最后一战结束了。可你望着手中的刀，怎么也想不起——",
    "自己是谁。",
    "入殓刀轻轻一颤，从你掌中脱落，化作一道白光飞向城市另一端。",
    "它会找到下一个走投无路的人。",
    "代代殓者，皆被遗忘。",
};
static const char* END_D[] = {
    "【结局·未竟】",
    "你倒下了。这一次，刀没有再动。",
    "白布散开，刀身坠地，脆响像桥下的水声。",
    "许多年后，又有人在桥上遇见一位白衣老者……",
};

/* ================= 工具 ================= */
static int mdist(int x1, int y1, int x2, int y2)
{ return abs(x1 - x2) + abs(y1 - y2); }

/* 切比雪夫距离：aggroRange=1 时正好是「以自己为中心的 3x3」九宫格。
   注意 mdist 是曼哈顿距离，<=1 只覆盖十字四格（不含斜角），索敌要用这个。 */
static int cheb(int x1, int y1, int x2, int y2)
{
    int dx = abs(x1 - x2), dy = abs(y1 - y2);
    return dx > dy ? dx : dy;
}

/* 该格是否有人偶（防止重叠） */
static int doll_at(int x, int y)
{
    int i;
    for (i = 0; i < G.dg.dollCount; i++) {
        Doll* d = &G.dg.dolls[i];
        if (d->active && d->x == x && d->y == y) return 1;
    }
    return 0;
}

/* 结界内移动判定 */
static int walkable(int x, int y)
{
    if (x < 0 || y < 0 || x >= AR_W || y >= AR_H) return 0;
    return G.dg.grid[y][x] != '#';
}

/* ================= 消息 / 对话 ================= */
void push_msg(const char* s)
{
    strncpy(G.msg, s, sizeof(G.msg) - 1);
    G.msg[sizeof(G.msg) - 1] = '\0';
    G.msgT = GP.msgT;
}

/* 记忆侵蚀文本 */
void corrupt_text(const char* src, char* dst, int dstSize)
{
    double p;
    int i = 0, o = 0;
    int mem = G.p.memory;
    if (mem >= GP.corruptThHigh)      p = GP.corruptPHigh / 100.0;
    else if (mem >= GP.corruptThMid)  p = GP.corruptPMid / 100.0;
    else if (mem >= GP.corruptThLow)  p = GP.corruptPLow / 100.0;
    else                              p = GP.corruptPvlow / 100.0;

    while (src[i] && o < dstSize - 4) {
        unsigned char c = (unsigned char)src[i];
        if (c >= 0xE0 && (unsigned char)src[i+1] && (unsigned char)src[i+2]) {
            if ((double)rand() / RAND_MAX < p) {
                dst[o++] = (char)0xE2; dst[o++] = (char)0x96; dst[o++] = (char)0x92; /* ▒ */
                i += 3;
            } else {
                dst[o++] = src[i++]; dst[o++] = src[i++]; dst[o++] = src[i++];
            }
        } else if (c < 0x80) {
            if (c != '\n' && (double)rand() / RAND_MAX < p * GP.corruptAsciiPercent / 100.0) {
                dst[o++] = '?'; i++;
            } else dst[o++] = src[i++];
        } else {
            dst[o++] = src[i++];
        }
    }
    dst[o] = '\0';
}

/* 打开非阻塞对话：文本在此刻定型（含记忆侵蚀），之后逐行推进 */
void begin_dialog(const char* const* lines, int n, int choices,
                  ContinuePoint cont, int pendingIdx)
{
    DialogState* d = &G.dlg;
    int i;
    memset(d, 0, sizeof(*d));
    if (n > DIALOG_MAX_LINES) n = DIALOG_MAX_LINES;
    d->active = 1;
    d->n = n;
    d->i = 0;
    d->choices = choices;
    d->cont = cont;
    d->pendingIdx = pendingIdx;
    d->result = 0;
    for (i = 0; i < n; i++)
        corrupt_text(lines[i], d->lines[i], DIALOG_LINE_LEN);
}

/* 对话结束：执行续行动作 */
static void finish_dialog(int result)
{
    DialogState* d = &G.dlg;
    ContinuePoint cont = d->cont;
    int pending = d->pendingIdx;
    d->active = 0;

    switch (cont) {
    case CONT_CLUE_MSG:
    {
        char buf[64];
        snprintf(buf, sizeof(buf), "记忆碎片 +%d", GP.clueMemory);
        push_msg(buf);
        break;
    }

    case CONT_SANE_AFTER:
        G.choice = result;
        if (result == 1) {
            push_msg("你完成了入殓。她的脸上，有一种解脱。");
        } else {
            char buf[128];
            G.p.memory += GP.saneMemoryGain;
            if (G.p.memory > GP.memMax) G.p.memory = GP.memMax;
            snprintf(buf, sizeof(buf), "你收刀入鞘。她散作微光，留下一段记忆碎片(+%d)。", GP.saneMemoryGain);
            push_msg(buf);
        }
        {
            int i;
            for (i = 0; i < G.dg.dollCount; i++)
                if (G.dg.dolls[i].active && G.dg.dolls[i].sane) {
                    G.dg.dolls[i].active = 0;
                    G.dg.dolls[i].hp = 0;
                }
        }
        break;

    case CONT_ENTER_DUNGEON:
        load_dungeon(pending);
        G.state = GS_DUNGEON;
        break;

    case CONT_ENDING_FINISH:
        init_game();
        break;

    default:
        break;
    }
}

/* ================= 线索拾取 ================= */
void give_clue(int memBonus, const char* text)
{
    const char* frag[1];
    frag[0] = text;
    G.clueCount++;
    G.p.memory += memBonus;
    if (G.p.memory > GP.memMax) G.p.memory = GP.memMax;
    begin_dialog(frag, 1, 0, CONT_CLUE_MSG, 0);
}

/* ================= 初始化 ================= */
void init_game(void)
{
    int i, j;
    memset(&G, 0, sizeof(G));
    G.state = GS_TITLE;

    G.p.hpMax = GP.hpMax;   G.p.hp = GP.hpMax;
    G.p.stamMax = GP.stamMax; G.p.stam = GP.stamMax;
    G.p.memory = GP.memMax;
    G.p.face = 0;

    /* 复制表世界地图 */
    for (i = 0; i < MAP_H; i++) {
        if (cityOverrideValid) {
            memcpy(cityGrid[i], cityOverride[i], MAP_W);
            cityGrid[i][MAP_W] = '\0';
        } else {
            strncpy(cityGrid[i], CITY_SRC[i], MAP_W);
            cityGrid[i][MAP_W] = '\0';
            for (j = 0; j < MAP_W; j++)
                if (cityGrid[i][j] == '\0') cityGrid[i][j] = '.';
            cityGrid[i][MAP_W - 1] = '#';
        }
    }
    /* 出生点：优先找 'P'，找不到就在地图里挑一个可走格（防止手刷地图抹掉出生点导致卡墙） */
    {
        int found = 0;
        for (i = 0; i < MAP_H; i++)
            for (j = 0; j < MAP_W; j++)
                if (cityGrid[i][j] == 'P') { G.p.x = j; G.p.y = i; cityGrid[i][j] = '.'; found = 1; }
        if (!found) {
            for (i = 1; i < MAP_H - 1 && !found; i++)
                for (j = 1; j < MAP_W - 1; j++)
                    if (cityGrid[i][j] == '.' || cityGrid[i][j] == '=' ||
                        cityGrid[i][j] == 'T' || cityGrid[i][j] == '1' ||
                        cityGrid[i][j] == '2' || cityGrid[i][j] == '3') {
                        G.p.x = j; G.p.y = i; found = 1; break;
                    }
        }
    }
}

/* ================= 对话场景 ================= */
static void npc_talk(void)
{
    if (G.p.memory >= GP.npcFullMemory) begin_dialog(NPC_L1, 5, 0, CONT_NONE, 0);
    else                  begin_dialog(NPC_L2, 2, 0, CONT_NONE, 0);
}

static void npc_sane(void)
{
    /* 结界2 内的尚存理智人偶：抉择点（结算在 CONT_SANE_AFTER） */
    begin_dialog(SANE_L, 4, 1, CONT_SANE_AFTER, 0);
}

/* ================= 表世界交互 ================= */

/* 从结界回到表世界：把玩家放到该结界入口旁边，避免沿用结界内的坐标 */
static void exit_to_city(void)
{
    int i, j;
    char gate = (char)('1' + G.dg.idx);
    G.state = GS_CITY;
    for (i = 0; i < MAP_H; i++) {
        for (j = 0; j < MAP_W; j++) {
            if (cityGrid[i][j] != gate) continue;
            {
                int ox[4] = {0, 0, 1, -1}, oy[4] = {1, -1, 0, 0};
                int d;
                for (d = 0; d < 4; d++) {
                    int nx = j + ox[d], ny = i + oy[d];
                    if (nx < 0 || ny < 0 || nx >= MAP_W || ny >= MAP_H) continue;
                    if (cityGrid[ny][nx] == '#') continue;
                    G.p.x = nx; G.p.y = ny;
                    return;
                }
                G.p.x = j; G.p.y = i;
            }
            return;
        }
    }
}

/* 处理结界入口；返回 1 表示已处理（含提示/已开对话） */
/* 解锁链：1/2 自由 → 3 需 1+2 → 4 需 1+2+3 → 5 需 4 → 6 需 5 */
static int gate_locked(int idx)
{
    int i;
    /* 只有最后一关（Boss 关）上锁：需先平息其余全部结界 */
    if (idx != CITY_DUNGEONS - 1) return 0;
    for (i = 0; i < CITY_DUNGEONS - 1; i++)
        if (!G.dgCleared[i]) return 1;
    return 0;
}

static int try_enter_gate(char c)
{
    int idx;
    if (c < '1' || c > ('0' + CITY_DUNGEONS)) return 0;
    idx = c - '1';
    if (gate_locked(idx)) {
        push_msg("结界纹丝不动。也许要先平息别处的异常。");
        return 1;
    }
    if (G.dgCleared[idx]) { push_msg("这里的结界已经散去。"); return 1; }
    begin_dialog(DUNGEON_INTRO, 2, 0, CONT_ENTER_DUNGEON, idx);
    return 1;
}

static void city_interact(void)
{
    int d;
    char self, around[4] = {0};
    for (d = 0; d < 4; d++) {
        int tx = G.p.x + FDX[d], ty = G.p.y + FDY[d];
        if (tx < 0 || ty < 0 || tx >= MAP_W || ty >= MAP_H) continue;
        around[d] = cityGrid[ty][tx];
    }
    self = cityGrid[G.p.y][G.p.x];
    if (self == 'T') { npc_talk(); return; }
    if (try_enter_gate(self)) return;
    for (d = 0; d < 4; d++) {
        char c = around[d];
        if (c == 'T') { npc_talk(); return; }
        if (try_enter_gate(c)) return;
    }
    push_msg("这里没有什么可交互的东西。");
}

/* 供 entities 调用的钩子 */
void lian_sane_choice(void) { npc_sane(); }

void lian_clue_found(void)
{ give_clue(GP.clueMemory, dungeon_clue_text(G.dg.idx)); }

/* ================= 结局 ================= */
static void show_ending(void)
{
    const char* const* L; int n;
    DialogState* d = &G.dlg;
    char stat[DIALOG_LINE_LEN];

    switch (G.ending) {
    case 1: L = END_A; n = 6; break;
    case 2: L = END_B; n = 5; break;
    case 3: L = END_C; n = 6; break;
    default: L = END_D; n = 4; break;
    }

    G.state = GS_ENDING;

    memset(d, 0, sizeof(*d));
    d->active = 1;
    d->n = 0;
    d->i = 0;
    d->choices = 0;
    d->cont = CONT_ENDING_FINISH;
    {
        int i;
        for (i = 0; i < n && d->n < DIALOG_MAX_LINES - 2; i++)
            corrupt_text(L[i], d->lines[d->n++], DIALOG_LINE_LEN);
    }
    if (G.choice == 2) {
        strncpy(d->lines[d->n],
                "（你曾对一个人偶伸出手，而不是刀。也许这就是你仍被记得的原因。）",
                DIALOG_LINE_LEN - 1);
        d->n++;
    }
    snprintf(stat, sizeof(stat),
             "回溯统计：主动回溯 %d 次  |  记忆留存 %d/%d　　[任意键] 回到标题",
             G.p.rewinds, G.p.memory, GP.memMax);
    strncpy(d->lines[d->n], stat, DIALOG_LINE_LEN - 1);
    d->n++;
}

/* ================= 表世界更新 ================= */
static void city_update(int key, int keySpecial)
{
    int nx = G.p.x, ny = G.p.y, c, moved = 0;
    switch (keySpecial) {
    case 72: ny--; G.p.face = 3; moved = 1; break;
    case 80: ny++; G.p.face = 1; moved = 1; break;
    case 75: nx--; G.p.face = 2; moved = 1; break;
    case 77: nx++; G.p.face = 0; moved = 1; break;
    default: break;
    }
    switch (key) {
    case 'w': ny--; G.p.face = 3; moved = 1; break;
    case 's': ny++; G.p.face = 1; moved = 1; break;
    case 'a': nx--; G.p.face = 2; moved = 1; break;
    case 'd': nx++; G.p.face = 0; moved = 1; break;
    case 'e': city_interact(); return;
    case 27:  G.state = GS_QUIT; return;
    default: break;
    }
    if (!moved) return;
    /* 移速：每 moveEvery 帧走一次，每次走 moveSteps 格（默认 1/1 = 原版） */
    if (GP.moveEvery > 1 && (G.frame % GP.moveEvery)) return;
    {
        int steps = GP.moveSteps < 1 ? 1 : GP.moveSteps;
        int s;
        for (s = 0; s < steps; s++) {
            c = (nx >= 0 && ny >= 0 && nx < MAP_W && ny < MAP_H) ? cityGrid[ny][nx] : '#';
            if (c == '#') break;
            G.p.x = nx; G.p.y = ny;
            nx += FDX[G.p.face]; ny += FDY[G.p.face];
        }
    }
    c = cityGrid[G.p.y][G.p.x];
    if (c == '1' || c == '2' || c == '3')
        push_msg("【异常点位】空气里有细微的裂响。按 E 进入结界。");
}

/* ================= 结界加载 ================= */
int load_dungeon(int idx)
{
    static const char* const* LAYOUTS[CITY_DUNGEONS] = { DG1, DG2, DG3, DG4, DG5, DG6 };
    const char* const* lay = LAYOUTS[idx];
    int i, j;
    Dungeon* dg = &G.dg;

    memset(dg, 0, sizeof(Dungeon));
    dg->idx = idx;
    dg->isBoss = 0;                 /* 由地图里是否真的有 'B' 决定，不再按索引硬编码 */
    strncpy(dg->name, DG_NAMES[idx], sizeof(dg->name) - 1);

    if (dgOverrideValid[idx]) {
        for (i = 0; i < AR_H; i++) {
            memcpy(dg->grid[i], dgOverride[idx][i], AR_W);
            dg->grid[i][AR_W] = '\0';
        }
    } else {
        for (i = 0; i < AR_H; i++) {
            const char* row = lay[i];
            for (j = 0; j < AR_W; j++) {
                char c = row[j] ? row[j] : '.';
                dg->grid[i][j] = c;
            }
            dg->grid[i][AR_W] = '\0';
            dg->grid[i][AR_W - 1] = '#';
            dg->grid[i][0] = '#';
        }
        for (j = 0; j < AR_W; j++) { dg->grid[0][j] = '#'; dg->grid[AR_H - 1][j] = '#'; }
    }

    dg->dollCount = 0;
    for (i = 0; i < AR_H; i++) {
        for (j = 0; j < AR_W; j++) {
            char c = dg->grid[i][j];
            switch (c) {
            case 'P': G.p.x = j; G.p.y = i; dg->grid[i][j] = '.'; break;
            case 'b': spawn_doll(DK_BLANK,  j, i, 0); dg->grid[i][j] = '.'; break;
            case 'r': spawn_doll(DK_RAGE,   j, i, 0); dg->grid[i][j] = '.'; break;
            case 's': spawn_doll(DK_SORROW, j, i, 0); dg->grid[i][j] = '.'; break;
            case 'f': spawn_doll(DK_FEAR,   j, i, 0); dg->grid[i][j] = '.'; break;
            case 'B': spawn_doll(DK_FORGET, j, i, 0); dg->grid[i][j] = '.'; dg->isBoss = 1; break;
            case 'S': spawn_doll(DK_SORROW, j, i, 1); dg->grid[i][j] = '.'; break;
            }
        }
    }
    G.p.passiveUsed = 0;
    G.p.slowT = 0;
    G.p.act = ST_IDLE; G.p.actT = 0;
    G.bossDead = 0;
    for (i = 0; i < MAX_PROJ; i++) dg->projs[i].active = 0;
    return 1;
}

const char* dungeon_clue_text(int idx)
{
    if (idx < 0 || idx >= CITY_DUNGEONS) return "";
    return CLUE_TEXT[idx];
}

int tile_walkable(int x, int y)
{
    if (x < 0 || y < 0 || x >= MAP_W || y >= MAP_H) return 0;
    return cityGrid[y][x] != '#';
}

/* ================= 战斗判定 ================= */
/* 命中人偶：返回命中数 */
static int hit_dolls(int tx, int ty, int dmg, int stagger)
{
    int i, hit = 0;
    for (i = 0; i < G.dg.dollCount; i++) {
        Doll* d = &G.dg.dolls[i];
        if (!d->active || d->hp <= 0) continue;
        if (d->x == tx && d->y == ty) {
            d->hp -= dmg;
            d->ai = 99; d->t = stagger;      /* 硬直 */
            hit++;
            if (d->hp <= 0) {
                d->active = 0;
                if (d->kind == DK_FORGET) {
                    /* 最终BOSS：依据记忆留存决定结局 */
                    G.bossDead = 1;
                    G.dg.cleared = 1;
                    if (G.p.memory >= GP.endingMemHigh)      G.ending = 1;
                    else if (G.p.memory >= GP.endingMemMid) G.ending = 2;
                    else                                    G.ending = 3;
                    push_msg("【遗忘】发出一声没有声音的悲鸣——");
                } else {
                    push_msg("一只人偶被送走了。");
                }
            }
        }
    }
    return hit;
}

/* 人偶对玩家的攻击入口（含弹反/闪避判定） */
static void doll_hit_player(Doll* d, int dmg, int slow)
{
    Player* p = &G.p;
    if (p->invT > 0) return;
    if (p->act == ST_DODGE) { push_msg("你侧身避开了。"); return; }
    if (p->act == ST_PARRY && p->actT > 0) {
        push_msg("弹反！刀背磕开它的手臂——");
        if (d) { d->ai = 99; d->t = GP.parryStagger; }      /* 人偶被弹反硬直 */
        return;
    }
    p->hp -= dmg;
    if (slow > 0) p->slowT = slow;
    if (p->hp <= 0) {
        p->hp = 0;
        if (!p->passiveUsed) {
            /* 被动回溯：入殓刀自主触发 */
            int i;
            p->passiveUsed = 1;
            p->memory -= GP.rewindCostPassive;
            if (p->memory < 0) p->memory = 0;
            p->hp = p->hpMax;
            p->stam = p->stamMax;
            p->invT = GP.passiveInv;
            p->rewinds++;
            for (i = 0; i < MAX_PROJ; i++) G.dg.projs[i].active = 0;
            push_msg("【被动回溯】刀自己动了。白光吞没伤口——代价是你又忘了一些事。");
        } else {
            /* 无回溯可用 → 力竭结局 */
            G.ending = 0;
            G.bossDead = 1;                   /* 借用 bossDead 触发结局流程 */
            G.state = GS_CITY;                /* 防止继续结算 */
        }
    }
}

/* 主动回溯 */
static void try_rewind(void)
{
    Player* p = &G.p;
    int i;
    if (p->memory < GP.rewindCost) {
        push_msg("记忆不够了。刀柄上的白布，又暗了一分。");
        return;
    }
    p->memory -= GP.rewindCost;
    { int h = p->hp + GP.rewindHeal; p->hp = h > p->hpMax ? p->hpMax : h; }
    p->stam = p->stamMax;
    p->invT = GP.rewindInv;
    p->slowT = 0;
    p->rewinds++;
    for (i = 0; i < MAX_PROJ; i++) G.dg.projs[i].active = 0;
    push_msg("【回溯】血回到了血管里，伤留在了它们身上。");
}

/* ================= 玩家 ================= */
void player_update(int key, int keySpecial)
{
    Player* p = &G.p;
    int nx = p->x, ny = p->y, tx = 0, ty = 0, moved = 0;

    if (p->invT > 0) p->invT--;
    if (p->slowT > 0) p->slowT--;

    /* 体力回复 */
    if (p->act == ST_IDLE && p->stam < p->stamMax) {
        p->stam += GP.stamRegen;
        if (p->stam > p->stamMax) p->stam = p->stamMax;
    }

    /* 动作推进 */
    if (p->act != ST_IDLE) {
        p->actT--;
        if (p->act == ST_DODGE && p->actT % GP.dodgeStepEvery == 0 && p->actT > 0) {
            nx = p->x + p->ddx; ny = p->y + p->ddy;
            if (walkable(nx, ny)) { p->x = nx; p->y = ny; }
        }
        if (p->act == ST_HEAVY && p->actT == GP.heavyHitFrame) {   /* 重击命中帧 */
            tx = p->x + FDX[p->face]; ty = p->y + FDY[p->face];
            hit_dolls(tx, ty, GP.heavyDmg, GP.staggerHeavy);
        }
        if (p->act == ST_LIGHT && p->actT == GP.lightHitFrame) {   /* 轻击命中帧 */
            tx = p->x + FDX[p->face]; ty = p->y + FDY[p->face];
            hit_dolls(tx, ty, GP.lightDmg, GP.staggerLight);
        }
        if (p->actT <= 0) p->act = ST_IDLE;
        return;                                /* 动作帧内不能移动/出招 */
    }

    /* 动作触发 */
    switch (key) {
    case 'j':                                   /* 轻击 */
        if (p->stam >= GP.lightCost) {
            p->stam -= GP.lightCost;
            p->act = ST_LIGHT; p->actT = GP.lightFrames;
        }
        return;
    case 'k':                                   /* 重击 */
        if (p->stam >= GP.heavyCost) {
            p->stam -= GP.heavyCost;
            p->act = ST_HEAVY; p->actT = GP.heavyFrames;
        }
        return;
    case 'l':                                   /* 弹反 */
        if (p->stam >= GP.parryCost) {
            p->stam -= GP.parryCost;
            p->act = ST_PARRY; p->actT = GP.parryFrames;
        }
        return;
    case ' ':                                   /* 闪避 */
        if (p->stam >= GP.dodgeCost) {
            p->stam -= GP.dodgeCost;
            p->act = ST_DODGE; p->actT = GP.dodgeFrames;
            p->invT = GP.dodgeInv;
            p->ddx = FDX[p->face]; p->ddy = FDY[p->face];
        }
        return;
    case 'r':                                   /* 主动回溯 */
        try_rewind();
        return;
    case 'e':                                   /* 交互 */
        /* 出口：脚下或四邻任一方向有 E 就算站在出口上 */
        {
            int onExit, adjExit = 0, d;
            onExit = (p->x >= 0 && p->y >= 0 && p->x < AR_W && p->y < AR_H
                      && G.dg.grid[p->y][p->x] == 'E');
            for (d = 0; d < 4 && !adjExit; d++) {
                int ex = p->x + FDX[d], ey = p->y + FDY[d];
                if (ex < 0 || ey < 0 || ex >= AR_W || ey >= AR_H) continue;
                if (G.dg.grid[ey][ex] == 'E') adjExit = 1;
            }
            if (onExit || adjExit) {
                if (G.dg.cleared) {
                    G.dgCleared[G.dg.idx] = 1;
                    exit_to_city();
                    push_msg("你回到现实。结界散去，这里的风声正常了。");
                } else {
                    push_msg("出口被结界封着。先清剿人偶。");
                }
                return;
            }
        }
        /* 尚存理智的人偶 */
        {
            int i;
            for (i = 0; i < G.dg.dollCount; i++) {
                Doll* d2 = &G.dg.dolls[i];
                if (!d2->active || !d2->sane) continue;
                if (mdist(p->x, p->y, d2->x, d2->y) <= 1) {
                    lian_sane_choice();
                    return;
                }
            }
        }
        push_msg("没有可交互的对象。");
        return;
    case 27:
        G.state = GS_QUIT;
        return;
    default: break;
    }

    /* 方向 */
    if (keySpecial == 72 || key == 'w')      { p->face = 3; ny = p->y - 1; moved = 1; }
    else if (keySpecial == 80 || key == 's') { p->face = 1; ny = p->y + 1; moved = 1; }
    else if (keySpecial == 75 || key == 'a') { p->face = 2; nx = p->x - 1; moved = 1; }
    else if (keySpecial == 77 || key == 'd') { p->face = 0; nx = p->x + 1; moved = 1; }

    if (moved && p->slowT > 0 && GP.slowSkipMod > 0 && (G.frame % GP.slowSkipMod)) return;   /* 减速：隔帧移动 */
    /* 移速：每 moveEvery 帧走一次（默认 1 = 每帧），每次走 moveSteps 格（默认 1） */
    if (moved && GP.moveEvery > 1 && (G.frame % GP.moveEvery)) return;
    if (moved) {
        int steps = GP.moveSteps < 1 ? 1 : GP.moveSteps;
        int s;
        for (s = 0; s < steps; s++) {
            if (!walkable(nx, ny) || doll_at(nx, ny)) break;
            p->x = nx; p->y = ny;
            nx += FDX[p->face]; ny += FDY[p->face];
        }
        /* 线索拾取 */
        if (G.dg.grid[p->y][p->x] == 'C' && !G.dg.clueTaken) {
            G.dg.clueTaken = 1;
            G.dg.grid[p->y][p->x] = '.';
            lian_clue_found();
        }
        /* 出口提示（脚下 + 四邻，站在出口格上也要提示） */
        {
            int d, near;
            near = (p->x >= 0 && p->y >= 0 && p->x < AR_W && p->y < AR_H
                    && G.dg.grid[p->y][p->x] == 'E');
            for (d = 0; d < 4 && !near; d++) {
                int ex = p->x + FDX[d], ey = p->y + FDY[d];
                if (ex < 0 || ey < 0 || ex >= AR_W || ey >= AR_H) continue;
                if (G.dg.grid[ey][ex] == 'E') near = 1;
            }
            if (near)
                push_msg(G.dg.cleared ? "出口已开启，按 E 离开结界。" : "出口被结界封着。先清剿人偶。");
        }
    }
}

/* ================= 发射物 ================= */
static void fire(int x, int y, int dx, int dy, int dmg, int slow)
{
    int i;
    for (i = 0; i < MAX_PROJ; i++) {
        Proj* pr = &G.dg.projs[i];
        if (!pr->active) {
            pr->active = 1; pr->x = x; pr->y = y;
            pr->dx = dx; pr->dy = dy;
            pr->dmg = dmg; pr->slow = slow; pr->life = GP.projLife;
            return;
        }
    }
}

void projs_update(void)
{
    int i;
    Player* p = &G.p;
    for (i = 0; i < MAX_PROJ; i++) {
        Proj* pr = &G.dg.projs[i];
        if (!pr->active) continue;
        if (GP.projStepEvery > 0 && G.frame % GP.projStepEvery == 0) {  /* 每 N 帧走1格 */
            int nx = pr->x + pr->dx, ny = pr->y + pr->dy;
            if (!walkable(nx, ny)) { pr->active = 0; continue; }
            pr->x = nx; pr->y = ny;
        }
        if (pr->x == p->x && pr->y == p->y) {
            doll_hit_player(NULL, pr->dmg, pr->slow);
            pr->active = 0;
            continue;
        }
        if (--pr->life <= 0) pr->active = 0;
    }
}

/* ================= 人偶 AI ================= */
static void step_toward(Doll* d, int tx, int ty, int speed)
{
    int i, dx = 0, dy = 0;
    if (speed <= 0) return;
    for (i = 0; i < speed; i++) {
        int nx, ny;
        if (abs(tx - d->x) >= abs(ty - d->y)) dx = (tx > d->x) - (tx < d->x);
        else                                  dy = (ty > d->y) - (ty < d->y);
        nx = d->x + dx; ny = d->y + dy;
        if (walkable(nx, ny) && !doll_at(nx, ny)
            && !(nx == G.p.x && ny == G.p.y)) { d->x = nx; d->y = ny; }
        else break;
    }
}

static void random_step(Doll* d)
{
    int dir = rand() % 4;
    int nx = d->x + FDX[dir], ny = d->y + FDY[dir];
    if (walkable(nx, ny) && !doll_at(nx, ny)
        && !(nx == G.p.x && ny == G.p.y)) { d->x = nx; d->y = ny; }
}

void spawn_doll(DollKind k, int x, int y, int sane)
{
    Doll* d;
    int i;
    for (i = 0; i < MAX_DOLLS; i++) {
        d = &G.dg.dolls[i];
        if (d->active) continue;
        memset(d, 0, sizeof(Doll));
        d->active = 1;
        d->kind = k;
        d->x = x; d->y = y;
        d->sane = sane;
        switch (k) {
        case DK_BLANK:  d->hpMax = GP.dollHp0; break;
        case DK_RAGE:   d->hpMax = GP.dollHp1; break;
        case DK_SORROW: d->hpMax = GP.dollHp2; break;
        case DK_FEAR:   d->hpMax = GP.dollHp3; break;
        case DK_FORGET: d->hpMax = GP.dollHp4; break;
        }
        d->hp = d->hpMax;
        /* 关键：维护计数，否则所有 AI/渲染循环都不会执行 */
        if (i + 1 > G.dg.dollCount) G.dg.dollCount = i + 1;
        return;
    }
}

/* 索敌：以自己为中心的 (2*aggroRange+1) x (2*aggroRange+1) 范围 */
static int can_aggro(const Doll* d)
{
    if (GP.aggroRange <= 0) return 1;
    return d->aggro;
}

void dolls_update(void)
{
    Player* p = &G.p;
    int i;
    static int phase = 0;          /* BOSS 阶段计数器（原版为函数内 static） */

    for (i = 0; i < G.dg.dollCount; i++) {
        Doll* d = &G.dg.dolls[i];
        if (!d->active) continue;
        if (d->sane) continue;          /* 尚存理智的人偶：中立，不攻击 */
        if (d->atkCd > 0) d->atkCd--;

        /* 巡逻：还没发现玩家时随机走动（BOSS 与尚存理智者除外）。
           +i*3 让多只木偶错开节奏，不至于整屏同步抖动。 */
        if (!d->aggro && d->kind != DK_FORGET && GP.patrolEvery > 0
            && (G.frame + i * 3) % GP.patrolEvery == 0) {
            int dir = rand() % 4;
            step_toward(d, d->x + FDX[dir], d->y + FDY[dir], 1);
        }

        /* 索敌：进入以自己为中心的 (2*aggroRange+1)^2 视野后永久锁定 */
        if (GP.aggroRange > 0 && !d->aggro
            && cheb(d->x, d->y, G.p.x, G.p.y) <= GP.aggroRange)
            d->aggro = 1;

        /* 硬直 */
        if (d->ai == 99) { if (--d->t <= 0) d->ai = 0; continue; }

        switch (d->kind) {

        case DK_BLANK:      /* 空白木偶：慢速逼近，近战 */
            if (can_aggro(d) && GP.blankEvery > 0 && G.frame % GP.blankEvery == 0) step_toward(d, p->x, p->y, 1);
            if (mdist(d->x, d->y, p->x, p->y) <= 1 && d->atkCd == 0) {
                doll_hit_player(d, GP.blankDmg, 0);
                d->atkCd = GP.blankCd;
            }
            break;

        case DK_RAGE:       /* 怒木偶：蓄力→直线冲撞 */
            if (d->t > 0) {                       /* 蓄力帧 */
                d->t--;
                if (d->t == 0) {                  /* 冲锋结算 */
                    int steps, dx = (p->x > d->x) - (p->x < d->x);
                    int dy = (p->y > d->y) - (p->y < d->y);
                    for (steps = 0; steps < GP.rageDashSteps; steps++) {
                        int nx = d->x + dx, ny = d->y + dy;
                        if (!walkable(nx, ny)) break;
                        d->x = nx; d->y = ny;
                        if (mdist(d->x, d->y, p->x, p->y) <= 1) {
                            doll_hit_player(d, GP.rageDashDmg, 0);
                            break;
                        }
                    }
                    d->atkCd = GP.rageDashCd;
                    d->dashed = 1;                 /* 每场战斗只冲一次，之后贴脸肉搏 */
                }
                break;
            }
            if (can_aggro(d) && !d->dashed && d->atkCd == 0 && mdist(d->x, d->y, p->x, p->y) <= GP.rageRange) {
                d->t = GP.rageWindup;                          /* 进入蓄力 */
                break;
            }
            if (can_aggro(d) && GP.rageEvery > 0 && G.frame % GP.rageEvery == 0) step_toward(d, p->x, p->y, 1);
            if (mdist(d->x, d->y, p->x, p->y) <= 1 && d->atkCd == 0) {
                doll_hit_player(d, GP.rageMeleeDmg, 0);
                d->atkCd = GP.rageMeleeCd;
            }
            break;

        case DK_SORROW:     /* 哀木偶：炮台，站定远程射击（不移动，射程内才开火） */
            {
                int attackFrame = (can_aggro(d) && GP.sorrowEvery > 0
                                   && G.frame % GP.sorrowEvery == 0 && d->atkCd == 0
                                   && mdist(d->x, d->y, p->x, p->y) <= GP.sorrowRange);
                if (attackFrame) {
                    int dx = (p->x > d->x) - (p->x < d->x);
                    int dy = (p->y > d->y) - (p->y < d->y);
                    if (dx || dy) fire(d->x, d->y, dx, dy, GP.sorrowProjDmg, GP.sorrowSlow);
                    else doll_hit_player(d, GP.sorrowProjDmg, GP.sorrowSlow);  /* 重合：贴身伤害 */
                    d->atkCd = GP.sorrowCd;
                }
            }
            break;

        case DK_FEAR:       /* 惧木偶：高速游走，贴身偷袭 */
            if (can_aggro(d) && GP.fearEvery > 0 && G.frame % GP.fearEvery == 0) {
                if ((rand() % 100) < GP.fearChasePercent) step_toward(d, p->x, p->y, 1);
                else random_step(d);
            }
            if (mdist(d->x, d->y, p->x, p->y) <= 1 && d->atkCd == 0) {
                doll_hit_player(d, GP.fearDmg, 0);
                d->atkCd = GP.fearCd;
            }
            break;

        case DK_FORGET:     /* BOSS 遗忘：召唤 / 弹幕 / 传送 */
            if (can_aggro(d) && GP.forgetEvery > 0 && G.frame % GP.forgetEvery == 0) step_toward(d, p->x, p->y, 1);
            if (mdist(d->x, d->y, p->x, p->y) <= 1 && d->atkCd == 0) {
                doll_hit_player(d, GP.forgetDmg, 0);
                d->atkCd = GP.forgetCd;
            }
            if (can_aggro(d) && GP.forgetPhaseEvery > 0 && G.frame % GP.forgetPhaseEvery == 0) {
                switch (phase) {
                case 0: {  /* 召唤两只空白木偶 */
                    int sx[4] = { d->x+2, d->x-2, d->x, d->x };
                    int sy[4] = { d->y, d->y, d->y+2, d->y-2 };
                    int s, made = 0;
                    for (s = 0; s < 4 && made < GP.forgetSummonCount; s++)
                        if (walkable(sx[s], sy[s])) {
                            spawn_doll(DK_BLANK, sx[s], sy[s], 0);
                            made++;
                        }
                    if (made) push_msg("【遗忘】的袖中掉出两只空白木偶。");
                    break; }
                case 1: {  /* 八向弹幕 */
                    const int DX8[8] = { 1,1,0,-1,-1,-1,0,1 };
                    const int DY8[8] = { 0,1,1,1,0,-1,-1,-1 };
                    int a;
                    for (a = 0; a < 8; a++)
                        fire(d->x, d->y, DX8[a], DY8[a], GP.forgetBurstDmg, 0);
                    push_msg("【遗忘】的情绪像潮水一样散开。");
                    break; }
                case 2: {  /* 传送至玩家附近 + 四向弹 */
                    int tries = GP.forgetTeleTries;
                    while (tries--) {
                        int nx = p->x + (rand() % 9) - 4;
                        int ny = p->y + (rand() % 9) - 4;
                        if (walkable(nx, ny) && mdist(nx, ny, p->x, p->y) >= GP.forgetTeleMinDist) {
                            d->x = nx; d->y = ny; break;
                        }
                    }
                    fire(d->x + 1, d->y, 1, 0, GP.forgetTeleDmg, 0);
                    fire(d->x - 1, d->y, -1, 0, GP.forgetTeleDmg, 0);
                    fire(d->x, d->y + 1, 0, 1, GP.forgetTeleDmg, 0);
                    fire(d->x, d->y - 1, 0, -1, GP.forgetTeleDmg, 0);
                    push_msg("它换了一个地方站着——你还是看不清它的脸。");
                    break; }
                }
                phase = (phase + 1) % 3;
            }
            break;
        }
    }

    /* 结界清剿判定 */
    if (!G.dg.cleared && !G.dg.isBoss) {
        int alive = 0;
        for (i = 0; i < G.dg.dollCount; i++)
            if (G.dg.dolls[i].active) alive++;
        if (alive == 0) {
            G.dg.cleared = 1;
            push_msg("结界松动。出口的裂隙亮了。");
        }
    }
}

/* ================= 主逻辑一帧 ================= */
void Lian_Tick(int key, int keySpecial)
{
    /* 对话打开时，游戏逻辑暂停，只等 Unity 推进对话 */
    if (G.dlg.active) return;

    G.frame++;
    if (G.msgT > 0) G.msgT--;

    switch (G.state) {
    case GS_TITLE:
        if (key || keySpecial) {
            init_game();
            G.state = GS_CITY;
            push_msg("桥上的风很冷。刀在手里，比风更冷。");
        }
        break;

    case GS_CITY:
        city_update(key, keySpecial);
        break;

    case GS_DUNGEON:
        player_update(key, keySpecial);
        if (G.dlg.active) break;             /* 玩家触发了对话：本帧到此为止 */
        if (G.state == GS_DUNGEON) {         /* 回溯/死亡可能改变状态 */
            dolls_update();
            projs_update();
        }
        if (G.bossDead) show_ending();       /* BOSS 被送走 或 殓者力竭 */
        break;

    case GS_ENDING:
        break;

    case GS_QUIT:
        break;
    }
}

/* ================= 导出 API ================= */
void Lian_Init(void)
{
    ensure_params();
    init_game();
}

void Lian_Advance(void)
{
    DialogState* d = &G.dlg;
    if (!d->active) return;
    if (d->i < d->n - 1) {
        d->i++;
        return;
    }
    if (d->choices) return;          /* 有选项：等 Lian_Choose */
    finish_dialog(0);
}

void Lian_Choose(int c)
{
    DialogState* d = &G.dlg;
    if (!d->active || !d->choices) return;
    d->result = c;
    finish_dialog(c);
}

int Lian_FillSnapshot(LianSnapshot* out)
{
    int i;
    ensure_params();
    memset(out, 0, sizeof(LianSnapshot));

    out->state = (int)G.state;
    out->frame = G.frame;
    out->tick_ms = GP.tickMs;

    out->px = G.p.x; out->py = G.p.y; out->pface = G.p.face;
    out->hp = G.p.hp; out->hp_max = G.p.hpMax;
    out->stam = G.p.stam; out->stam_max = G.p.stamMax;
    out->memory = G.p.memory;
    out->mem_max = GP.memMax;
    out->pact = (int)G.p.act; out->pactT = G.p.actT;
    out->pinvT = G.p.invT; out->pslowT = G.p.slowT;
    out->prewinds = G.p.rewinds;
    out->passive_used = G.p.passiveUsed;

    out->dg_idx = G.dg.idx;
    out->dg_is_boss = G.dg.isBoss;
    out->dg_cleared = G.dg.cleared;
    out->dg_clue_taken = G.dg.clueTaken;
    out->dg_doll_count = G.dg.dollCount;
    for (i = 0; i < CITY_DUNGEONS; i++) out->dg_cleared_flags[i] = G.dgCleared[i];
    out->clue_count = G.clueCount;
    out->choice = G.choice;
    out->boss_dead = G.bossDead;
    out->ending = G.ending;

    memcpy(out->grid, G.dg.grid, sizeof(out->grid));
    memcpy(out->city_grid, cityGrid, sizeof(out->city_grid));

    strncpy(out->dg_name, G.dg.name, sizeof(out->dg_name) - 1);
    strncpy(out->msg, G.msg, sizeof(out->msg) - 1);
    out->msgT = G.msgT;

    for (i = 0; i < MAX_DOLLS; i++) {
        Doll* d = &G.dg.dolls[i];
        out->doll_active[i] = d->active;
        out->doll_kind[i] = (int)d->kind;
        out->doll_x[i] = d->x; out->doll_y[i] = d->y;
        out->doll_hp[i] = d->hp; out->doll_hp_max[i] = d->hpMax;
        out->doll_ai[i] = d->ai; out->doll_t[i] = d->t;
        out->doll_atk_cd[i] = d->atkCd; out->doll_sane[i] = d->sane;
    }
    for (i = 0; i < MAX_PROJ; i++) {
        Proj* pr = &G.dg.projs[i];
        out->proj_active[i] = pr->active;
        out->proj_x[i] = pr->x; out->proj_y[i] = pr->y;
        out->proj_dx[i] = pr->dx; out->proj_dy[i] = pr->dy;
        out->proj_dmg[i] = pr->dmg; out->proj_slow[i] = pr->slow;
    }

    out->dlg_active = G.dlg.active;
    out->dlg_n = G.dlg.n;
    out->dlg_i = G.dlg.i;
    out->dlg_choices = G.dlg.choices;
    memcpy(out->dlg_lines, G.dlg.lines, sizeof(out->dlg_lines));

    return (int)sizeof(LianSnapshot);
}

void Lian_Srand(unsigned int seed)
{
    srand(seed);
}

int Lian_TickMs(void)
{
    ensure_params();
    return GP.tickMs;
}

int Lian_SnapshotSize(void)
{
    return (int)sizeof(LianSnapshot);
}

/* ================= 外部关卡导入 ================= */
/* flat 为行优先的 w*h 字符流（UTF-8 无关，仅 ASCII 符号）。尺寸不符则忽略。
   导入只改数据源，不触发重新加载；下一次 Lian_Init / 进入结界时生效。 */
void Lian_LoadCity(const char* flat, int w, int h)
{
    int i, j;
    if (!flat || w != MAP_W || h != MAP_H) return;
    for (i = 0; i < h; i++)
        for (j = 0; j < w; j++)
            cityOverride[i][j] = flat[i * w + j];
    cityOverrideValid = 1;
}

void Lian_LoadDungeon(int idx, const char* flat, int w, int h)
{
    int i, j;
    if (!flat || idx < 0 || idx >= CITY_DUNGEONS) return;
    if (w != AR_W || h != AR_H) return;
    for (i = 0; i < h; i++)
        for (j = 0; j < w; j++)
            dgOverride[idx][i][j] = flat[i * w + j];
    dgOverrideValid[idx] = 1;
}

/* 切到结界场景之后调用：用刚导入的地图重载当前结界（玩家/人偶回到新地图的位置） */
void Lian_ReloadDungeon(void)
{
    if (G.state == GS_DUNGEON) load_dungeon(G.dg.idx);
}

/* 切到某个结界场景后调用：把逻辑层切到该关并重新加载地图（场景里的 Tilemap 已在此前导入） */
void Lian_LoadAndEnter(int idx)
{
    if (idx < 0 || idx >= CITY_DUNGEONS) return;
    G.dg.idx = idx;
    G.state = GS_DUNGEON;
    load_dungeon(idx);
}
