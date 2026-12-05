/* 验证木偶索敌（3x3 永久锁定）与移速（帧/格） */
#include <stdio.h>
#include <string.h>
#include "lian.h"

/* 铺一张只有边框墙的空结界 */
static void setup(void)
{
    int x, y;
    for (y = 0; y < AR_H; y++) {
        for (x = 0; x < AR_W; x++)
            G.dg.grid[y][x] = (x == 0 || y == 0 || x == AR_W - 1 || y == AR_H - 1) ? '#' : '.';
        G.dg.grid[y][AR_W] = '\0';
    }
    memset(G.dg.dolls, 0, sizeof(G.dg.dolls));
    memset(G.dg.projs, 0, sizeof(G.dg.projs));
    G.dg.dollCount = 0;
    G.dg.isBoss = 0;
    G.dg.cleared = 0;
    G.dg.clueTaken = 0;
    G.state = GS_DUNGEON;
    G.dg.idx = 0;
    G.p.hp = 100; G.p.hpMax = 100;
    G.p.stam = 100; G.p.stamMax = 100;
    G.p.memory = 100;
    G.p.act = ST_IDLE; G.p.actT = 0;
    G.p.invT = 0; G.p.slowT = 0;
    G.p.passiveUsed = 1;     /* 防止被动回溯干扰 */
}

/* 跑 n 帧，无输入 */
static void run(int n)
{
    int i;
    for (i = 0; i < n; i++) Lian_Tick(0, 0);
}

/* 测某只木偶：先让玩家贴到它旁边 1 格触发索敌，再把玩家放到远处，跑 frames 帧看位移 */
static int test_speed(DollKind kind, int every, const char* name)
{
    int x0, x1, moved;
    setup();
    spawn_doll(kind, 20, 8, 0);
    /* 触发索敌：玩家站到 (19,8)，距离 1 */
    G.p.x = 19; G.p.y = 8;
    run(1);
    int aggro = G.dg.dolls[0].aggro;
    /* 玩家拉远，让木偶自由追击 */
    G.p.x = 5; G.p.y = 8;
    G.dg.dolls[0].atkCd = 0;
    G.dg.dolls[0].t = 0;
    x0 = G.dg.dolls[0].x;
    run(20);
    x1 = G.dg.dolls[0].x;
    moved = x0 - x1;   /* 向左追 */
    printf("[%s] agg=%d 20帧位移=%d 期望≈%d  %s\n",
           name, aggro, moved, 20 / every, moved > 0 ? "OK" : "FAIL");
    return moved > 0;
}

int main(void)
{
    int i;
    LianParams p;
    Lian_DefaultParams(&p);
    printf("[params] aggro=%d blank=%d rage=%d sorrowMove=%d fear=%d forget=%d\n",
           p.aggroRange, p.blankEvery, p.rageEvery, p.sorrowMoveEvery,
           p.fearEvery, p.forgetEvery);
    Lian_SetParams(&p);
    Lian_Init();

    /* ---- 测试1：3 格以外不索敌、不移动 ---- */
    setup();
    spawn_doll(DK_BLANK, 20, 8, 0);
    G.p.x = 15; G.p.y = 8;      /* 距离 5 > aggroRange(1) */
    run(60);
    printf("[far ] 60帧后 blank=(%d,%d) agg=%d  %s\n",
           G.dg.dolls[0].x, G.dg.dolls[0].y, G.dg.dolls[0].aggro,
           (G.dg.dolls[0].x == 20 && G.dg.dolls[0].aggro == 0) ? "OK" : "FAIL");

    /* ---- 测试2：3x3 内立刻锁定，之后玩家跑远仍追击 ---- */
    setup();
    spawn_doll(DK_BLANK, 20, 8, 0);
    G.p.x = 19; G.p.y = 8;
    run(1);
    int locked = G.dg.dolls[0].aggro;
    G.p.x = 5; G.p.y = 8;
    run(30);
    printf("[lock] 1帧后agg=%d 30帧后x=%d (小于20表示在追)  %s\n",
           locked, G.dg.dolls[0].x,
           (locked == 1 && G.dg.dolls[0].x < 20) ? "OK" : "FAIL");

    /* ---- 测试3：五组移速 ---- */
    test_speed(DK_BLANK, p.blankEvery, "blank");
    test_speed(DK_RAGE,  p.rageEvery,  "rage ");
    test_speed(DK_FEAR,  p.fearEvery,  "fear ");
    test_speed(DK_FORGET, p.forgetEvery, "boss ");

    /* 哀木偶是后退（玩家在它附近才退），单独测 */
    setup();
    spawn_doll(DK_SORROW, 20, 8, 0);
    G.p.x = 19; G.p.y = 8;
    run(1);
    int sagg = G.dg.dolls[0].aggro;
    G.p.x = 18; G.p.y = 8;    /* 玩家在 2 格外，仍在 sorrowRange(5) 内 */
    int sx0 = G.dg.dolls[0].x;
    run(20);
    int sx1 = G.dg.dolls[0].x;
    printf("[sorrow] agg=%d 20帧后退=%d 期望≈%d  %s\n",
           sagg, sx1 - sx0, 20 / p.sorrowMoveEvery,
           (sx1 - sx0) > 0 ? "OK" : "FAIL");

    /* ---- 测试4：玩家不进 3x3 时所有木偶都不动 ---- */
    setup();
    spawn_doll(DK_BLANK, 5, 5, 0);
    spawn_doll(DK_RAGE, 10, 5, 0);
    spawn_doll(DK_SORROW, 15, 5, 0);
    spawn_doll(DK_FEAR, 20, 5, 0);
    spawn_doll(DK_FORGET, 25, 5, 0);
    G.p.x = 30; G.p.y = 12;
    int px[5], py[5];
    for (i = 0; i < 5; i++) { px[i] = G.dg.dolls[i].x; py[i] = G.dg.dolls[i].y; }
    run(80);
    int still = 1;
    for (i = 0; i < 5; i++)
        if (G.dg.dolls[i].x != px[i] || G.dg.dolls[i].y != py[i]) still = 0;
    printf("[idle] 5种木偶 80帧全部未动 = %s\n", still ? "OK" : "FAIL");

    printf("DONE\n");
    return 0;
}
