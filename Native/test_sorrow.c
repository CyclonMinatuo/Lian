/* test_sorrow.c —— 哀木偶：攻击帧不移动、移动帧不攻击、7 帧 1 格 */
#include <stdio.h>
#include <string.h>
#include "lian.h"

static int proj_alive(void)
{
    int i, n = 0;
    for (i = 0; i < MAX_PROJ; i++) if (G.dg.projs[i].active) n++;
    return n;
}

int main(void)
{
    int f, ok = 1;
    int movedOnAttack = 0, attackedOnMove = 0;
    int moveTicks = 0, attackTicks = 0, lastMoveFrame = -99;

    Lian_Srand(20261206);
    Lian_Init();

    memset(G.dg.grid, '.', sizeof(G.dg.grid));
    for (f = 0; f < AR_H; f++) G.dg.grid[f][AR_W] = '\0';
    G.dg.dollCount = 0;
    memset(G.dg.dolls, 0, sizeof(G.dg.dolls));
    G.dg.cleared = 0;
    G.dg.isBoss = 0;
    G.dg.idx = 0;
    spawn_doll(DK_SORROW, 20, 8, 0);
    G.dg.dolls[0].aggro = 1;

    G.p.x = 20; G.p.y = 5;            /* 距离 3，在 sorrowRange(5) 内，会后退 */
    G.p.hp = 100; G.p.hpMax = 100;
    G.p.stam = 100; G.p.act = ST_IDLE; G.p.invT = 0;
    G.p.passiveUsed = 1;
    G.state = GS_DUNGEON;
    G.dlg.active = 0;

    printf("[setup] sorrowEvery=%d sorrowMoveEvery=%d sorrowRange=%d sorrowCd=%d\n",
           GP.sorrowEvery, GP.sorrowMoveEvery, GP.sorrowRange, GP.sorrowCd);

    for (f = 0; f < 70; f++) {
        int bx = G.dg.dolls[0].x, by = G.dg.dolls[0].y;
        int bp = proj_alive();

        G.frame = f;
        dolls_update();

        {
            int ax = G.dg.dolls[0].x, ay = G.dg.dolls[0].y;
            int ap = proj_alive();
            int didMove = (ax != bx || ay != by);
            int didAttack = (ap > bp);
            int isAttackFrame = (GP.sorrowEvery > 0 && f % GP.sorrowEvery == 0);
            int isMoveFrame = (GP.sorrowMoveEvery > 0 && f % GP.sorrowMoveEvery == 0);

            if (isAttackFrame && didMove) { movedOnAttack++; printf("  !! f=%2d 攻击帧却移动 (%d,%d)->(%d,%d)\n", f, bx, by, ax, ay); }
            if (isMoveFrame && !isAttackFrame && didAttack) { attackedOnMove++; printf("  !! f=%2d 移动帧却攻击\n", f); }
            if (didMove) { moveTicks++; lastMoveFrame = f; }
            if (didAttack) attackTicks++;
            if (didMove || didAttack)
                printf("f=%2d pos=(%2d,%2d) move=%d attack=%d\n", f, ax, ay, didMove, didAttack);
        }
    }

    printf("\n[sorrow] 70帧内 移动=%d次 攻击=%d次 最后移动帧=%d\n", moveTicks, attackTicks, lastMoveFrame);
    printf("[sorrow] 攻击帧移动=%d (应0)  移动帧攻击=%d (应0)\n", movedOnAttack, attackedOnMove);
    ok &= (movedOnAttack == 0 && attackedOnMove == 0);
    /* 移速：每次移动都必须落在 f % sorrowMoveEvery == 0 的帧上；
       移动次数受 sorrowRange 限制（退到 5 格外就停），这里只要求至少退过 2 次 */
    ok &= (moveTicks >= 2);
    ok &= (lastMoveFrame >= 0 && (lastMoveFrame % GP.sorrowMoveEvery) == 0);

    printf("\n[result] %s\n", ok ? "OK" : "FAIL");
    return ok ? 0 : 1;
}
