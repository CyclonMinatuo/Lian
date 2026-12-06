/* test_exit.c —— 验证站在出口格上/旁边按 E 都能正确交互 */
#include <stdio.h>
#include <string.h>
#include "lian.h"

static void setup(int cleared, int px, int py)
{
    int i;
    memset(G.dg.grid, '.', sizeof(G.dg.grid));
    for (i = 0; i < AR_H; i++) G.dg.grid[i][AR_W] = '\0';
    G.dg.dollCount = 0;
    memset(G.dg.dolls, 0, sizeof(G.dg.dolls));
    G.dg.cleared = cleared;
    G.dg.isBoss = 0;
    G.dg.idx = 0;
    G.dgCleared[0] = 0;
    G.dg.grid[8][20] = 'E';          /* 出口固定在 (20,8) */

    G.p.x = px; G.p.y = py;
    G.p.hp = 100; G.p.hpMax = 100;
    G.p.stam = 100; G.p.stamMax = 100;
    G.p.act = ST_IDLE; G.p.actT = 0;
    G.p.invT = 0; G.p.slowT = 0;
    G.state = GS_DUNGEON;
    G.dlg.active = 0;
    G.msg[0] = '\0';
    G.msgT = 0;
}

int main(void)
{
    int ok = 1;

    Lian_Init();
    G.state = GS_CITY;

    /* 1) 未清剿 · 站在出口格上按 E -> 应提示封锁、留在结界 */
    setup(0, 20, 8);
    player_update('e', 0);
    printf("[exit/未清剿-站格上] state=%d cleared=%d msg=\"%s\"\n", G.state, G.dg.cleared, G.msg);
    if (!(G.state == GS_DUNGEON && strstr(G.msg, "封着") != NULL)) ok = 0;

    /* 2) 已清剿 · 站在出口格上按 E -> 应回城 */
    setup(1, 20, 8);
    player_update('e', 0);
    printf("[exit/已清剿-站格上] state=%d dgCleared[0]=%d msg=\"%s\"\n", G.state, G.dgCleared[0], G.msg);
    if (!(G.state == GS_CITY && G.dgCleared[0] == 1)) ok = 0;

    /* 3) 已清剿 · 站在出口左侧一格按 E -> 也应回城 */
    setup(1, 19, 8);
    player_update('e', 0);
    printf("[exit/已清剿-相邻 ] state=%d dgCleared[0]=%d\n", G.state, G.dgCleared[0]);
    if (!(G.state == GS_CITY && G.dgCleared[0] == 1)) ok = 0;

    /* 4) 未清剿 · 站在出口左侧一格按 E -> 提示封锁 */
    setup(0, 19, 8);
    player_update('e', 0);
    printf("[exit/未清剿-相邻 ] state=%d msg=\"%s\"\n", G.state, G.msg);
    if (!(G.state == GS_DUNGEON && strstr(G.msg, "封着") != NULL)) ok = 0;

    printf("\n[result] %s\n", ok ? "全部通过 OK" : "存在失败 FAIL");
    return ok ? 0 : 1;
}
