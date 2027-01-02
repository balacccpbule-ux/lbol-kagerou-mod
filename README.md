# 今泉影狼角色模组 · Imaizumi Kagerou Character Mod (LBoL)

[Touhou: Lost Branch of Legend (东方光耀夜)](https://store.steampowered.com/app/1140150/) 可玩角色模组——添加来自《东方辉针城》的竹林狼女 **今泉影狼（Imaizumi Kagerou）**。

- **Steam 创意工坊 / Steam Workshop**: [https://steamcommunity.com/sharedfiles/filedetails/?id=3825457255](https://steamcommunity.com/sharedfiles/filedetails/?id=3825457255)
- **当前版本 / Current Version**: `1.0.13`
- **适配环境 / Target Game**: LBoL `1.8.1` + Entity Sideloader `1.3.0`（可选兼容 `LBOLMP` 联机）
- **支持语言 / Languages**: 16 种语言（简体中文 · 繁體中文 · English · 日本語 · 한국어 · Русский · Español · Français · Deutsch · Português · Polski · Tiếng Việt · Italiano · Türkçe · Українська · Magyar）

---

## 自动出牌与放逐速度 / Auto-play & exile speed

在 **设置 → 游戏偏好** 中选择原速、高速（默认）或极速。只调整影狼的自动出牌与自动放逐演出。手动操作和游戏全局倍速不变。

Under **Settings → Gameplay → Kagerou auto-play & exile speed**, choose Normal, Fast (default), or Turbo. This setting only changes Kagerou’s automatic card animations. Manual actions and global game speed stay the same.

## 核心特色 / Features

- **双机玩法 / Dual-Spec Loadouts**
  - **A 机 · 野性**　两红两蓝一绿。积累野性，配合狼毛和放逐控制狼化时机。主动转月按落点获得暂得灵力、暂得火力或闪避，主动进入满月会狼化。
  - **B 机 · 月下群猎**　两红两蓝一黑。派遣红色狼影进攻，蓝色狼影留场防反。自然转月只移动月相，主动进入满月可狼化并获得彩色法力。每相可刻入一种月刻，《重月镜》可再增加一槽。
  - **Type A** builds Wildness for burst turns. **Type B** commands shadow wolves and inscribes the eight lunar phases. Send red wolves to attack and keep blue wolves ready to counter.
  - **升级到 1.0.0**　旧 B 机月相等级移除，不转换为月刻。建议先备份存档。联机双方使用相同版本。工坊版与独立试玩版使用相同 GUID，只启用其一。
  - **1.0.13 首战与连续战斗优化**　减少首次发牌和狼化卡顿，修复旧战斗和冒险引用的释放问题。卡牌数值不变。[更新说明](docs/1.0.13.zh-CN.md)
  - **1.0.12 群狼协力**　加强群狼配合与两张无色牌，更新能力图标和卡面说明。[更新说明](docs/1.0.12.zh-CN.md)
  - **1.0.11 无色与月相**　两机新增 8 张专属无色牌，恢复 5 张，全部配有独立新画。法力基础有灰色 C 才会出现在奖励和商店中。A 机保留野性，月相改为与 B 机相同的八相轮转。[更新说明](docs/1.0.11.zh-CN.md)
  - **1.0.11 Colorless Cards and Moon Phases**　Both loadouts can find 13 exclusive colorless cards once their mana base includes a gray C. Type A retains Wildness and uses the eight moon phases. Only active advances trigger the destination’s effect.
  - **1.0.10 牌池调整**　防御牌《伺机而动》改为黑色。暂时撤下 1.0.9 的五张无色牌，保留旧存档兼容。[更新说明](docs/1.0.10.zh-CN.md)
  - **1.0.9 月下新招**　双机新增 5 张影狼专属无色牌，调整『Triangle Fang』的永久移除概率，标明能力叠加限制，修正《狼群壮大》卡绘。[更新说明](docs/1.0.9.zh-CN.md)
  - **1.0.8 月下连招**　人形和狼化新增 22 种出牌动作，重绘《请求支援》。Thunderstore 版将联机适配合入主插件。[更新说明](docs/1.0.8.zh-CN.md)
  - **1.0.7 月下合击**　放慢人形与狼化动作，修复同伴误触发，调整爪击和狼影扑咬的衔接。[更新说明](docs/1.0.7.zh-CN.md)
  - **1.0.6 月下疾行**　A、B 机的人形与狼化形态加入战斗动作，保留静态立绘回退。[更新说明](docs/1.0.6.zh-CN.md)
  - **1.0.5 月下集结**　加强 B 机的群狼、防反与月刻配合，修正临时狼影离场时机和首次主动转月判定。[更新说明](docs/1.0.5.zh-CN.md)
  - **1.0.4 十六语动态词条与联机预览修复**　修复 11 种新增语言战斗动态悬停与单复数漏翻、英韩竖线误高亮、日韩《兽血沸腾》硬编码抽牌数，并补全联机队友预览同步（协议 v10 不变）。纯缺陷修复，无平衡改动。
  - [1.0.4 中文说明](docs/1.0.4.zh-CN.md) · [1.0.4 English release notes](docs/1.0.4.en.md)
  - **1.0.3 十六语扩展与平衡修复**　新增 11 种语言支持（累计 16 语），修复《无边月影》B 机满月奖励，调整狼毛/休息一下/织毛衣/我的伙伴与卡池费用。
  - [1.0.3 中文说明](docs/1.0.3.zh-CN.md) · [1.0.3 English release notes](docs/1.0.3.en.md)
  - **1.0.2 月下反扑**　B 机新增四张能力牌与独立卡绘。其他角色获得影狼的初始展品后也能使用野性或月相。
  - [1.0.2 更新说明](docs/1.0.2.zh-CN.md)
  - **1.0.1 月刻回响**　月刻·牙、月刻·归、月刻·明升级后获得回响。切换月相后，可用复制品将月刻刻入另一个月相。
  - [1.0.1 更新说明](docs/1.0.1.zh-CN.md) · [1.0.0 中文说明](docs/1.0.0.zh-CN.md) · [1.0.0 English release notes](docs/1.0.0.en.md)
- **草根妖怪同伴与专属事件 / Grassroots Companions & Encounters**
  - 收录《赤蛮奇》《若鹭姬》《风见幽香》及五位草根同伴（米斯蒂娅、多多良小伞、露米娅、梅蒂欣、莉格露），其中 6 张无专属机制依赖的纯原生同伴已加入跨角色兼容池。
  - 在深夜烧烤付清任一餐点后，有 50% 的机会遇到米斯蒂娅与响子的演出。可应邀合唱获得米斯蒂娅同伴牌，或保留用餐收益继续赶路。
  - 包含专属冒险事件《草根妖怪网络》《萤火夜行》，以及香霖堂、竹林劝架、因幡帝、小伞、针妙丸、深夜烧烤、夜间疾驰、奇异花园与鬼人正邪战前对白等原版事件扩展。
- **第一幕影狼首领 / Act 1 Boss Kagerou**
  - 其他角色游玩时可在第一幕首领候选中遭遇两阶段（人形／满月狼化）首领影狼，配有专属地图图标、符卡切入动画与 BGM。
- **终局狂暴打牌影狼首领 / Final Stage Mallet Champion Boss**
  - 影狼持有《万宝槌的余力》击败终局鬼人正邪后，结算标题变为「异变解决？」并自动保存本局牌库快照；后续单机游玩其他自机时，最终幕首领将替换为使用上次通关牌库作战的狂化影狼（含专属 BGM、意图出牌预告与场边实卡展示）。首次遭遇后永久解锁玉匣「静月退狼」，装备后可保持原版鬼人正邪。
- **联机兼容 / Optional Multiplayer Compatibility (`LBOLMP`)**
  - `Integration/MP/` 提供可选联机兼容桥接，支持队友手牌动态预览与联机独立平衡曲线。

---

## 项目结构 / Repository Layout

```text
├── KagerouPrototype.csproj     # 主模组工程 (.NET Standard 2.1)
├── modinfo.json                # 模组元数据与版本更新日志
├── icon.png                    # 工坊与游戏内模组图标
├── Source/                     # 角色、卡牌、机制、事件、Boss 与演出源码
├── Localization/               # 16 语本地化 YAML（原五语 + 11 种扩展语种）
├── Assets/                     # 精简验证后的正式美术与音效资源
├── Integration/MP/             # 可选 LBOLMP 联机兼容桥接工程
├── 设计/                        # 卡牌规格表（approved-cards.json）与文案/卡绘规范
└── Tools/                      # 卡表代码生成、五语文案预检与资源精简工具
```

---

## 本地构建 / Building from Source

需要 **.NET SDK 8.0+**（目标框架 `netstandard2.1`）以及正版《东方光耀夜》与工坊依赖（BepInEx、Entity Sideloader，联机桥接另需 LBOLMP）。

```powershell
# 构建主模组（按本机 Steam 路径替换 GameDir 与 WorkshopDir）
dotnet build KagerouPrototype.csproj -c Release `
  -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\LBoL" `
  -p:WorkshopDir="C:\Program Files (x86)\Steam\steamapps\workshop\content\1140150"

# 可选：构建联机兼容桥接
dotnet build Integration/MP/KagerouMpCompat.csproj -c Release `
  -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\LBoL" `
  -p:WorkshopDir="C:\Program Files (x86)\Steam\steamapps\workshop\content\1140150"
```

工坊版保留主插件与独立联机组件。构建 Thunderstore 单文件版时，在上方主模组构建命令末尾追加 `-p:KagerouSingleDll=true`，编译时需提供 LBOLMP。此模式直接编译 `Integration/MP` 下的桥接源码，只分发 `KagerouPrototype.dll` 和模组资源。单机玩家无需安装 LBOLMP。每个配置仅启用一个影狼版本。

仓库内的 Assets 已使用与 1.0.13 实测包相同的精简资源，可以直接构建。卡绘源文件和审图用的图片不随仓库分发。

### 卡表与多语预检 / Preflight Checks

```bash
python Tools/generate_card_catalog.py --check
python Tools/verify_star_pack.py
python Tools/verify_split_loadouts.py
python Tools/verify_card_rules_copy.py --root .
```

---

## 致谢与署名 / Credits

- **模组作者与主创 / Author**: Afires
- **特邀与原画师署名 / Featured Illustrators**: BigYorange、叁月夜、かぎのに、ぽろねぎ、Wool、DD 等（详见游戏内每张卡牌署名）
- **东方 Project 原作**: 上海爱丽丝幻乐团（ZUN）
- **《东方光耀夜》本体与 Mod 框架**: LBoL 开发团队、Entity Sideloader、BepInEx、Harmony、LBOLMP

---

## 开源协议 / License

本项目源码采用 [MIT License](LICENSE) 开源。东方 Project 相关角色与世界观版权归上海爱丽丝幻乐团所有；第三方画师绘制的卡绘与素材保留原画师署名与相关权利。
