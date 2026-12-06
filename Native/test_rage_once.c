/* test_rage_once.c —— 验证：怒木偶每场只冲一次、冲刺伤害 30 */
#include <stdio.h>
#include <string.h>
#include "lian.h"

int main(void)
{
    int i, f, dashedSeen = 0, windupAfterDash = 0, hpBefore;

    Lian_Srand(12345);
    Lian_Init();

    G.dg.idx = 1;
    G.state = GS_DUNGEON;
    load_dungeon(1);

    /* 清空迷宫，铺满开放地面，手动放一只怒木偶 —— D2 本身没有 'r' */
    memset(G.dg.grid, '.', sizeof(G.dg.grid));
    for (i = 0; i < AR_H; i++) G.dg.grid[i][AR_W] = '\0';
    G.dg.dollCount = 0;
    memset(G.dg.dolls, 0, sizeof(G.dg.dolls));
    G.dg.cleared = 0;
    G.dg.isBoss = 0;
    spawn_doll(DK_RAGE, 30, 5, 0);
    printf("[setup] state=%d dollCount=%d\n", G.state, G.dg.dollCount);

    /* 找出怒木偶并强制锁定（模拟已经发现玩家） */
    for (i = 0; i < G.dg.dollCount; i++) {
        Doll* d = &G.dg.dolls[i];
        if (d->active && d->kind == DK_RAGE) {
            d->aggro = 1;
            printf("[setup] rage doll %d at (%d,%d) aggro=1\n", i, d->x, d->y);
        }
    }

    /* 玩家站到怒木偶左边 6 格（rageRange 内，触发冲刺） */
    G.p.x = 26; G.p.y = 5;
    G.p.hp = 100;
    G.p.stam = 100;
    G.p.invT = 0;
    hpBefore = G.p.hp;

    for (f = 0; f < 300; f++) {
        Lian_Tick(0, 0);
        for (i = 0; i < G.dg.dollCount; i++) {
            Doll* d = &G.dg.dolls[i];
            if (!d->active || d->kind != DK_RAGE) continue;
            if (d->dashed) dashedSeen = 1;
            if (dashedSeen && d->t > 0) windupAfterDash = 1;
            if (f < 30 || (f % 30 == 0))
                printf("f=%3d pos=(%2d,%2d) t=%d cd=%2d dashed=%d php=%3d dist=%d\n",
                       f, d->x, d->y, d->t, d->atkCd, d->dashed, G.p.hp,
                       abs(d->x - G.p.x) + abs(d->y - G.p.y));
        }
    }

    printf("\n[result] dashed=%d windupAfterDash=%d hp %d -> %d (dmg=%d)  => %s\n",
           dashedSeen, windupAfterDash, hpBefore, G.p.hp, hpBefore - G.p.hp,
           (dashedSeen && !windupAfterDash && (hpBefore - G.p.hp) >= 30) ? "OK" : "FAIL");
    return 0;
}
