# 协作说明

《殓》Unity 重制版 —— 团队协作与权限配置。

## 仓库

| 远程 | 地址 | 说明 |
|---|---|---|
| GitHub | https://github.com/CyclonMinatuo/Lian | 主仓库（public） |
| Gitee | https://gitee.com/MINATUO/lian | 国内镜像，同一份历史 |

两个远程内容完全一致，推送用 `bash push.sh` 一次推两边。

## 拿到修改权限的两种方式

### 方式 A：成为仓库协作者（推荐给项目组成员）

**能直接 push 到主仓库**，适合固定团队。

GitHub 加人（仓库 owner 操作）：
1. 打开 https://github.com/CyclonMinatuo/Lian/settings/access
2. **Add people** → 输入对方 GitHub 用户名或邮箱
3. 角色选 **Write**（能 push）
4. 对方接受邮件邀请

需要对方的 **GitHub 用户名**（不是邮箱也行，但用户名最稳）。免费账号协作者数量不限。

Gitee 加人（owner 操作）：
1. 打开 https://gitee.com/MINATUO/lian/settings/members
2. **添加成员** → 输入对方 Gitee 用户名
3. 角色选 **开发者**（能 push，不能改仓库设置）
4. **注意：Gitee 免费版单个仓库成员上限 5 人**（含创建者），超过要升级付费版

### 方式 B：Fork + Pull Request（推荐给外部贡献者）

**不给写权限**，对方 fork 后提 PR，由 owner 合并。

GitHub：
1. 对方点仓库右上角 **Fork**
2. 在自己的 fork 上改完 → **Contribute → Open pull request**
3. owner 在 **Pull requests** 里 review 后 merge

Gitee 同样支持 Fork + Pull Request（页面叫「Pull Requests」）。

适合：临时帮忙、外部美术、不确定是否长期参与的人。

## 对方首次怎么拉

```bash
git clone https://github.com/CyclonMinatuo/Lian.git
cd Lian
```

国内网络慢就拉 Gitee：

```bash
git clone https://gitee.com/MINATUO/lian.git
```

拉下来后：
- 用 **Unity 2022.3.62f3c1** 打开工程根目录（`ProjectVersion.txt` 会校验版本）
- 首次打开会导入资源，约 1~3 分钟
- 双击 `Assets/Scenes/Boot.unity` 后按 Play 就能跑

## 日常提交流程

```bash
git add 具体文件              # 不要用 git add -A（本仓库根目录有 Windows 保留名 CON）
git commit -m "说明这次改了什么"
bash push.sh                  # 同时推 GitHub 和 Gitee
```

**为什么不能用 `git add -A`**：工程根有个 Windows 保留设备名 `CON`，`git add -A` 会报 `fatal: unable to stat 'CON'`。已在 `.gitignore` 里屏蔽，但 `-A` 仍可能踩到，养成显式列文件名的习惯。

单独推某一个：

```bash
git push origin main   # 只推 GitHub
git push gitee main    # 只推 Gitee
```

## Unity 项目协作四条纪律

### 1. `.meta` 文件必须一起提交

Unity 给每个资源生成 `.meta`，里面存的是 GUID——场景和预制体靠它找资源。

**漏提交 `.meta` = 别人拉下来引用全丢**。提交时确认 `git status` 里 `.meta` 和资源文件成对出现。

### 2. 同一场景不要两个人同时改

`.unity` 场景是 YAML 文本，两人同时改几乎必冲突，而且冲突**没法靠 git 合并**（要手工比对 GUID）。

分工建议：
- 美术 / 策划：只改 `Assets/Scenes/Game.unity`、`Dungeon1~3.unity` 里的 Tilemap 与 UI
- 程序：只改 `Assets/Scripts/`、`Assets/Editor/`、`Native/`
- 谁要改场景，先在群里说一声，改完立刻推

### 3. 二进制资源冲突就用「后改的覆盖」

图片、音频、字体这些没法合并。冲突时直接选自己最新的那份，另一人重新同步。

### 4. 改完 C 逻辑要重编 DLL

`Native/lian.c` 改了之后，`Assets/Plugins/x86_64/lian64d.dll` 必须重新编译并一起提交，否则别人拉下来跑的还是旧逻辑。

编译命令见 `README.md`「重编逻辑层」一节。

## 分支策略（按团队规模选）

**3 人以内、6 天冲刺**：直接推 `main`，靠「谁改哪个目录」避免冲突。

**人多了**：

```bash
git checkout -b feat/主角动画
# 改完
git add ...
git commit -m "..."
git push origin feat/主角动画
# 然后在 GitHub 上开 PR，owner review 后合并
```

## 需要谁做什么

| 角色 | 该拿的权限 | 能改什么 |
|---|---|---|
| 程序 | GitHub/Gitee 协作者（Write） | `Assets/Scripts`、`Assets/Editor`、`Native`、`Assets/Plugins` |
| 美术 | 协作者（Write） | `Assets/Art`（图、tileset、动画帧） |
| 策划 | 协作者（Write） | `Assets/Config/LianParams.asset`、场景里的 Tilemap 与 UI 文字 |
| 外部临时帮忙 | Fork（不给写权限） | 自己的 fork，提 PR |
