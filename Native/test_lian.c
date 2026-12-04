/* 《殓》Native 逻辑层自检（纯控制台，验证转写后行为与原版一致的基本面） */
#include <stdio.h>
#include <string.h>
#include "lian.h"

static LianSnapshot S;

static int alive_dolls(void)
{
    int n = 0, i;
    for (i = 0; i < MAX_DOLLS; i++) if (S.doll_active[i]) n++;
    return n;
}

static void dump(const char* tag)
{
    Lian_FillSnapshot(&S);
    printf("%-26s state=%d frame=%4d pos=(%2d,%2d) hp=%3d/%3d stam=%3d mem=%3d dg=%d dolls=%d alive=%d msgLen=%d\n",
           tag, S.state, S.frame, S.px, S.py, S.hp, S.hp_max, S.stam, S.memory,
           S.dg_idx, S.dg_doll_count, alive_dolls(), (int)strlen(S.msg));
}

int main(void)
{
    int i, y;
    printf("snapshot sizeof = %d\n", Lian_SnapshotSize());
    printf("TICK_MS = %d\n", Lian_TickMs());

    Lian_Init();
    dump("init (title)");

    /* 标题画面：任意键进入表世界 */
    Lian_Tick('j', 0);
    dump("press J -> city");

    /* 打印表世界地图，确认 'P' 出生点 / 1 2 3 点位存在 */
    Lian_FillSnapshot(&S);
    printf("---- city grid (%dx%d) ----\n", MAP_W, MAP_H);
    for (y = 0; y < MAP_H; y++) {
        printf("%s\n", S.city_grid[y]);
    }
    printf("---- legend: P=player 1/2/3=gates T=npc #=wall =bridge .street ----\n");

    /* 空跑 60 帧：确认没有崩溃、帧数推进 */
    for (i = 0; i < 60; i++) Lian_Tick(0, 0);
    dump("after 60 idle ticks");

    /* 找一个可走方向连按 20 次，确认玩家能移动 */
    {
        int sx = S.px, sy = S.py;
        for (i = 0; i < 20; i++) { Lian_Tick(0, 77); } /* 右 */
        dump("hold right x20");
        printf("moved dx=%d dy=%d\n", S.px - sx, S.py - sy);
    }

    /* 回溯：memory 不足时不应生效 */
    Lian_Tick('r', 0);
    dump("press R (rewind)");

    return 0;
}
