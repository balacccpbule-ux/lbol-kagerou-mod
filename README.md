# 今泉影狼角色模组 · Imaizumi Kagerou Character Mod (LBoL)

[Touhou: Lost Branch of Legend (东方光耀夜)](https://store.steampowered.com/app/1140150/) 可玩角色模组——添加来自《东方辉针城》的竹林狼女 **今泉影狼（Imaizumi Kagerou）**。

- **Steam 创意工坊 / Steam Workshop**: [https://steamcommunity.com/sharedfiles/filedetails/?id=3825457255](https://steamcommunity.com/sharedfiles/filedetails/?id=3825457255)
- **当前版本 / Current Version**: `0.4.98`
- **适配环境 / Target Game**: LBoL `1.8.1` + Entity Sideloader `1.2.1`（可选兼容 `LBOLMP` 联机）
- **支持语言 / Languages**: 简体中文 (`zh-Hans`) · 繁體中文 (`zh-Hant`) · English (`en`) · 日本語 (`ja`) · 한국어 (`ko`)

---

## 自动出牌与放逐速度 / Auto-play & exile speed

在 **设置 → 游戏偏好** 中选择原速、高速（默认）或极速。只调整影狼的自动出牌与自动放逐演出。手动操作和游戏全局倍速不变。

Under **Settings → Gameplay → Kagerou auto-play & exile speed**, choose Normal, Fast (default), or Turbo. This setting only changes Kagerou’s automatic card animations. Manual actions and global game speed stay the same.

## 核心特色 / Features

- **双机玩法 / Dual-Spec Loadouts**
  - **Type A（野性机 · 红蓝）**：以**野性**积累与**狼化**爆发为核心，配合《狼毛》管理、放逐联动、召唤刻印与高爆发多段攻击。
  - **Type B（月相机 · 蓝红）**：以**八相轮转**与**转月／光影变换**为核心，搭配实时月相轮盘预告、灵光附魔与高阶月相成长。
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
├── Localization/               # 五语本地化 YAML（zh-Hans / zh-Hant / en / ja / ko）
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

### 卡表与五语预检 / Preflight Checks

```bash
python Tools/generate_card_catalog.py --check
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
