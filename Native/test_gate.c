#include <stdio.h>
#include "lian.h"
static void finish(void){int g=0;while(G.dlg.active&&g++<30)Lian_Advance();}
static void stand_on_city(char c){int i,j;for(i=0;i<MAP_H;i++)for(j=0;j<MAP_W;j++)if(cityGrid[i][j]==c){G.p.x=j;G.p.y=i;return;}}
int main(void)
{
    int k;
    Lian_Init(); Lian_Srand(1);
    Lian_Tick(1,0); Lian_Advance();
    for (k = 0; k < 3; k++) {
        char g = (char)('1'+k);
        stand_on_city(g);                 /* 站在点位格子上 */
        printf("d%d stand (%d,%d) self=%c\n", k+1, G.p.x, G.p.y, cityGrid[G.p.y][G.p.x]);
        Lian_Tick('e',0); Lian_Advance();
        printf("   dlg=%d msgT=%d\n", G.dlg.active, G.msgT);
        finish();
        printf("   state=%d dgidx=%d\n", G.state, G.dg.idx);
        if (G.state == GS_DUNGEON) {
            int i; for (i=0;i<G.dg.dollCount;i++){G.dg.dolls[i].active=0;G.dg.dolls[i].hp=0;}
            Lian_Tick(0,0); Lian_Advance();
            stand_on_city(g);  /* 回城后仍是城市场景，直接找 E 不行 */
            { int a,b; for(a=0;a<AR_H;a++)for(b=0;b<AR_W;b++) if(G.dg.grid[a][b]=='E'){G.p.x=b-1;G.p.y=a;} }
            Lian_Tick('e',0); Lian_Advance();
            printf("   back state=%d pos=(%d,%d) flags=%d%d%d\n", G.state, G.p.x, G.p.y, G.dgCleared[0],G.dgCleared[1],G.dgCleared[2]);
        }
    }
    printf("DONE\n");
    return 0;
}
