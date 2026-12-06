# 2026-12-06 改动清单

一天内的完整改动，按层次分组。对应提交见 git log。

---

## 一、C 逻辑层（`Native/`）

### 1. 哀木偶改为炮台
- 删除后退分支，不再移动
- 攻击加射程判断：`mdist(...) <= sorrowRange`（超出射程不开火）
- `sorrowMoveEvery` 默认 7 → 0（保留字段，0 表示不移动）
- 测试 `Native/test_turret.c`：射程内 120 帧 12 发、9 格外 0 发、坐标全程不变

### 2. 怒木偶冲刺
- 每场战斗只冲一次：`Doll` 新增 `int dashed`，冲刺后置 1，蓄力条件加 `!d->dashed`
- 冲刺伤害 16 → 30（`rageDashDmg`）
- 索敌从曼哈顿距离改 Chebyshev（`cheb()`），3×3 含斜角
- 蓄力条件补 `can_aggro(d)`，未锁定不再蓄力
- 测试 `Native/test_rage.c` / `test_rage_once.c`

### 3. 重合伤害
- 四种近战判定 `mdist(...) == 1` → `<= 1`（BLANK/RAGE/FEAR/FORGET）
- 哀木偶与玩家重合时直接造成伤害（原来 dx=dy=0 会跳过）
- 测试 `Native/test_overlap.c`：六种情况全过

### 4. 出口交互
- 先查玩家脚下再查四邻（站在出口格上按 E 现在有效）
- 未清剿时给提示、已清剿时回城
- 测试 `Native/test_exit.c`：四象限全过

### 5. 主动回溯调整
- `rewindCost` 20 → 5（记忆消耗）
- 新增 `rewindHeal = 40`：主动回溯只回 40 点血（被动回溯仍回满）
- 测试 `Native/test_rewind.c`：hp50→90、hp80→100、hp10→50、memory 不足拒绝

### 6. AI 参数
- `patrolEvery` 8 → 20（自动巡逻约 0.9 秒/格）
- 结构体 `LianParams` 新增 `aggroRange` / `patrolEvery` / `rewindHeal` / `sorrowMoveEvery`

---

## 二、Unity 表现层（`Assets/`）

### 7. 音频系统（新增）
- `Assets/Scripts/Audio/AudioManager.cs`：单例，17 个 SFX + 4 段 BGM + 3 段环境音，8 路 AudioSource 池，BGM 交叉淡入，`PlaySfx(name, volumeScale)` 重载
- `Assets/Scripts/Audio/AudioEventDetector.cs`：每帧对比快照触发音效（受伤/木击/挥击/闪避/弹反/回溯/进出结界/清剿/碎片/对话），按 `State` 切 BGM/环境音
- `GameBootstrap` 相机补 `AudioListener`（之前工程里一个都没有，所有 AudioSource 静默）

### 8. 音频资源（新增）
- `Assets/Resources/Audio/SFX/` 17 个 WAV（战斗 8 + 关卡 5 + UI 4）
- `Assets/Resources/Audio/BGM/` 4 段 OGG（城市/结界/BOSS/结局）
- `Assets/Resources/Audio/Ambience/` 3 段 OGG（风/空洞；雨已按用户要求删除）
- 生成脚本在工作区 `_tmp/lian-audio/`
- 设计文档 `AUDIO_DESIGN.md`

### 9. 对话打字机
- `DialogView` 逐字显示（`typeInterval = 0.035s`），每 2 字播 `sfx_dialog_blip`，音量 0.4
- Edit 模式截图保护：`Time.unscaledDeltaTime <= 0` 时一次性显示全行

### 10. 开场动画
- `IntroPlayer`：`APIOnly` 渲染模式 + `screen.texture = vp.texture`
- `Intro` 根对象必须是 `RectTransform`（普通 Transform 会让 RawImage 尺寸塌成 0，表现为全黑）
- 开场期间 `_loop.Paused = true`、HUD 隐藏、标题压住
- **BGM 延后到视频播完**：`if (_audio != null && !introPlaying) _audio.Detect(snap);`

### 11. 入口视觉
- 新增 `portal_entrance.png`（暗金符文环 + 菱形符）替换 7 个 `Tile_Gate*` 的 sprite
- 新增 `portal_cleared.png`（断裂灰环 + 掏空菱形 + 裂纹），通关后替换
- `MapView.ScanGates()` 扫描城市场景 `LevelTile.symbol` 的 `'1'~'6'`；`UpdateClearedGates()` 按 `DgClearedFlags` 换瓦片 + 调 cell 颜色
- `GetClearedTile()` 三级兜底：序列化资产 → `Resources.Load<Sprite>` → `Resources.Load<Texture2D>` 现造
- `Assets/Resources/Portal/portal_cleared.png` 与 `.meta`（Sprite / PPU 32 / Point）

### 12. 退出按钮（新增）
- `Assets/Scripts/View/QuitButton.cs`：Canvas 右上角常驻，编辑器里停 Play、打包后 `Application.Quit()`
- `GameBootstrap` 运行时补 `EventSystem` + `StandaloneInputModule`（Boot 场景原来没有，所有 UI 点击都不响应）

### 13. 动画与手感
- 主角移动/待机判定从时间窗口改帧计数（`_moveFrames`）
- 怒木偶冲刺加补间（`dashLerpTime = 0.12s`），不再瞬移
- 敌人立绘按种类显示，BOSS 用 4 帧像素动画（Point 采样，PPU 30.48）

---

## 三、工程与工具

### 14. C 回归测试（新增 7 个）
`Native/test_exit.c`、`test_overlap.c`、`test_rage.c`、`test_rage_once.c`、`test_rewind.c`、`test_sorrow.c`、`test_turret.c`

### 15. Editor 脚本（新增 3 个）
- `AudioCheck.cs`：音频资源自检
- `PortalArt.cs`：传送门图导入 + 瓦片替换
- `GateRefPatch.cs`：只补入口瓦片引用、不动地图

### 16. 其他
- `NativeCheck.cs`：`DecodeRow` 参数修正（`MAP_W + 1` → `MAP_W`）
- `SceneSplitBuilder.cs`：构建时自动串起 `FixDollTiles` / `NpcAnimSetup` / `PlayerAnimSetup` / `EnemyAnimSetup`
- `.gitignore` 增加 `gate_debug.txt`

---

## 已知遗留

- 入口通关视觉**尚未由用户确认生效**（已补 meta，需 Ctrl+R 刷新后 Play）
- 文本乱码问题用户未指明具体界面，未定位
- 4 段 BGM 为占位合成音，后续可换成品
- 所有改动在此次提交前均未入库
