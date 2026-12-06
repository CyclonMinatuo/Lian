/* test_overlap.c —— 验证玩家与木偶重合（同格）时仍能造成伤害 */
#include <stdio.h>
#include <string.h>
#include "lian.h"

static void reset_arena(int kind, int dollX, int dollY, int px, int py)
{
    int i;
    memset(G.dg.grid, '.', sizeof(G.dg.grid));
    for (i = 0; i < AR_H; i++) G.dg.grid[i][AR_W] = '\0';
    G.dg.dollCount = 0;
    memset(G.dg.dolls, 0, sizeof(G.dg.dolls));
    G.dg.cleared = 0;
    G.dg.isBoss = (kind == DK_FORGET);
    spawn_doll(kind, dollX, dollY, 0);
    G.dg.dolls[0].aggro = 1;
    G.p.x = px; G.p.y = py;
    G.p.hp = 100; G.p.hpMax = 100;
    G.p.stam = 100; G.p.stamMax = 100;
    G.p.invT = 0; G.p.slowT = 0; G.p.act = ST_IDLE; G.p.actT = 0;
    G.p.passiveUsed = 1;              /* 关掉被动回溯，避免 hp 回满干扰观测 */
    G.dlg.active = 0;
    G.state = GS_DUNGEON;             /* FORGET 打死玩家会把 state 改成 GS_CITY，必须重置 */
    G.bossDead = 0;
    G.ending = -1;
}

static int run_case(int kind, int dx, int dy, int px, int py, const char* name, int expectMin)
{
    int f, hp0;
    reset_arena(kind, dx, dy, px, py);
    hp0 = G.p.hp;
    for (f = 0; f < 60; f++) Lian_Tick(0, 0);
    printf("[overlap] %-14s doll=(%2d,%2d) player=(%2d,%2d) hp %3d -> %3d  dmg=%3d (expect>=%d)  %s\n",
           name, dx, dy, px, py, hp0, G.p.hp, hp0 - G.p.hp, expectMin,
           (hp0 - G.p.hp) >= expectMin ? "OK" : "FAIL");
    return (hp0 - G.p.hp) >= expectMin;
}

int main(void)
{
    int pass = 1;

    Lian_Srand(20261206);
    Lian_Init();
    G.state = GS_DUNGEON;
    G.dg.idx = 0;

    pass &= run_case(DK_BLANK,  10, 5, 10, 5, "BLANK 重合",   6);
    pass &= run_case(DK_FEAR,   10, 5, 10, 5, "FEAR 重合",    6);
    pass &= run_case(DK_SORROW, 10, 5, 10, 5, "SORROW 重合",  8);
    pass &= run_case(DK_RAGE,   10, 5, 10, 5, "RAGE 重合",   12);
    pass &= run_case(DK_FORGET, 10, 5, 10, 5, "FORGET 重合", 10);

    /* 相邻格（曼哈顿 1）也应正常 */
    pass &= run_case(DK_BLANK,  10, 5, 11, 5, "BLANK 相邻",   6);

    printf("\n[result] %s\n", pass ? "全部通过 OK" : "存在失败 FAIL");
    return pass ? 0 : 1;
}
