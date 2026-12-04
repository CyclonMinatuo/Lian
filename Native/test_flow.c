#include <stdio.h>
#include <string.h>
#include "lian.h"

static void finish_dialog(void) { int g = 0; while (G.dlg.active && g++ < 30) Lian_Advance(); }

static void stand_near_city(char c, int dx, int dy)
{
    int i, j;
    for (i = 0; i < MAP_H; i++)
        for (j = 0; j < MAP_W; j++)
            if (cityGrid[i][j] == c) { G.p.x = j + dx; G.p.y = i + dy; return; }
}

static void stand_near_dg(char c, int dx, int dy)
{
    int i, j;
    for (i = 0; i < AR_H; i++)
        for (j = 0; j < AR_W; j++)
            if (G.dg.grid[i][j] == c) { G.p.x = j + dx; G.p.y = i + dy; return; }
}

int main(void)
{
    int k;
    Lian_Init();
    Lian_Srand(1);
    Lian_Tick(1, 0); Lian_Advance();
    printf("state=%d pos=(%d,%d)\n", G.state, G.p.x, G.p.y);

    for (k = 0; k < 3; k++) {
        char gate = (char)('1' + k);
        stand_near_city(gate, 0, -1);
        printf("-- dungeon %d: stand (%d,%d)\n", k + 1, G.p.x, G.p.y);
        Lian_Tick('e', 0); Lian_Advance();
        printf("   dlg=%d\n", G.dlg.active);
        finish_dialog();
        printf("   state=%d dgidx=%d\n", G.state, G.dg.idx);
        if (G.state != GS_DUNGEON) { printf("FAIL: 进不了结界%d\n", k + 1); return 1; }

        /* 清场 */
        { int i; for (i = 0; i < G.dg.dollCount; i++) { G.dg.dolls[i].active = 0; G.dg.dolls[i].hp = 0; } }
        Lian_Tick(0, 0); Lian_Advance();
        printf("   cleared=%d\n", G.dg.cleared);

        stand_near_dg('E', -1, 0);
        printf("   at E (%d,%d)\n", G.p.x, G.p.y);
        Lian_Tick('e', 0); Lian_Advance();
        printf("   back state=%d pos=(%d,%d) flags=%d%d%d\n", G.state, G.p.x, G.p.y,
               G.dgCleared[0], G.dgCleared[1], G.dgCleared[2]);
        if (G.state != GS_CITY) { printf("FAIL: 回不了城 %d\n", k + 1); return 1; }
    }

    /* 体力超上限检查 */
    {
        int i;
        G.p.stam = G.p.stamMax - 1;
        for (i = 0; i < 5; i++) { G.p.act = ST_IDLE; Lian_Tick(0, 0); }
        printf("stam after regen=%d (max=%d)\n", G.p.stam, G.p.stamMax);
        if (G.p.stam > G.p.stamMax) { printf("FAIL: 体力超上限\n"); return 1; }
    }

    printf("ALL OK\n");
    return 0;
}
