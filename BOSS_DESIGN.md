# 最终 BOSS「遗忘」形象设计

> 对应逻辑：`DK_FORGET`，血量 260，三阶段（召唤 → 八向弹幕 → 传送四向弹）
> 出场：第三个结界「里世界 · 天台结界」
> 设计定位：整个游戏的终点，也是「殓者」这行的反面——殓是送走，遗忘是抹掉。

---

## 一、一句话

**一件被撑起来的丧服，里面是空的。**

不是怪物，是一个「本该装着人、但人被忘了」的壳。

## 二、视觉母题

| 母题 | 表现 | 为什么 |
|---|---|---|
| 纸扎 / 丧服 | 灰白粗布、下摆碎成纸条、袖口空荡 | 游戏讲的是入殓，BOSS 就该是「丧」的极致 |
| 镂空 | 胸口到腹部是一个黑洞，能看到灰在飘 | 被遗忘的部分 = 空 |
| 无脸 | 脸的位置是一块被擦掉的椭圆，边缘像素在抖 | 「谁」被忘了，脸最先消失 |
| 多手 | 背后伸出 4~6 只细长木手（和敌人同款关节） | 抓取记忆；也呼应人偶一族的「同源」 |
| 暗金符 | 袖口挂两片招魂幡，上面是暗金符文 | 全游戏唯一的金色，代表「仪式」而非「生命」 |
| 纸灰 | 轮廓周围一直有白色像素点在向上飘散 | 身体正在持续被抹掉 |

## 三、配色

| 部位 | 色值 | 说明 |
|---|---|---|
| 丧布主色 | `#E4E0D6` | 灰白，比纯白脏，像烧过的纸 |
| 丧布阴影 | `#8C877C` | 褶子与内侧 |
| 内腔 | `#1A1A20` | 比背景更黑的洞 |
| 轮廓线 | `#2A2A30` | 1px 深色描边（和其他素材一致） |
| 符 / 眼 | `#C9A227` | 暗金，只在两处出现：幡上符文、脸中央两个小点 |
| 纸灰粒子 | `#FFFFFF` 半透明 | 向上飘，带一点噪点抖动 |

**关键取舍**：其他三个敌人是彩色的（红 / 蓝 / 绿）。BOSS **必须是无色的**——因为「遗忘」不带情绪，它只是把颜色拿走。

## 四、三阶段的外观推进

同一套素材分三段做，战斗中按阶段切换（也可以只做第一段，二三段用染色 + 缩放 + 粒子糊过去）。

### 阶段 0（血量 260 → 173）
- 完整人形，略驼背，低着头
- 双手垂在身侧，袖口很长，看不见手
- 丧服完整，只有下摆碎纸
- 脸：一块平滑的灰白椭圆，中央两个暗金小点（远看像闭着的眼）
- 站位感：像守灵的老人

### 阶段 1（173 → 87）
- 丧服从胸口裂开，裂口内是黑洞
- 背后伸出 6 只细长木手，关节处有绳结
- 脸：椭圆开始碎裂，露出下面的黑
- 纸灰变多，脚下堆一层

### 阶段 2（87 → 0）
- 丧服彻底散成纸片，只剩一个**半透明的人形轮廓**
- 轮廓内部是旋转的黑色像素漩涡
- 头的位置：一个旋转的黑色球，边缘有白色噪点
- 移动时留下纸灰拖尾（对应「随机传送」）

> 传送这个机制在视觉上怎么解释：它不是瞬移，是**被擦掉后在新位置重新画出来**。
> 所以传送时先闪一层白噪点，再消失，再在新位置从纸灰里重组成形。

## 五、规格

| 项 | 值 | 说明 |
|---|---|---|
| 显示高度 | **4.2 格** | 玩家 2.07 格，约两倍高；40×16 结界里够压迫 |
| 单帧画布 | 约 520×980 px（阶段 0） | 与敌人素材同 PPU 逻辑（`height / 2.069`） |
| 待机帧数 | 6 帧 | 缓慢晃动 + 噪点闪烁，4 帧会显得规律 |
| 朝向 | 只需**正面**（朝下） | BOSS 不转向，永远面对着玩家 |
| 背景 | 透明（生成时用纯色底，切图去底） | 建议纯深灰或纯白，不要渐变 |
| 描边 | 1px 深色 `#2A2A30` | 与敌人素材一致 |

## 六、生图提示词

### 主提示词（英文，直接复制）

```
pixel art boss sprite, single character, full body, front facing, centered,
a tall hollow funeral effigy, roughly twice the height of a normal character,
wearing a worn ash-white burial shroud with tattered paper-strip hem,
the robe is empty inside — from chest to belly a deep black void where the body
should be, faint white dust drifting inside the void,
no face: a smooth blank oval of erased pale static with two tiny dim-gold dots,
two thin tattered talisman strips hanging from the sleeves with dim gold runes,
four long thin jointed wooden puppet arms emerging from behind the shoulders,
bare wooden puppet feet, ash particles floating upward around the silhouette,
muted desaturated palette: ash white #E4E0D6, ink black #1A1A20, dim gold #C9A227,
16-bit pixel art, clean 1px dark outline, chinese paper-effigy / funeral motif,
oppressive and quiet, standing still, no weapon
```

### 负向提示词

```
text, watermark, signature, ui, hud, frame, border,
multiple characters, background scenery, floor, shadow grounding,
bright saturated colors, rainbow, neon,
cute chibi proportions, big head small body, toy-like,
smooth gradient, blur, anti-aliasing, 3d render, photorealistic, painterly
```

### 阶段 2 的追加描述（同一主体，替换身体部分）

```
the shroud is torn apart into floating paper scraps,
only a translucent humanoid silhouette remains,
the interior is a slowly rotating vortex of black pixels,
the head is a spinning black sphere with white pixel noise around its edge,
trailing ash behind it
```

## 七、出图建议

1. **先只出 1 帧**（阶段 0 的正面），确认比例和气质对不对，再出 6 帧。
2. 6 帧不要指望 AI 一次出得一致——建议第一帧定稿后，用「参考图 + 只改姿态」的方式逐帧出，或者按 `_tmp/lian-art/` 里切敌人帧的同一套脚本处理。
3. 一次出多帧时，**排成一行 6 格**，格与格之间留纯色空隙 ≥40px，方便按列投影切。
4. 背景用**单一纯色**（深灰 `#313038` 或纯白），别用渐变或有纹理的底，否则去底会留边。

## 八、落地到工程

切好的帧放 `Assets/Art/Sprites/Boss/`，然后：

- 复用 `DollView` 的帧机制（BOSS 的 `DollKind = 4`，在 `FramesFor` 里加 `bossFrames` 分支）
- 三阶段切换：`EntityView.UpdateDolls` 里按 `DollHp / DollHpMax` 的比例选帧组
- 传送特效：`LianSnapshot` 里已有 `DollT`（AI 计时器）和 `DollAi`（状态），阶段 2 传送时 `DollAi` 会短暂为 99（硬直），可以在那几帧叠白噪点

> 这一步等素材到位再做，先确认形象。
