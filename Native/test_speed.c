#include "lian.h"
#include <stdio.h>
int main(void){
    LianParams pr; Lian_DefaultParams(&pr);
    printf("[default] moveEvery=%d moveSteps=%d sizeof=%d\n", pr.moveEvery, pr.moveSteps, Lian_ParamsSize());
    Lian_Srand(1); Lian_Init();
    Lian_Tick('j',0); /* title -> city */
    int x0 = G.p.x;
    int f;
    /* 原速：每帧一格，5 帧走 5 格 */
    for (f=0; f<5; f++) Lian_Tick('d',0);
    printf("[speed1] dx=%d (expect 5)\n", G.p.x - x0);

    /* moveEvery=3：5 帧应只走约 2 格 */
    Lian_GetParams(&pr); pr.moveEvery=3; pr.moveSteps=1; Lian_SetParams(&pr);
    Lian_Init(); Lian_Tick('j',0);
    x0 = G.p.x;
    for (f=0; f<6; f++) Lian_Tick('d',0);
    printf("[moveEvery=3] dx=%d (expect ~2)\n", G.p.x - x0);

    /* moveSteps=3：1 帧走 3 格 */
    Lian_GetParams(&pr); pr.moveEvery=1; pr.moveSteps=3; Lian_SetParams(&pr);
    Lian_Init(); Lian_Tick('j',0);
    x0 = G.p.x;
    Lian_Tick('d',0);
    printf("[moveSteps=3] dx=%d (expect 3)\n", G.p.x - x0);

    /* 0 兜底 */
    Lian_GetParams(&pr); pr.moveEvery=0; pr.moveSteps=0; Lian_SetParams(&pr);
    printf("[fallback] moveEvery=%d moveSteps=%d\n", GP.moveEvery, GP.moveSteps);
    return 0;
}
