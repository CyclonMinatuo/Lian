# 《殓》Unity 重制工程

C 语言控制台游戏《殓》（以无我，送苍生）的 Unity 转写版。核心游戏逻辑保持 **100% 纯 C**（`Native/lian.c`），编译为 `lian64d.dll`；Unity/C# 只负责输入采集、渲染与 UI 外壳（P/Invoke）。

- Unity 版本：**2022.3.62f3c1**
- 渲染管线：Built-in（无 URP 依赖）
- UI 方案：Legacy uGUI（`UnityEngine.UI`，需 `com.unity.ugui` 包，已写入 manifest）

---

## 一、运行

1. Unity Hub 打开 `O:\Unity\Lian`
2. 打开场景 `Assets/Scenes/Game.unity`
3. 按 Play

场景里只有 Main Camera 与一个挂 `GameBootstrap` 的 `Game` 对象——相机、Canvas、所有视图都在运行时用代码创建。

**操作**

| 键 | 作用 |
| --- | --- |
| WASD / 方向键 | 移动 |
| E | 交互（结界入口 / 流浪者 / 出口 / 日志碎片） |
| J | 轻击（12 伤害，3 帧） |
| K | 重击（26 伤害，8 帧） |
| L | 闪避（20 体力，6 帧无敌） |
| 空格 | 弹反（15 体力，6 帧判定） |
| R | 主动回溯（记忆 ≥20，回满血体） |
| Esc | 退出 |

对话时：空格 / 回车继续；有选项时按 1 / 2。

---

## 二、目录结构

```
O:\Unity\Lian
├─ Native\
│   ├─ lian.h            纯 C99 头文件：常量/枚举/结构体/导出 API/快照结构
│   ├─ lian.c            全部游戏逻辑（数据、战斗、AI、弹幕、对话状态机、结局）
│   └─ test_lian.c       控制台自检程序（不算图形，只验证逻辑）
├─ Assets\
│   ├─ Plugins\x86_64\lian64d.dll    C 逻辑层产物（Unity 自动加载）
│   ├─ Scenes\Game.unity             极简场景
│   ├─ Scripts\
│   │   ├─ GameBootstrap.cs          场景唯一入口：建相机/Canvas/视图并驱动刷新
│   │   ├─ Core\
│   │   │   ├─ LianNative.cs         P/Invoke 声明 + LianSnapshot 结构体镜像
│   │   │   └─ GameLoop.cs           固定步长（45ms）驱动 + 输入映射
│   │   ├─ Art\PlaceholderArt.cs     占位美术：运行时生成 Texture2D/Sprite（唯一资源出口）
│   │   └─ View\
│   │       ├─ MapView.cs            Tilemap 地图绑定与显隐切换
│   │       ├─ EntityView.cs         玩家/人偶/弹幕/血条对象池 + 帧动画驱动
│   │       ├─ HudView.cs            HP/体力/记忆条、结界名、提示、碎片数
│   │       ├─ DialogView.cs         对话框（非阻塞状态机渲染）
│   │       └─ TitleView.cs          标题画面
│   └─ Editor\
│       ├─ SceneSplitBuilder.cs       菜单 Lian/3：重建 Boot + Game + Dungeon1~6
│       ├─ TilemapSceneBuilder.cs     瓦片/UI/实体构建工具（被 SceneSplitBuilder 复用）
│       ├─ ArtAssetBuilder.cs         菜单 Lian/0：生成占位贴图
│       ├─ NativeCheck.cs            batchmode 自检（DLL 加载 + 结构体尺寸 + 基础逻辑）
│       ├─ SpeedCheck.cs             菜单 Lian/9：验证移速参数同步
│       ├─ PlayerAnimSetup.cs        菜单 Lian/5：应用 Q 版 28 帧动画
│       ├─ StartupScene.cs           编辑器启动自动打开 Boot.unity
│       └─ CaptureTool.cs            菜单 Lian/2. Capture Screens：Edit 模式出图
├─ Screenshots\                      截图产物
└─ Packages\manifest.json            已加 com.unity.ugui
```

---

## 三、重新编译 C 逻辑层

需要 MinGW-w64（本机用 w64devkit，gcc 16.2.0）：

```bash
export PATH="/c/Users/Ling_Yi_/Documents/deepseek-harness/default-workspace/_tmp/lian/w64devkit/w64devkit/bin:$PATH"
export TEMP="C:/Users/Ling_Yi_/Documents/deepseek-harness/default-workspace/_tmp/gcc-tmp"
export TMP="$TEMP"

cd O:/Unity/Lian/Native
gcc -O2 -shared -static-libgcc -o ../../_tmp/lian/lian64d.dll lian.c
cp ../../_tmp/lian/lian64d.dll ../Assets/Plugins/x86_64/lian64d.dll
```

> 注意：`ld.exe` 直接输出到 `O:\Unity\...` 会被拒绝（Permission denied），必须先在可写目录产出再 `cp`。`TEMP` 也必须指到可写目录，否则 gcc 无法创建临时文件。
>
> **DLL 文件名是 `lian64d` 而不是 `lian64`**：之前有一批僵尸 Unity 进程句柄一直锁着 `lian64.dll`（`Access denied`，杀不掉），改名绕开。`LianNative.cs` 里的 `const string DLL = "lian64d";` 与目录里的文件名必须一致。
> 以后如果需要再改名（同样被锁时），同步改三处：`LianNative.cs` 的常量、`Assets/Plugins/x86_64/` 下的文件名、本段命令。

自检程序：

```bash
cd O:/Unity/Lian/Native
gcc -O2 -o ../_tmp/lian/test_lian.exe test_lian.c lian.c
../_tmp/lian/test_lian.exe
```

预期输出：`sizeof=6868`、`TICK_MS=45`、状态切换与地图打印正常。

---

## 四、重新生成场景与截图

```bash
UNITY="O:/Unity/2022.3.62f3c1/Editor/Unity.exe"

# 重建全部场景（Boot + Game + 六个结界；会覆盖手刷改动）
"$UNITY" -batchmode -quit -projectPath "O:/Unity/Lian" -executeMethod SceneSplitBuilder.Build -logFile O:/Unity/Lian-scene.log

# 逻辑自检
"$UNITY" -batchmode -quit -projectPath "O:/Unity/Lian" -executeMethod NativeCheck.Run -logFile O:/Unity/Lian-check.log

# Edit 模式截图（5 张：标题/表世界/对话/结界/结界移动）
"$UNITY" -batchmode -quit -projectPath "O:/Unity/Lian" -executeMethod CaptureTool.Run -logFile O:/Unity/Lian-capture.log
```

截图输出到 `O:\Unity\Lian\Screenshots\`。

---

## 五、C 与 C# 的数据契约

C 侧每逻辑帧结束后调 `Lian_FillSnapshot(LianSnapshot*)` 填充快照；C# 每次 `Lian_Tick` 后调 `Lian_FillSnapshot` 读回。结构体两端必须逐字段保持一致（尺寸由 `Lian_SnapshotSize()` 校验，当前 **6868 字节**）。

```c
int  Lian_Init(void);
int  Lian_Tick(int key, int keySpecial);   // 返回是否推进了一逻辑帧
void Lian_Advance(void);                   // 对话/结局推进一行
void Lian_Choose(int choice);              // 对话选项 1/2
void Lian_FillSnapshot(LianSnapshot* out);
void Lian_Srand(unsigned int seed);
int  Lian_TickMs(void);                    // 45
int  Lian_SnapshotSize(void);              // sizeof(LianSnapshot)
```

非阻塞对话：C 侧 `DialogState` 记录当前对话的所有行（打开时一次性用 `corrupt_text` 定稿，避免逐帧随机抖动），Unity 侧按 `DlgActive/DlgN/DlgI` 渲染；按键时调 `Lian_Advance`，对话结束后 `finish_dialog` 执行续行动作（给线索 / 处理尚存理智的木偶 / 进入结界 / 结局回到标题）。

---

## 六、与原版控制台的对应关系

- 主循环：原版 `_getch` 阻塞循环 → Unity 固定步长（45ms）+ 非阻塞对话状态机
- 渲染：原版 `gotoxy` 字符网格 → Unity `Tilemap` 地图 + `EntityView` 精灵受逻辑驱动
- 文字侵蚀：原版逐帧 `corrupt_text` → 对话打开时一次性定稿
- 战斗/回溯/AI/弹幕/结局判定：1:1 转写，数值未改

---

## 七、关卡编辑（Tilemap）

地图不再是运行时生成的贴图，而是场景里的 **Tilemap**，可以直接在编辑器里刷：

- 场景 `Assets/Scenes/Game.unity` 里 `Level` 下有 4 张图：
  `CityMap`（表世界 46×22）、`Dg1Map` / `Dg2Map` / `Dg3Map`（三个结界 40×16，默认只有当前结界激活）。
- 编辑方式：选中 Tilemap → 打开 **Window ▸ 2D ▸ Tile Palette** → 把 `Assets/Art/Tiles/` 里的瓦片拖进 Palette → 直接用笔刷在 Scene 视图里画。
- 每块瓦片带一个 `symbol` 字段（`LevelTile.cs`），就是传给 C 逻辑层的字符：
  `#` 墙、`.` 地面、`=` 桥、`1/2/3` 结界入口、`T` 流浪者、`P` 出生点、
  `E` 出口、`C` 日志碎片、`b/r/s/f` 人偶、`S` 理智人偶、`B` 最终 BOSS。
- **改完直接 Play 就生效**：启动时 `MapView.ImportAll` 会把 Tilemap 读成字符网格，
  通过 `Lian_LoadCity` / `Lian_LoadDungeon` 导入 C 逻辑层，作为碰撞/刷怪的唯一数据源。
- 空白格按地面（`.`）处理；只有墙需要显式画上。
- 城市和结界共用一套瓦片，但墙/地面分两套颜色（`Tile_WallCity` / `Tile_WallDg` 等）。
- 重新生成整套资源与场景：菜单 **Lian ▸ 3. 拆分场景（Boot + Game + 六个结界）**
  （会用 `DefaultMaps.cs` 里从 `lian.c` 提取的内置地图铺一遍；**会覆盖当前场景**，编辑前先备份）。

## 八、数值调节（全部参数可调）

所有玩法数值都不再是 C 里的编译期常量，而是放在参数资产里，Inspector 改完即生效：

- 资产位置：`Assets/Config/LianParams.asset`（脚本 `Assets/Scripts/Core/LianParams.cs`，与 `Native/lian.h` 的 `LianParams` 逐字段对应，全部 int）。
- 打开方式：Project 里点选该资产，或在场景里选中 `Game` 对象看 `Params Asset` 字段跳转。
- **运行时即时生效**：`GameLoop` 每帧对比资产 `revision`，Inspector 一改就把整份参数下发到 C 层（`Lian_SetParams`）；
  调小 HP/体力/记忆上限时，当前值会同步收敛，不会停留在超上限状态。
- 覆盖范围：玩家上限与伤害、**玩家移速（`Move Every` / `Move Steps`）**、体力消耗、动作帧与命中帧、硬直、回溯代价与无敌帧、
  人偶血量（5 种）、每种人偶的 AI 间隔/伤害/冷却/距离阈值、BOSS 三阶段参数、
  弹幕速度与存活帧、记忆侵蚀的四档阈值与替换概率、结局记忆阈值、碎片奖励、消息停留帧。
- 恢复默认：资产右键 **Reset** 或代码里调 `ResetToDefault()`，默认值 = 原版 C 控制台常量。
- 新增参数时的约定：`LianParams` 结构体**只能往末尾加字段**，C 与 C# 两边同时加；
  `NativeCheck` 会校验 `Lian_ParamsSize()` 与 `Marshal.SizeOf<LianParams>()` 是否一致，不一致直接报错。

## 九、实体编辑（玩家 / 人偶 / 弹幕）

实体不再是运行时凭空生成，场景 `Entities` 节点下已经摆好全部对象，可以直接调：

- `Player`：1 个 SpriteRenderer（青色）+ **PlayerView 组件**（见下）
- `Doll0` ~ `Doll9`：10 个人偶身体（默认隐藏），可换图、改色、改缩放
- `DollHpBg0` ~ `DollHpBg9` / `DollHpFill0` ~ `DollHpFill9`：血条底与填充，独立对象（不挂在身体下，避免继承缩放）
- `Proj0` ~ `Proj31`：32 个弹幕圆点（默认隐藏）

改法：
- **换图**：把自己的 Sprite 拖到对应对象的 `Sprite Renderer ▸ Sprite` 字段
- **改色/大小/层级**：直接改 Sprite Renderer 的 Color / Transform Scale / Sorting Order
- 运行时 `EntityView` 只同步位置与显隐，以及少数状态色（硬直变白、闪避半透明等）；它不会覆盖你设置的 sprite 和基础缩放
- 场景里的对象由菜单 **Lian ▸ 3. 拆分场景（Boot + Game + 六个结界）** 生成；删掉某个对象后运行时会自动在内存里补一个（兜底），但那样就不在场景里了

占位贴图资产在 `Assets/Art/Sprites/Block.png`、`Circle.png`（PPU=16、Point、无压缩），
也可以用 **Lian ▸ 0. 生成占位贴图资产** 重新生成。

### 主角外观

旧的四张修长立绘（`Player_Front/Back/Left/Right.png`）连同 `PlayerArtSetup` 工具已删除，
现在角色外观完全由下面的「角色动画帧」驱动。



`Entities/Player` 对象现在挂了 **PlayerView**，Inspector 里能直接改：

| 字段 | 作用 |
|---|---|
| `Body` | 引用的 SpriteRenderer，换图/换色都在它上面 |
| `Normal Color` / `Parry Color` / `Hit Flash Color` | 待机色、弹反色、受击闪白色 |
| `Normal Scale` / `Heavy Scale` | 待机缩放、重击蓄力缩放 |
| `Light Lunge` / `Heavy Lunge` | 轻击/重击时向前冲的距离（世界单位） |
| `Dodge Alpha` | 闪避时的透明度 |
| `Move Every` | 每 N 帧移动一次（1 = 原版速度，2 = 半速） |
| `Move Steps` | 每次移动几格（1 = 原版，2 = 每帧两格） |
| `Params Asset` | 指向 `Assets/Config/LianParams.asset`，双击就能改全部数值 |

运行时 PlayerView 会把当前状态同步到只读字段：`hp/hpMax`、`stam/stamMax`、`memory/memMax`、`tile`（所在格）、`facing`（朝向）、`action`（动作名）。
这些是显示用的，不能反向改数值——改数值请去 `LianParams.asset`。

### 角色动画帧

`PlayerView` 上有五组帧数组，留空则退回 `Facing Sprites` 静态图：

| 字段 | 内容 |
|---|---|
| `Idle Frames` | 待机呼吸循环（4 帧） |
| `Walk Right/Down/Left/Up Frames` | 四向行走循环（各 6 帧） |
| `Idle Fps` | 待机呼吸速度，默认 4 帧/秒 |
| `Walk Fps` | 行走循环速度，默认 12 帧/秒 |
| `Walk Hold` | 松手后继续播行走帧的时长，默认 0.16 秒 |

帧资源在 `Assets/Art/Sprites/Actions/`（28 张，PPU=145、pivot 底部中点）。

播放规则：
- **走路按时间播**：`Walk Fps` 控制迈步节奏；判断依据是「最近 `Walk Hold` 秒内位置变过」
- **待机按时间播**：`Idle Fps` 控制呼吸节奏
- 攻击/闪避/弹反/硬直时固定显示当前朝向的 `walk[0]`，不做额外动画

> 为什么不是「每走一格换一帧」：逻辑每 45ms 走一格（22 格/秒），50fps 渲染下大部分帧位置没变。按格推进会导致 2/3 的帧被判成"没动"而回落到待机帧，视觉上就是走路动画几乎看不见。

重新导入或换图：菜单 **Lian ▸ 5. 应用 Q 版动作帧**（会重设 PPU/过滤/pivot 并把引用填回 Boot.unity）。

**移速改哪生效**：`PlayerView` 上的 `Move Every` / `Move Steps` 是权威。改完下一帧会写回 `LianParams.asset` 并下发到 C 层，Play 中改也立即生效。
如果只在 `LianParams.asset` 里改，同样生效；但下次重新进 Play 时会被场景里 PlayerView 的值覆盖——所以移速建议固定在一处改（推荐 PlayerView）。

### 敌人动画帧

`Doll0`~`Doll9` 上的 `DollView` 支持按种类播放待机帧：

| 字段 | 对应 |
|---|---|
| `Blank Frames` | 空白木偶（6 帧） |
| `Rage Frames` | 怒木偶（8 帧） |
| `Sorrow Frames` | 哀木偶（8 帧） |
| `Fear Frames` | 惧木偶（8 帧） |
| `Forget Frames` | BOSS 遗忘（4 帧，85×128 像素画） |
| `Idle Fps` | 待机播放速度，默认 4 |

帧素材在 `Assets/Art/Sprites/Enemies/`。小兵四套尺寸不同（263~322px），
PPU 按高度反算（`height / 2.069`），显示高度统一 2.07 格；BOSS 按 4.2 格算（PPU 30.48）并用 Point 采样。

重新导入或换图：菜单 **Lian ▸ 6. 应用敌人动作帧**。

### 木偶 AI（索敌与移速）

全部在 `Assets/Config/LianParams.asset` 里改，运行中即时生效。

| 参数 | 含义 | 默认 |
|---|---|---|
| `Aggro Range` | 索敌半径（切比雪夫距离），1 = 以自己为中心的 **3×3**；0 = 全图索敌 | 1 |
| `Blank Every` | 空白木偶移动间隔（帧/格） | 5 |
| `Rage Every` | 怒木偶移动间隔 | 7 |
| `Sorrow Move Every` | 哀木偶后退间隔 | 5 |
| `Fear Every` | 惧木偶游走间隔 | 3 |
| `Forget Every` | BOSS 移动间隔 | 10 |
| `Patrol Every` | 未发现玩家时的巡逻间隔（帧/格）；0 = 关闭巡逻 | 8 |

**索敌规则**：玩家一旦进入木偶的 3×3 视野就**永久锁定**，
此后玩家跑再远也会追——这是「仇恨」不是「每帧测距」。

**巡逻**：还没锁定玩家的木偶会按 `Patrol Every` 随机走动（每 N 帧一格），
多只木偶的节奏自动错开。**BOSS 与尚存理智的哀木偶不巡逻**
（BOSS 原地待机，sane 是剧情中立单位）。锁定后停止巡逻、改为追击；
BOSS 的召唤/弹幕/传送同样要锁定后才触发。

移速是「每 N 帧走 1 格」，20 会对应不足格数。逻辑帧 45ms，所以 `5` ≈ 4.4 格/秒。

### NPC 待机帧

### NPC 待机帧

城里的老大爷（地图上的 `T`）在 `Entities/Npc` 下，挂 `NpcView`：

| 字段 | 说明 |
|---|---|
| `Frames` | 4 帧待机循环 |
| `Fps` | 播放速度，默认 3 |
| `Scale` / `Tint` | 整体缩放与染色 |
| `Y Offset` | 竖直偏移（格） |

位置**不由场景决定**：`EntityView` 每帧在城市网格里找 `T`，找到就把 NPC 挪到那一格。
所以策划在 Tile Palette 里把 `T` 刷到哪，老大爷就出现在哪；把 `T` 删掉就没有 NPC。

重新导入或换图：菜单 **Lian ▸ 10. 应用 NPC 待机帧**。

> 敌人瓦片（`Tile_DollBlank` / `_Rage` / `_Sorrow` / `_Fear` / `_Sane` / `_Boss` 和 `Tile_Spawn`）
> 的颜色 alpha 已设为 0。它们在 Tilemap 上只负责告诉逻辑层「这里有什么」，
> 视觉全部由实体立绘承担——否则立绘脚下会多出一块色块底座。

### 地图导入自检

菜单 **Lian ▸ 8. 验证地图导入** 会打印两样东西并对比：
- 场景 Tilemap 里每一行的字符
- 导入到 C 逻辑层之后 `cityGrid` 的每一行

最后统计「结界点位 / NPC / 出生点残留」数量。结界点位应为 3、NPC 为 1、出生点残留为 0，
否则说明 Tilemap 的 `LevelTile.symbol` 没填对（每个瓦片资产的 Inspector 里能看到 `Symbol` 字段）。

> Unity 不序列化 `char` 字段，所以 `LevelTile.symbol` 用的是 `string`——只取第一个字符传给 C。


## 十、UI 编辑（HUD / 对话框 / 标题画面）

整个界面都在场景 `Canvas` 下预先摆好，运行时只填内容，不再用代码创建：

```
Canvas (ScreenSpaceOverlay, 1920x1080 参考)
├─ BottomBar            底栏底色
│  ├─ Label ×3          HP / 体力 / 记忆 文字
│  ├─ HpBarBg → HpBarFill
│  ├─ StamBarBg → StamBarFill
│  ├─ MemBarBg → MemBarFill
│  ├─ Label (zone)      右侧结界名
│  └─ Label (hint)      右侧操作提示
├─ Label (msg)          底栏上方的飘字消息
├─ DialogRoot           对话框（默认隐藏）
│  ├─ Label (line)      正文
│  ├─ Label (choices)   选项
│  └─ Label (hint)      继续/关闭提示
├─ TitleRoot            标题画面（默认隐藏）
│  ├─ 殓 / 副标题 / 一句说明 / 操作说明 / 按任意键开始
└─ Label (error)        逻辑层报错文本
```

可以改：文字内容、字号、颜色、位置、宽度、对齐方式；`DialogRoot` 的底框和描边也在。
运行时只有这些字段会被写：文字内容、血条/体力/记忆条的宽度、标题画面和对话框的显隐。

对应脚本：
- `Assets/Scripts/View/HudView.cs` — 所有引用都在 Inspector 里（`bottomBar`、`hpFill`、`zoneLabel`…）
- `Assets/Scripts/View/DialogView.cs` — `root` / `line` / `choices` / `hint`，选项文案 `choiceText` 也可改
- `Assets/Scripts/View/TitleView.cs` — 只需要 `root`
- `Assets/Scripts/View/UIFactory.cs` — 只在「生成场景」时用，运行时不会调用

**注意**：`Lian ▸ 3. 拆分场景` 会重建整个场景（包括 UI），改过的布局会丢。
想保留自己的布局，先备份 `Assets/Scenes/Game.unity`，或只改场景不要重跑菜单。

## 十一、场景对象脚本覆盖

场景 `Assets/Scenes/Game.unity` 里**每个对象都挂了业务脚本**，点开任意对象都能在 Inspector 里看到可调字段：

| 对象 | 组件 | 能改什么 |
|---|---|---|
| `Main Camera` | `CameraView` | padding、HUD 保留高度、是否给 HUD 留区域 |
| `Level` / `CityMap` / `Dg1Map`~`Dg3Map` | `UiPanelTag` / `MapLayerView` | 图层身份、初始是否隐藏、瓦片集 |
| `Entities/Player` | `PlayerView` | 颜色、缩放、前冲距离、闪避透明度、只读状态 |
| `Entities/Doll0~9` | `DollView` | 各人偶种类颜色、血条宽高/颜色/粗细 |
| `Entities/DollHpBg0~9` / `DollHpFill0~9` | `EntitySpriteView` | 基础色、缩放、排序 |
| `Entities/Proj0~31` | `ProjView` | 颜色、缩放、排序 |
| `Game` | `GameBootstrap` / `HudView` / `DialogView` / `TitleView` / `GameLoop` | 全部引用与参数 |
| `Canvas` | `UiPanelTag` + `Canvas`/`CanvasScaler` | 缩放模式、参考分辨率 |
| 所有 Text | `UiTextTag` | role（逻辑角色名）、文本内容、字体、颜色、字号 |
| 所有 Image | `UiImageTag` | role、是否进度条填充、颜色、sprite |
| 状态条填充 | `UiImageTag`（isBarFill） | 颜色、宽度比例来源 |

自检命令：`Unity.exe -batchmode -quit -projectPath O:/Unity/Lian -executeMethod NativeCheck.Run`
正常输出 `---- 合计 96 个对象，无业务脚本 0 个 ----`。

## 十二、独立关卡场景

关卡不再是同一个场景里的四张 Tilemap，而是**每个关卡一个 .unity**，用 additive 方式叠加：

| 场景 | 内容 | 说明 |
|---|---|---|
| `Assets/Scenes/Boot.unity` | Main Camera、Canvas（HUD/对话框/标题）、Game（GameBootstrap + SceneFlow）、GameLoop、Entities | 常驻层，`PersistentObject` 组件保证切场景不卸载 |
| `Assets/Scenes/Game.unity` | Level(Grid) + CityMap | 表世界 |
| `Assets/Scenes/Dungeon1.unity` | Level(Grid) + Dg1Map | 里世界·桥下巷道 |
| `Assets/Scenes/Dungeon2.unity` | Level(Grid) + Dg2Map | 里世界·旧广播站 |
| `Assets/Scenes/Dungeon3.unity` | Level(Grid) + Dg3Map | 里世界·天台结界 |
| `Assets/Scenes/Dungeon4.unity` | Level(Grid) + Dg4Map | 里世界·废弃诊室 |
| `Assets/Scenes/Dungeon5.unity` | Level(Grid) + Dg5Map | 里世界·停电车站 |
| `Assets/Scenes/Dungeon6.unity` | Level(Grid) + Dg6Map | 里世界·钟楼（最终 BOSS） |

**结界解锁链**：已取消。六个结界点位全部直接可进（`lian.c` 的 `gate_locked` 恒返回 0）。

**特殊木偶（S，尚存理智）占比**：DG1 0/5、DG2 1/6、DG3 0/5、DG4 2/7、DG5 3/6、DG6 4/5（+ 1 只 BOSS）。进入 3×3 范围后才会锁定追击；S 半透明青绿、无血条、可按 E 对话拿记忆。

**运行时流程**：Boot 先加载（Build Settings 第 0 位）→ **标题画面只显示开始界面，不加载任何关卡** → 按任意键开始游戏 → `SceneFlow` 根据逻辑状态（GS_CITY / GS_DUNGEON）additive 加载对应关卡、卸载上一个 → `GameBootstrap.RebindLevel()` 把新场景的 Tilemap 数据导入 C 逻辑层，结界场景再调 `Lian_LoadAndEnter(dgIdx)` 让逻辑层切到该关并让玩家落到新地图的出生点。

编辑器打开工程会自动打开 `Boot.unity`（`Assets/Editor/StartupScene.cs`），点 Play 就是开始界面；随时可用菜单 **Lian ▸ 9. 打开开始界面场景** 回到 Boot。

**怎么改**：
- 改哪一关的地图，就打开哪个场景用 Tile Palette 刷，Play 时自动生效
- 新加一关：复制一个 Dungeon 场景改名字 → 场景里 `Level/CityMap` 这类对象换名不影响，**关键是 `MapLayerView.kind` 要选对**（City / Dungeon1~6）→ 加到 Build Settings → 改 `SceneFlow` 的 `dungeonScenePrefix` 或扩展映射
- 重建全部场景：菜单 **Lian ▸ 3. 拆分场景（Boot + Game + 六个结界）**（会覆盖手刷改动）


## 十三、已知限制

- 占位美术全部是纯色方块，无正式素材
- 无音效 / BGM
- Edit 模式截图时 Canvas 临时切 ScreenSpaceCamera 并换 UI 层，仅供出图，不影响运行时
- 玩家/人偶的位置由 C 逻辑驱动，场景里拖位置只在运行时之前有效；要改初始位置改地图上的出生点瓦片

---

## 十三、版本控制

仓库同时推送到两个远程：

| 远程 | 地址 |
|---|---|
| `origin` | https://github.com/CyclonMinatuo/Lian |
| `gitee` | https://gitee.com/MINATUO/lian |

一条命令双推：

```bash
bash push.sh          # 推 main
bash push.sh 分支名    # 推其他分支
```

脚本会自动选链路：GitHub 先试直连、失败再走本机代理 `127.0.0.1:7890`；Gitee 走直连。

单独推某一个：

```bash
git push origin main   # 只推 GitHub
git push gitee main    # 只推 Gitee
```

凭据用 Windows 凭据管理器（仓库已配 `credential.helper=wincred`），不需要每次输 token。

`Library/`、`Temp/`、`Logs/`、`UserSettings/` 已在 `.gitignore` 排除，提交体积约 4M。
