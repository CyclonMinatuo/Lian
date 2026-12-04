#include <stdio.h>
#include "lian.h"
static void finish(void){int g=0;while(G.dlg.active&&g++<30)Lian_Advance();}
static void stand_on(char c){int i,j;for(i=0;i<MAP_H;i++)for(j=0;j<MAP_W;j++)if(cityGrid[i][j]==c){G.p.x=j;G.p.y=i;return;}}
int main(void)
{
    int i;
    Lian_Init(); Lian_Tick(1,0); Lian_Advance();
    stand_on('1'); Lian_Tick('e',0); Lian_Advance(); finish();
    printf("state=%d dgidx=%d players=?\n", G.state, G.dg.idx);
    if (G.state != GS_DUNGEON) { printf("FAIL 没进结界\n"); return 1; }
    for (i=0;i<G.dg.dollCount;i++){G.dg.dolls[i].active=0;G.dg.dolls[i].hp=0;}

    G.p.stam = G.p.stamMax - 1;
    for (i = 0; i < 5; i++) { Lian_Tick(0,0); if (G.p.stam > G.p.stamMax) { printf("FAIL over: %d/%d\n", G.p.stam, G.p.stamMax); return 1; } }
    printf("after5 stam=%d/%d\n", G.p.stam, G.p.stamMax);
    for (i = 0; i < 40; i++) Lian_Tick(0,0);
    printf("after45 stam=%d/%d\n", G.p.stam, G.p.stamMax);
    if (G.p.stam != G.p.stamMax) { printf("FAIL not full\n"); return 1; }
    printf("OK\n");
    return 0;
}
