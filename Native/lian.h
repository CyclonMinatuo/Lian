/* ============================================================
 *  《殓》Native 逻辑层 —— 头文件
 *  纯 C99，无 Windows / 控制台依赖，编译为 lian64.dll 供 Unity 调用。
 *  渲染、输入、UI 全部由 Unity C# 侧负责；本层只维护游戏状态与规则。
 * ============================================================ */
#ifndef LIAN_H
#define LIAN_H

#include <stdlib.h>
#include <string.h>

#ifdef __cplusplus
extern "C" {
#endif

/* ---------------- 常量 ---------------- */
#define TICK_MS        45          /* 每帧毫秒数，约 22 fps 逻辑帧 */
#define MAP_W          46          /* 表世界宽 */
#define MAP_H          22          /* 表世界高 */
#define AR_W           40          /* 结界(里世界)宽 */
#define AR_H           16          /* 结界高 */
#define MAX_DOLLS      10
#define MAX_PROJ       32
#define CITY_DUNGEONS  6           /* 结界数量 */

/* 玩家属性 */
#define HP_MAX     100
#define STAM_MAX   100
#define MEM_MAX    100
#define LIGHT_DMG  12
#define HEAVY_DMG  26
#define DODGE_COST 20
#define LIGHT_COST 10
#define HEAVY_COST 25
#define PARRY_COST 15
#define REWIND_COST 20             /* 主动回溯记忆代价 */
#define REWIND_COST_PASSIVE 35    /* 被动回溯记忆代价 */

/* 对话缓冲 */
#define DIALOG_MAX_LINES 14
#define DIALOG_LINE_LEN  256

/* ---------------- 枚举 ---------------- */
typedef enum { GS_TITLE, GS_CITY, GS_DUNGEON, GS_ENDING, GS_QUIT } GameState;
typedef enum { ST_IDLE, ST_LIGHT, ST_HEAVY, ST_DODGE, ST_PARRY, ST_STAGGER } ActState;
typedef enum { DK_BLANK, DK_RAGE, DK_SORROW, DK_FEAR, DK_FORGET } DollKind;

/* 对话结束后的续行动作 */
typedef enum {
    CONT_NONE = 0,
    CONT_CLUE_MSG,       /* give_clue：补一条「记忆碎片 +8」提示 */
    CONT_SANE_AFTER,     /* npc_sane：按选择结算并移除理智人偶 */
    CONT_ENTER_DUNGEON,  /* city_interact：进入结界 */
    CONT_ENDING_FINISH   /* 结局读完：回到标题 */
} ContinuePoint;

/* ---------------- 导出 API（Unity P/Invoke） ---------------- */
#if defined(_WIN32) || defined(__CYGWIN__)
#  define LIAN_API __declspec(dllexport)
#elif defined(__GNUC__)
#  define LIAN_API __attribute__((visibility("default")))
#else
#  define LIAN_API
#endif

/* ---------------- 可调参数（全部运行时可改，默认值 = 原版常量） ---------------- */
typedef struct {
    int tickMs;                 /* 逻辑帧毫秒，原 45 */

    /* 玩家上限 */
    int hpMax, stamMax, memMax;

    /* 伤害 */
    int lightDmg, heavyDmg;

    /* 体力消耗 */
    int lightCost, heavyCost, dodgeCost, parryCost;

    /* 回溯 */
    int rewindCost, rewindCostPassive;   /* 记忆代价 5 / 35 */
    int rewindHeal;                      /* 主动回溯回血量（不超上限） */
    int rewindInv, passiveInv;           /* 无敌帧 10 / 12 */

    /* 体力回复（空闲每帧） */
    int stamRegen;

    /* 玩家移动速度：每 moveEvery 帧移动一次、每次 moveSteps 格（默认 1/1 = 原版速度）
       moveEvery 2 = 半速；moveSteps 2 = 每帧两格（更快） */
    int moveEvery, moveSteps;

    /* 巡逻：还没发现玩家时，每 patrolEvery 帧随机走一格（BOSS 与尚存理智者不巡逻；0 = 关闭） */
    int patrolEvery;

    /* 动作时长与命中帧 */
    int lightFrames, lightHitFrame;      /* 3 / 2 */
    int heavyFrames, heavyHitFrame;      /* 8 / 4 */
    int parryFrames;                     /* 6 */
    int dodgeFrames, dodgeStepEvery, dodgeInv; /* 6 / 3 / 6 */

    /* 硬直帧 */
    int staggerLight, staggerHeavy, parryStagger; /* 5 / 10 / 8 */

    /* 人偶血量：BLANK / RAGE / SORROW / FEAR / FORGET */
    int dollHp0, dollHp1, dollHp2, dollHp3, dollHp4;

    /* 索敌范围（切比雪夫距离）：1 = 以自己为中心的 3x3；0 = 不限制 */
    int aggroRange;

    /* 空白木偶 */
    int blankEvery, blankDmg, blankCd;   /* 5 / 6 / 10 */

    /* 怒木偶 */
    int rageRange, rageWindup, rageDashSteps, rageDashDmg, rageDashCd; /* 6/3/4/16/12 */
    int rageEvery, rageMeleeDmg, rageMeleeCd;                          /* 7/12/10 */

    /* 哀木偶 */
    int sorrowRange, sorrowEvery, sorrowProjDmg, sorrowSlow, sorrowCd; /* 5/10/8/8/9 */
    int sorrowMoveEvery;                                               /* 7：后退间隔（7 帧 1 格） */

    /* 惧木偶 */
    int fearEvery, fearChasePercent, fearDmg, fearCd; /* 3 / 66(≈2/3) / 6 / 9 */

    /* 遗忘 BOSS */
    int forgetEvery, forgetDmg, forgetCd;      /* 10 / 10 / 10 */
    int forgetPhaseEvery;                      /* 14 */
    int forgetSummonCount;                     /* 2 */
    int forgetBurstDmg;                        /* 八向弹 10 */
    int forgetTeleDmg;                         /* 四向弹 10 */
    int forgetTeleMinDist;                     /* 传送后离玩家至少 3 */
    int forgetTeleTries;                       /* 传送尝试 10 */

    /* 弹幕 */
    int projStepEvery, projLife;               /* 3 / 36 */

    /* 减速：每 N 帧才允许移动一次（原 G.frame % 2） */
    int slowSkipMod;

    /* 记忆侵蚀：文本替换概率（百分比，0~100） */
    int corruptThHigh, corruptThMid, corruptThLow;   /* 70 / 50 / 30 */
    int corruptPHigh, corruptPMid, corruptPLow, corruptPvlow; /* 0 / 18 / 38 / 60 */
    int corruptAsciiPercent;                          /* ASCII 额外系数 60 */

    /* 结局阈值（BOSS 战记忆留存） */
    int endingMemHigh, endingMemMid;           /* 60 / 40 */

    /* 线索与理智人偶 */
    int clueMemory;                            /* 拾取碎片 +8 */
    int saneMemoryGain;                        /* 放过理智人偶 +15 */
    int npcFullMemory;                         /* NPC 完整对话的记忆阈值 70 */
    int msgT;                                  /* 消息停留帧数 150 */
} LianParams;

extern LianParams GP;

LIAN_API void Lian_DefaultParams(LianParams* out);
LIAN_API void Lian_SetParams(const LianParams* in);
LIAN_API void Lian_GetParams(LianParams* out);
LIAN_API int  Lian_ParamsSize(void);   /* sizeof(LianParams)，供 C# 校验布局 */

/* ---------------- 结构体 ---------------- */
typedef struct {
    int x, y, face;        /* face: 0右 1下 2左 3上 */
    int hp, hpMax;
    int stam, stamMax;
    int memory;
    ActState act;
    int actT;              /* 当前动作剩余帧 */
    int ddx, ddy;          /* 闪避方向 */
    int invT;              /* 无敌帧 */
    int slowT;             /* 哀木偶减速帧 */
    int passiveUsed;       /* 本结界被动回溯是否已用 */
    int rewinds;           /* 总回溯次数 */
} Player;

typedef struct {
    int active;
    DollKind kind;
    int x, y;
    int hp, hpMax;
    int ai;                /* ai 状态: 0 游走 99 被弹反硬直 */
    int t;                 /* 通用计时器 */
    int atkCd;             /* 攻击冷却帧 */
    int sane;              /* 1 = 尚存理智(抉择点) */
    int aggro;             /* 0=未发现玩家，1=已锁定（进入 3x3 后永久） */
    int dashed;            /* 1 = 已经冲过一次（每场战斗只冲一次） */
} Doll;

typedef struct { int active, x, y, dx, dy, dmg, slow, life; } Proj;

typedef struct {
    char grid[AR_H][AR_W + 1];
    Doll dolls[MAX_DOLLS];
    int dollCount;
    Proj projs[MAX_PROJ];
    int clueTaken;
    int cleared;
    int isBoss;
    int idx;
    char name[32];
} Dungeon;

/* 非阻塞对话框：Unity 每帧读状态，按键推进 */
typedef struct {
    int active;
    int n;                 /* 总行数 */
    int i;                 /* 当前行 */
    int choices;           /* 0 无选项；非 0 有 1/2 选项 */
    int result;            /* 玩家选择结果 */
    ContinuePoint cont;    /* 读完后要执行的动作 */
    int pendingIdx;        /* CONT_ENTER_DUNGEON 用 */
    char lines[DIALOG_MAX_LINES][DIALOG_LINE_LEN];
} DialogState;

typedef struct {
    GameState state;
    Player  p;
    Dungeon dg;
    int dgCleared[CITY_DUNGEONS];
    int clueCount;         /* 收集的日志碎片 */
    int choice;            /* 0未遇 1直接入殓 2寻找别的解法 */
    int bossDead;
    int ending;            /* 0力竭 1真结局 2半忘 3轮回 */
    char msg[128];
    int msgT;
    int frame;
    DialogState dlg;
} Game;

/* ---------------- 全局 ---------------- */
extern Game G;

/* 表世界地图 */
extern char cityGrid[MAP_H][MAP_W + 1];

/* 面朝方向增量表 */
extern const int FDX[4];
extern const int FDY[4];

/* ---------------- 内部接口 ---------------- */
void init_game(void);
void push_msg(const char* s);
void begin_dialog(const char* const* lines, int n, int choices,
                  ContinuePoint cont, int pendingIdx);
void give_clue(int memBonus, const char* text);

void player_update(int key, int keySpecial);
void dolls_update(void);
void projs_update(void);
void spawn_doll(DollKind k, int x, int y, int sane);

int  load_dungeon(int idx);
void corrupt_text(const char* src, char* dst, int dstSize);
int  tile_walkable(int x, int y);
const char* dungeon_clue_text(int idx);

void lian_sane_choice(void);
void lian_clue_found(void);

/* ---------------- 导出 API（Unity P/Invoke） ---------------- */

/* 每帧快照：纯 POD，字段顺序与 C# LianSnapshot 完全一致 */
typedef struct {
    int state;
    int frame;
    int tick_ms;

    /* player */
    int px, py, pface;
    int hp, hp_max, stam, stam_max, memory;
    int mem_max;
    int pact, pactT, pinvT, pslowT, prewinds;
    int passive_used;

    /* dungeon meta */
    int dg_idx, dg_is_boss, dg_cleared, dg_clue_taken, dg_doll_count;
    int dg_cleared_flags[CITY_DUNGEONS];
    int clue_count, choice, boss_dead, ending;

    /* grids */
    char grid[AR_H][AR_W + 1];          /* 640 + 16 */
    char city_grid[MAP_H][MAP_W + 1];   /* 1012 + 22 */

    char dg_name[32];
    char msg[128];
    int msgT;

    /* dolls（展开数组，方便 C# 直接 marshaling） */
    int doll_active[MAX_DOLLS];
    int doll_kind[MAX_DOLLS];
    int doll_x[MAX_DOLLS], doll_y[MAX_DOLLS];
    int doll_hp[MAX_DOLLS], doll_hp_max[MAX_DOLLS];
    int doll_ai[MAX_DOLLS], doll_t[MAX_DOLLS];
    int doll_atk_cd[MAX_DOLLS], doll_sane[MAX_DOLLS];

    /* projectiles */
    int proj_active[MAX_PROJ];
    int proj_x[MAX_PROJ], proj_y[MAX_PROJ];
    int proj_dx[MAX_PROJ], proj_dy[MAX_PROJ];
    int proj_dmg[MAX_PROJ], proj_slow[MAX_PROJ];

    /* dialog */
    int dlg_active, dlg_n, dlg_i, dlg_choices;
    char dlg_lines[DIALOG_MAX_LINES][DIALOG_LINE_LEN];
} LianSnapshot;

LIAN_API void Lian_Init(void);
LIAN_API void Lian_Tick(int key, int keySpecial);
LIAN_API void Lian_Advance(void);          /* 无选项对话：下一行 / 结束 */
LIAN_API void Lian_Choose(int c);          /* 有选项对话：提交 1 或 2 */
LIAN_API int  Lian_FillSnapshot(LianSnapshot* out); /* 返回 sizeof */
LIAN_API void Lian_Srand(unsigned int seed);
LIAN_API int  Lian_TickMs(void);
LIAN_API int  Lian_SnapshotSize(void);      /* 返回 sizeof(LianSnapshot)，供 C# 校验布局 */

/* 外部关卡导入：Unity 侧从 Tilemap 读取后覆盖内置地图数据。
   flat 为行优先字符流（w*h 字节，ASCII 符号），尺寸不符则忽略。 */
LIAN_API void Lian_LoadCity(const char* flat, int w, int h);
LIAN_API void Lian_LoadDungeon(int idx, const char* flat, int w, int h);
/* 切场景后调用：按当前 dg.idx 重新 load_dungeon，让新导入的地图数据生效 */
LIAN_API void Lian_ReloadDungeon(void);
LIAN_API void Lian_LoadAndEnter(int idx);

#ifdef __cplusplus
}
#endif

#endif /* LIAN_H */
