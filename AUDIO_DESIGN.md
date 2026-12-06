# 《殓》音乐与音效设计

> 目标平台：PC（itch.io 发布）。全部资源按「可被替换」设计——先程序化生成占位，美术/音频到位后直接换文件，不改代码。

---

## 一、听觉定位

游戏是**雨夜、黑色、孤独**的。殓者一个人走在桥上，进结界，打木偶，回来。

所以声音两条腿走路：

- **环境层**永远有东西在响（雨、风、低频嗡鸣）——世界不会安静，安静等于死了
- **打击层**必须干、短、硬——木偶是木头做的，声音要像敲木头，不能像打肉

**一条硬规则：不要用合成器做"恐怖音效"。** 尖叫、怪叫、失真高频全部禁用。恐怖来自"该有声音的地方没有声音"，不是来自怪叫。

---

## 二、音乐（BGM）

| 文件 | 场景 | 风格 | 时长 | 循环 |
|---|---|---|---|---|
| `bgm_city.ogg` | 表世界·桥 | 雨声底 + 单音钢琴 + 低音 pad，速度约 60 BPM，极简 | 90–120s | 无缝 |
| `bgm_dungeon.ogg` | 六个结界 | 低频 drone（40–60Hz）+ 心跳脉冲 + 稀疏的不协和音 | 60–90s | 无缝 |
| `bgm_boss.ogg` | 钟楼（第 6 关） | 在 dungeon 基础上加快心跳、加入金属摩擦与低频鼓点 | 45–60s | 无缝 |
| `bgm_ending.ogg` | 结局画面 | 钢琴独奏，一句旋律重复三次，每次更轻 | 60s | 不循环，播完停在静音 |

**实现要点**

- 用 `AudioSource.loop = true` + 精确循环点（OGG 的 loop 点在导入设置里设，不要靠代码重播）
- BGM 与 BGM 之间切换用 0.6s 交叉淡入淡出（两个 AudioSource 交替）
- 进 BOSS 关时 `bgm_dungeon` → `bgm_boss`，用 1.2s 交叉

---

## 三、环境音（Ambience）

| 文件 | 场景 | 说明 |
|---|---|---|
| `amb_rain.ogg` | 表世界 | 中雨，不要打雷，不要水滴特写 |
| `amb_wind.ogg` | 结界 | 空腔里的低频风，带轻微金属谐振 |
| `amb_void.ogg` | BOSS 阶段 2 之后 | 极低频 + 偶发的纸片摩擦声 |

环境音与 BGM 是两条独立轨道，音量分别可调。

---

## 四、音效（SFX）

### 战斗

| 文件 | 触发 | 音色 | 时长 |
|---|---|---|---|
| `sfx_light_swing.wav` | 轻击出手 | 短促破风，高频为主 | 0.12s |
| `sfx_heavy_swing.wav` | 重击出手 | 更沉的风声，带一点低频 | 0.22s |
| `sfx_hit_wood.wav` | 命中木偶 | 木头撞击：脆 + 短衰减 | 0.15s |
| `sfx_hit_player.wav` | 玩家受伤 | 闷响 + 短促气声 | 0.25s |
| `sfx_dodge.wav` | 闪避 | 布料摩擦 + 风 | 0.18s |
| `sfx_parry.wav` | 成功弹反 | 金属"叮" + 高频火花，尾音 0.5s | 0.6s |
| `sfx_rewind.wav` | 主动/被动回溯 | 低频上扫 + 磁带倒放质感 | 0.9s |
| `sfx_death.wav` | 力竭 | 心跳停止 + 长衰减 | 2.0s |

### 关卡

| 文件 | 触发 | 音色 | 时长 |
|---|---|---|---|
| `sfx_gate_enter.wav` | 进入结界 | 低频涌起 + 空气被撕开 | 1.2s |
| `sfx_gate_exit.wav` | 离开结界 | 风声掠走 + 一声吸气 | 0.9s |
| `sfx_clue.wav` | 拾取日志碎片 | 清脆铃（单音，不旋律化） | 0.8s |
| `sfx_cleared.wav` | 结界清剿完成 | 低频舒展 + 极轻的和声 | 1.5s |
| `sfx_boss_phase.wav` | BOSS 阶段切换 | 低频震动 + 撕裂 | 0.8s |
| `sfx_boss_teleport.wav` | BOSS 传送 | 白噪闪 + 反向衰减 | 0.4s |

### UI / 剧情

| 文件 | 触发 | 音色 | 时长 |
|---|---|---|---|
| `sfx_dialog_blip.wav` | 对话翻页 | 极轻的木质点击 | 0.06s |
| `sfx_choose.wav` | 选择选项 | 同上，音高略高 | 0.1s |
| `sfx_title_start.wav` | 标题按任意键 | 一声低沉的钟 | 1.5s |
| `sfx_ending_hit.wav` | 结局文字逐行出现 | 每行一个极轻的钢琴单音 | 0.5s |

---

## 五、混音

| 轨道 | 目标音量 | 说明 |
|---|---|---|
| BGM | -18 dB | 对话打开时降到 -26 dB（0.3s 内） |
| Ambience | -22 dB | 常驻，不随剧情变化 |
| SFX | -8 dB（基准） | 单次播放，最多 8 个同时 |

- **优先级**：弹反 > 受伤 > 命中 > 挥空 > UI。超过 8 个实例时丢最低优先级。
- **打击感**：命中木偶的 SFX 加 ±5% 随机音高，避免重复感。
- **对话**：每行文字出现时播 `sfx_dialog_blip`，但**只在前 3 个字**播一次（不是逐字），否则嘈杂。

---

## 六、资源规格

- SFX：44.1kHz / 16bit / **单声道** WAV（Unity 里设 `Force To Mono`）
- BGM / Ambience：44.1kHz / **OGG Vorbis**（质量 0.6 左右），Unity 设 `Streaming` 加载
- 全部资源放 `Assets/Audio/`，按 `BGM/`、`SFX/`、`Ambience/` 分目录
- 命名与上面表格完全一致，代码按名字加载

---

## 七、程序化占位（当前阶段）

在真人音频到位前，用 Python 合成占位音效，保证：

1. 每个触发点都有反馈（不然玩家以为游戏没声音）
2. 音色方向大致正确（木头是木头、金属是金属）
3. 文件可以直接被真资源替换（同名同规格）

生成脚本：`_tmp/lian-audio/gen_sfx.py`，产物 `Assets/Audio/SFX/*.wav`。

---

## 八、代码接入（待实现）

```
Assets/Scripts/Audio/
  AudioManager.cs      // 单例：PlaySfx(name)、PlayBgm(name)、SetDucked(bool)
  AudioEventDetector.cs // 每帧对比 LianSnapshot，检测状态变化并触发事件
```

**检测规则**（基于 snapshot 差值，不改 C 层）：

| 变化 | 触发 |
|---|---|
| `Hp` 下降 | `sfx_hit_player` |
| `DollHp[i]` 下降 | `sfx_hit_wood` |
| `PDodge`（PAct=ST_DODGE 首帧） | `sfx_dodge` |
| `PParry`（PAct=ST_PARRY 首帧） | `sfx_parry` |
| `PRewinds` 增加 | `sfx_rewind` |
| `State` 2→1 且 Hp 满 | `sfx_gate_exit` |
| `State` 1→2 | `sfx_gate_enter` |
| `DgClearedFlags` 0→1 | `sfx_cleared` |
| `ClueCount` 增加 | `sfx_clue` |
| `DlgActive` true→false | `sfx_dialog_blip` |
| `DollKind==4` 的 `DollHp` 跨过 173/87 | `sfx_boss_phase` |

---

*最后更新：随实现推进补充。*
