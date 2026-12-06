#include <stdio.h>
#include <string.h>
#include <stdlib.h>
#include "lian.h"

static int count_proj(void)
{
    int i, n = 0;
    for (i = 0; i < MAX_PROJ; i++) if (G.dg.projs[i].active) n++;
    return n;
}

static void clear_all_dolls(void)
{
    int i;
    for (i = 0; i < MAX_DOLLS; i++) memset(&G.dg.dolls[i], 0, sizeof(Doll));
    G.dg.dollCount = 0;
}

/* 打 n 帧，返回这 n 帧里新出现的弹幕总数 */
static int run(int n)
{
    int f, i, before, after, shots = 0;
    for (f = 0; f < n; f++) {
        before = count_proj();
        G.frame++;
        dolls_update();
        after = count_proj();
        if (after > before) shots += (after - before);
        (void)i;
    }
    return shots;
}

int main(void)
{
    int shots, x0, y0, ok = 1;

    Lian_Init();

    /* 建一块全平地，只放一只哀木偶 */
    memset(&G.dg, 0, sizeof(G.dg));
    {
        int r, c;
        for (r = 0; r < AR_H; r++)
            for (c = 0; c < AR_W; c++) G.dg.grid[r][c] = '.';
    }
    G.state = GS_DUNGEON;
    G.dg.idx = 0;
    clear_all_dolls();
    spawn_doll(DK_SORROW, 20, 10, 0);
    x0 = G.dg.dolls[0].x;
    y0 = G.dg.dolls[0].y;
    printf("[setup] sorrow at (%d,%d) range=%d every=%d moveEvery=%d\n",
           x0, y0, GP.sorrowRange, GP.sorrowEvery, GP.sorrowMoveEvery);

    /* 1) 玩家贴到 1 格：锁定 + 应该开火 */
    G.p.x = 20; G.p.y = 9;
    G.p.hp = 100;
    shots = run(120);
    printf("[in-range 1] 120帧 弹幕=%d\n", shots);
    if (shots <= 0) { printf("  !! 射程内不开火\n"); ok = 0; }

    /* 2) 拉开到 9 格：超出 sorrowRange(5)，不该开火 */
    {
        int i;
        for (i = 0; i < MAX_PROJ; i++) G.dg.projs[i].active = 0;
    }
    G.p.x = 20; G.p.y = 1;
    shots = run(120);
    printf("[out-range 9] 120帧 弹幕=%d\n", shots);
    if (shots != 0) { printf("  !! 射程外仍然开火\n"); ok = 0; }

    /* 3) 全程坐标不变（炮台） */
    printf("[pos] (%d,%d) -> (%d,%d)\n", x0, y0, G.dg.dolls[0].x, G.dg.dolls[0].y);
    if (G.dg.dolls[0].x != x0 || G.dg.dolls[0].y != y0) { printf("  !! 炮台移动了\n"); ok = 0; }

    printf("\n[result] %s\n", ok ? "OK" : "FAIL");
    return ok ? 0 : 1;
}
