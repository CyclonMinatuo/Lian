#include <stdio.h>
#include <string.h>
#include "lian.h"

/* 验证：Dungeon3 无 BOSS 时 isBoss=0 且清完能开出口；Dungeon6 有 BOSS 时 isBoss=1 */
int main(void)
{
    Lian_Init();
    while (G.dlg.active) Lian_Advance();
    Lian_Tick(1, 0);              /* 标题 -> 城市 */

    /* 直接进 Dungeon3 */
    Lian_LoadAndEnter(2);
    while (G.dlg.active) Lian_Advance();
    printf("[d3] isBoss=%d dollCount=%d\n", G.dg.isBoss, G.dg.dollCount);
    if (G.dg.isBoss != 0) { printf("FAIL: Dungeon3 不该是 BOSS 关\n"); return 1; }

    /* 杀光所有木偶 */
    {
        int i;
        for (i = 0; i < G.dg.dollCount; i++) {
            G.dg.dolls[i].active = 0;
            G.dg.dolls[i].hp = 0;
        }
        Lian_Tick(0, 0);
        printf("[d3] cleared=%d\n", G.dg.cleared);
        if (!G.dg.cleared) { printf("FAIL: 清完人偶出口没开\n"); return 1; }
    }

    /* 进 Dungeon6 验证 isBoss=1 */
    Lian_LoadAndEnter(5);
    while (G.dlg.active) Lian_Advance();
    printf("[d6] isBoss=%d dollCount=%d\n", G.dg.isBoss, G.dg.dollCount);
    if (G.dg.isBoss != 1) { printf("FAIL: Dungeon6 应该是 BOSS 关\n"); return 1; }

    printf("OK\n");
    return 0;
}
