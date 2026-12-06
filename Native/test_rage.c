#include "lian.h"
#include <stdio.h>
#include <stdlib.h>

/* 用户报告「怒木偶的冲刺仅触发一次」。
   场景：木偶先锁定玩家（玩家贴近），之后玩家退到 5 格外站桩，
   统计 400 帧内发生几次冲刺（一帧位移 >= 2 格）。 */
int main(void)
{
    LianParams p;
    int i, f, dashes = 0, moves = 0, hits = 0;
    Doll* d;
    int px, py, prevX, prevY;

    Lian_Init();
    Lian_DefaultParams(&p);
    p.aggroRange = 1;
    p.rageRange = 6;
    p.rageEvery = 7;
    p.rageDashSteps = 4;
    p.rageDashCd = 12;
    p.rageMeleeCd = 10;
    Lian_SetParams(&p);

    G.state = GS_DUNGEON;
    load_dungeon(0);
    for (i = 0; i < MAX_DOLLS; i++)
        if (G.dg.dolls[i].active && G.dg.dolls[i].kind == DK_RAGE) break;
    if (i >= MAX_DOLLS) { printf("[x] D1 没有怒木偶\n"); return 1; }
    d = &G.dg.dolls[i];

    d->x = 20; d->y = 8;
    d->aggro = 0; d->t = 0; d->atkCd = 0; d->hp = d->hpMax = 40;
    G.p.hp = G.p.hpMax = 500;

    /* 第一步：玩家贴脸，让它锁定 */
    G.p.x = 21; G.p.y = 8;
    for (f = 0; f < 5; f++) { G.p.x = 21; G.p.y = 8; Lian_Tick(0, 0); }
    printf("[lock] aggro=%d\n", d->aggro);

    /* 第二步：玩家始终保持 5 格距离（模拟玩家被击退/后撤），看是否反复远冲 */
    px = d->x + 5; py = d->y;
    G.p.x = px; G.p.y = py;
    prevX = d->x; prevY = d->y;

    for (f = 0; f < 400; f++) {
        int hpBefore = G.p.hp;
        px = d->x + 5; py = d->y;        /* 每帧钉在木偶右侧 5 格 */
        G.p.x = px; G.p.y = py;
        Lian_Tick(0, 0);
        {
            int jump = abs(d->x - prevX) + abs(d->y - prevY);
            if (jump >= 2) dashes++;
            else if (jump == 1) moves++;
            if (G.p.hp < hpBefore) hits++;
        }
        prevX = d->x; prevY = d->y;
        if (G.p.hp < 100) G.p.hp = 500;   /* 别被打死，保持测试 */
    }

    printf("[rage] 400帧：冲刺=%d 普通逼近=%d 命中=%d 位置=(%d,%d) aggro=%d atkCd=%d t=%d\n",
           dashes, moves, hits, d->x, d->y, d->aggro, d->atkCd, d->t);
    printf("%s\n", dashes >= 3 ? "OK 反复冲刺" : "!! 冲刺次数过少");

    return 0;
}
