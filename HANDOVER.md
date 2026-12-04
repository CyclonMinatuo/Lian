# 《殓》Unity 工程 · 接手须知

> 这是 C 控制台游戏《殓》的 Unity 重制版。
> 核心玩法逻辑用纯 C 写成 DLL，Unity 只负责输入、渲染、UI。
> 地形已经在场景里用 Tilemap 摆好，可以直接用 Tile Palette 刷。

## 1. 环境

| 项 | 版本 |
|---|---|
| Unity | **2022.3.62f3c1**（带 Windows Build Support） |
| 渲染管线 | Built-in（无需 URP） |
| C 编译器 | w64devkit（gcc 16.2），仅重新编译 DLL 时需要 |

## 2. 第一次打开

1. Unity Hub → Add → 选 `Lian` 目录（有 `Assets/ProjectSettings/Packages` 这层）
2. 用 2022.3.62f3c1 打开
3. 编辑器会自动打开 `Assets/Scenes/Boot.unity`（开始界面）
4. 点 ▶ Play → 显示标题 → 按任意键进入表世界

如果没自动打开，菜单 **Lian ▸ 9. 打开开始界面场景**。

## 3. 目录结构

```
Lian/
├─ Assets/
│  ├─ Scenes/          Boot（常驻层）Game（表世界）Dungeon1~3（结界）
│  ├─ Scripts/
│  │  ├─ Core/         LianNative.cs（P/Invoke）GameLoop.cs LianParams.cs LianParamsAsset.cs
│  │  ├─ View/         MapView EntityView PlayerView SceneFlow CameraView 及各视图组件
│  │  └─ Level/        LevelTile（瓦片→字符）DefaultMaps（初始地图）
│  ├─ Editor/          各种菜单构建工具（Lian 菜单）
│  ├─ Art/Tiles/       16 种地形瓦片 .asset
│  ├─ Art/Sprites/     占位贴图
│  ├─ Config/          LianParams.asset（全部数值）
│  └─ Plugins/x86_64/  lian64d.dll（C 逻辑层）
├─ Native/             lian.c / lian.h（**玩法逻辑全在这里**）+ C 测试
├─ HANDOVER.md         本文件
└─ README.md           详细说明
```

## 4. 场景结构

| 场景 | 内容 |
|---|---|
| `Boot.unity` | 相机、Canvas（HUD/对话框/标题）、Game（GameBootstrap+SceneFlow）、GameLoop、Entities（玩家/人偶/弹幕）——**常驻不卸载** |
| `Game.unity` | 表世界地图（Grid + Tilemap） |
| `Dungeon1~3.unity` | 三个结界地图 |

运行时由 `SceneFlow` 根据游戏状态自动 additive 加载/卸载。

## 5. 常用修改

### 改数值（血量/伤害/消耗/移速/AI 参数…）

双击 `Assets/Config/LianParams.asset`，Inspector 里所有字段都带中文 tooltip。
改完 Play 立即生效，运行时改也生效。右键 Reset 恢复默认。

玩家移速也可以在 `Entities/Player` 的 **PlayerView** 组件上改（`Move Every` / `Move Steps`），两边同步。

### 改地图

1. 打开对应场景（如 `Game.unity`）
2. `Window ▸ 2D ▸ Tile Palette`，把 `Assets/Art/Tiles` 里的瓦片拖进调色板
3. 直接在 Scene 视图里刷
4. Play → 逻辑层会重新读 Tilemap 数据

**关键**：每个瓦片的 `symbol` 字段决定它是什么（`#` 墙、`.` 地面、`1/2/3` 结界点位、`P` 出生点、`E` 出口、`C` 日志碎片、`b/r/s/f/S/B` 人偶）。
换颜色的同时不要改 symbol，否则逻辑会变。

### 改实体外观

`Entities` 下每个对象都是普通 SpriteRenderer，直接拖图、改颜色、改缩放、改 Sorting Order。

### 改 UI

`Canvas` 下的所有 Text/Image 都是场景对象，直接改文字、字号、位置、颜色。

## 6. 重新编译 C DLL（改玩法逻辑时）

```bash
export TEMP="<可写临时目录>"; export TMP="$TEMP"
<w64devkit>/bin/gcc -O2 -shared -static-libgcc -o lian64d.dll Native/lian.c
cp lian64d.dll Assets/Plugins/x86_64/
```

- 必须用 gcc（MinGW），MSVC 不行（代码用了 `__declspec(dllexport)` + C99）
- 如果 dll 被 Unity 占用（`Device or resource busy`），先在 Unity 里关闭 Play 模式，或把 DLL 改名并同步改 `Assets/Scripts/Core/LianNative.cs` 顶部的 `DLL` 常量
- 编译后 `Lian_SnapshotSize()` 与 C# 的 `LianSnapshot` 大小必须一致，`NativeCheck` 会检查

## 7. 场景重建工具（菜单 Lian）

| 菜单 | 作用 |
|---|---|
| `0. 生成占位贴图资产` | 重建 Block.png / Circle.png |
| `2. 生成 Tilemap 关卡场景` | 旧版单场景构建器（会重建 Legacy_Game.unity，仅作对比） |
| `3. 拆分场景（Boot + Game + 三个结界）` | **重建全部主场景**（会覆盖手刷改动） |
| `7. 自检 Native 快照` | 校验 DLL 与 C# 结构体一致 |
| `8. 验证地图导入` | 打印 Tilemap → C 逻辑层的地图数据 |
| `9. 打开开始界面场景` | 快速回到 Boot |

## 8. 已知限制

- 人偶/弹幕是场景里预摆的对象池（10 + 32），超过这个数量的地图需要改 `MAX_DOLLS` / `MAX_PROJ` 并重编译
- 游戏用固定 45ms 逻辑帧，与渲染帧解耦
- 占位美术是程序生成的纯色方块，换真美术只需替换 Sprite

## 9. 逻辑层接口速查

`Native/lian.h` 是唯一契约：

```c
Lian_Init() / Lian_Tick(key, keySpecial) / Lian_Advance() / Lian_Choose(sel)
Lian_FillSnapshot(LianSnapshot*) / Lian_SnapshotSize()
Lian_GetParams / Lian_SetParams / Lian_DefaultParams / Lian_ParamsSize
Lian_LoadCity(flat, w, h) / Lian_LoadDungeon(idx, flat, w, h) / Lian_ReloadDungeon()
```

改结构体字段后，`LianNative.cs` 里的 `LianSnapshot` / `LianParams` 必须同步，否则数据错位。
