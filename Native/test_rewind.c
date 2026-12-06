#include <stdio.h>
#include <string.h>
#include "lian.h"

static void clear_dolls(void)
{
    int i;
    for (i = 0; i < MAX_DOLLS; i++) memset(&G.dg.dolls[i], 0, sizeof(Doll));
    G.dg.dollCount = 0;
}

static int case_one(const char* name, int hp, int mem, int wantHp, int wantMem)
{
    int ok;
    Lian_Init();
    G.state = GS_DUNGEON;
    clear_dolls();
    G.p.hp = hp; G.p.hpMax = 100;
    G.p.memory = mem;
    G.p.stam = 100; G.p.stamMax = 100;
    Lian_Tick('r', 0);
    ok = (G.p.hp == wantHp && G.p.memory == wantMem);
    printf("[%-12s] hp %3d -> %3d (期望 %3d)   mem %2d -> %2d (期望 %2d)   %s\n",
           name, hp, G.p.hp, wantHp, mem, G.p.memory, wantMem, ok ? "OK" : "FAIL");
    return ok;
}

int main(void)
{
    int ok = 1;
    printf("[params] rewindCost=%d rewindHeal=%d rewindCostPassive=%d\n",
           GP.rewindCost, GP.rewindHeal, GP.rewindCostPassive);

    ok &= case_one("hp50_mem20", 50, 20, 90, 15);   /* 50+40=90, 20-5=15 */
    ok &= case_one("hp80_mem20", 80, 20, 100, 15);  /* 80+40=120 截到 100 */
    ok &= case_one("hp10_mem10", 10, 10, 50, 5);    /* 10+40=50, 10-5=5 */
    ok &= case_one("mem3_blocked", 50, 3, 50, 3);   /* 记忆不足，不动 */

    printf("\n[result] %s\n", ok ? "OK" : "FAIL");
    return ok ? 0 : 1;
}
