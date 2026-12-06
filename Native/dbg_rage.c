#include "lian.h"
#include <stdio.h>
#include <stdlib.h>
int main(void){
    LianParams p; int i,f,px,py; Doll* d;
    Lian_Init(); Lian_DefaultParams(&p);
    p.aggroRange=1; p.rageRange=6; p.rageEvery=7; p.rageDashSteps=4; p.rageDashCd=12; p.rageMeleeCd=10;
    Lian_SetParams(&p);
    G.state=GS_DUNGEON; load_dungeon(0);
    for(i=0;i<MAX_DOLLS;i++) if(G.dg.dolls[i].active&&G.dg.dolls[i].kind==DK_RAGE) break;
    d=&G.dg.dolls[i];
    d->x=20; d->y=8; d->aggro=0; d->t=0; d->atkCd=0; d->hp=d->hpMax=40;
    G.p.hp=G.p.hpMax=500;
    G.p.x=21; G.p.y=8;
    for(f=0;f<5;f++){ G.p.x=21;G.p.y=8; Lian_Tick(0,0); }
    printf("lock aggro=%d\n", d->aggro);
    for(f=0;f<60;f++){
        px=d->x+5; py=d->y;
        G.p.x=px; G.p.y=py;
        Lian_Tick(0,0);
        printf("f=%2d doll=(%2d,%2d) t=%d cd=%2d player=(%2d,%2d) dist=%d\n",
               f, d->x, d->y, d->t, d->atkCd, px, py,
               abs(d->x-px)+abs(d->y-py));
    }
    return 0;
}
