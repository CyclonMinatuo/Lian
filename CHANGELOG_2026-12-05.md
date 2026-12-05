# 2026-12-05 改动清单

> 本轮全部改动**尚未提交 git**（工作区 78 个文件变更：42 修改 + 36 新增）。
> 上次提交是 `a981932`。

---

## 一、最终 BOSS「遗忘」

| 内容 | 文件 |
|---|---|
| 形象设计文档（丧服/镂空/无脸/多手/暗金符，三阶段） | `BOSS_DESIGN.md`（新） |
| 像素版立绘 4 帧 85×128 | `Assets/Art/Sprites/Enemies/boss_forget_0..3.png` |
| 待机帧接入 | `DollView.forgetFrames` + `EntityView` 血条高度 4.45 格 |
| 预览截图工具 | `Assets/Editor/BossShot.cs`（菜单 12）→ `Screenshots/06_boss.png` |

技术要点：火山引擎 seedream 生成 → 强制 128px 高 + 16 色量化 → `FilterMode.Point` + PPU 30.48。

---

## 二、六关结构

| 内容 | 文件 |
|---|---|
| `CITY_DUNGEONS` 3 → 6 | `Native/lian.h` |
| 新增 DG4 废弃诊室 / DG5 停电车站 / DG6 钟楼（40×16） | `Native/lian.c` |
| 城市新点位 `4`(35,5) / `5`(40,9) / `6`(31,17) | `Native/lian.c` 的 `CITY_SRC` |
| 三个新场景 | `Assets/Scenes/Dungeon4~6.unity`（新） |
| 六个入口瓦片（symbol `1`~`6`） | `Assets/Art/Tiles/Tile_Gate1~6.asset` |
| 瓦片生成工具 | `Assets/Editor/GateTiles.cs`（菜单 13） |
| 只重绘结界的补丁工具 | `Assets/Editor/PatchDungeons.cs`（菜单 15） |
| 六关截图工具 | `Assets/Editor/SixShot.cs`（菜单 14）→ `Screenshots/d1~d6.png` |
| 城市地图三新点位 | `Assets/Scripts/Level/DefaultMaps.cs` |

**关卡锁**：现在只有最后一关（Dungeon6）需要先清 1~5；`gate_locked()` 只看 `idx == CITY_DUNGEONS - 1`。

---

## 三、敌人与 AI

| 改动 | 说明 |
|---|---|
| 新三关的 `S` 全部改成 `s` | DG4/5/6 不再有「残留意识」木偶；DG2 的 `S` 保留 |
| 删除多余 BOSS | DG3 的 `B` → `.`；现在只有 DG6 有 BOSS |
| `isBoss` 由地图决定 | 原 `dg->isBoss = (idx == 2)` 硬编码，改为遇到 `B` 瓦片才置 1 |
| 出口交互查脚下 | 原来只查四邻，站在出口格上按 E 无反应 |
| 3×3 索敌 + 永久锁定 | 新增 `LianParams.aggroRange = 1`、`Doll.aggro` 标志 |
| 移速 | 空白 5 / 怒 7 / 惧 3 / BOSS 10 / 哀 5（帧/格） |
| 哀木偶弹幕加索敌限制 | 原来没锁也会全图乱射 |
| 残留意识木偶视觉区分 | 半透明青绿 + 不显示血条 |
| **巡逻系统** | 新增 `LianParams.patrolEvery = 20`；BOSS 与残留意识木偶不巡逻 |

参数接口：`Native/lian.h` 的 `LianParams` 新增 `aggroRange`、`sorrowMoveEvery`、`patrolEvery`（结构体现为 328 字节）。

---

## 四、开场动画

| 内容 | 文件 |
|---|---|
| 视频资源 + RenderTexture | `Assets/Art/Video/Intro.mp4`、`Assets/Art/Video/IntroRT.renderTexture` |
| 播放组件（APIOnly 模式） | `Assets/Scripts/View/IntroPlayer.cs`（新） |
| 播放期间冻结逻辑 + 隐藏 HUD | `GameBootstrap.Tick`、`HudView.SetVisible`、`TitleView.suppressed` |
| 场景构建 | `SceneSplitBuilder.BuildIntro` |

两个关键修复：

- **黑屏**：`Intro` 根对象原本是普通 `GameObject`（无 RectTransform），子对象 `Screen` 的锚点失效、尺寸塌成 0。改为 `new GameObject("Intro", typeof(RectTransform))` 并铺满。
- **误触跳过**：开场加载时按任意键会直接跳过；改为视频 `frame >= 2` 才响应按键，另有 6 秒准备超时兜底。

---

## 五、主角

| 改动 | 说明 |
|---|---|
| 动画判定 | 从「时间窗口」改为「帧计数」（`_moveFrames = 12`），避免逻辑 22 格/秒时抖动 |
| 移速重置修复 | `PlayerView.Awake` 以场景值为准写回 `LianParams.asset` 并 `revision++` |
| 同步校验工具 | `Assets/Editor/SpeedSyncCheck.cs`（菜单 16），不一致就修 |

移速重置根因：场景里 `moveEvery = 3`、资产里是 `1`，旧 `Awake` 只记快照不写回，`GameLoop.ApplyParams` 下发的永远是资产的 1。开场动画期间逻辑冻结，动画结束才下发，表现为「动画播完速度被重置」。

---

## 六、其他修复

- **敌人瓦片留暗块**：`Tile.color.a = 0` 无效（tint alpha 不参与剔除），8 个瓦片改为指向新建的全透明 `Assets/Art/Tiles/Tile_Empty.png`。
- **NPC 消失**：重建 Boot 后 `EntityView.npcSprite` 引用丢失；`NpcAnimSetup.Apply()` 挂进构建流程。
- **BOSS 被染金色**：`EntityView` 改为 `useFrames ? Color.white : ColorFor(kind)`。
- **构建流程提前退出**：`FixDollTiles` / `NpcAnimSetup` 单独跑时会 `EditorApplication.Exit`，加 `SuppressExit` 静态开关供构建流程调用。

---

## 七、当前状态

- DLL：`Assets/Plugins/x86_64/lian64d.dll` 107,230 字节（含六关 + 锁关 + 巡逻）
- 场景：`Boot` / `Game` / `Dungeon1~6`
- 自检：`[LianCheck] snapshot 6872 / params 328 match=True`、`[Speed] 一致 OK`
- 未提交：全部 78 个文件改动
