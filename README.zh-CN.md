# SilverPines-RoomClear

[English](README.md) | 简体中文

**《银松镇》（Silver Pines）低剧透地图探索辅助 MOD。**

灵感来自《生化危机2 重制版》的地图房间变色机制。**SilverPines-RoomClear** 会为已探索的地图区域叠加柔和底色，让你一眼看清哪里已经搜完、哪里还有遗漏——同时不标位置、不剧透谜题，尽量保留原版探索乐趣。

> **版本：** [v2.0.3](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/tag/v2.0.3) · [下载安装包](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/download/v2.0.3/SilverPines-RoomClear-2.0.3.zip) · [源码包](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/download/v2.0.3/SilverPines-RoomClear-2.0.3-source.zip) · [SHA256 清单](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/download/v2.0.3/manifest.json) · [GitHub 仓库](https://github.com/ShiinaWhite/SilverPines-RoomClear) · [安装说明](docs/INSTALL.md)

**2.0.3 更新：** 完善下水道阀门、诊所纪念品及地下区域的收集状态判定，解决遗留判定阻断，修复公寓地下洗衣房后部染色，并加强库存与存档生命周期的一致性保护。保留既有功能、配置及性能优化，已通过玩家最终实机验收。

感谢 SilverPinesPlus 作者 wrekklol 提供的相关问题线索。本版本修复基于 RoomClear 自身独立调查及实现。

---

## 效果预览

![RoomClear 郊外实机地图](docs/images/outskirts.png)

玩家提供的原始实机截图。

---

## 地图颜色说明

| 颜色 | 默认色值 | 含义 |
| --- | --- | --- |
| **红色** | `#DB757AFF`（淡红） | 该区域仍有当前适用的未完成探索内容。 |
| **蓝色** | `#6EABE0FF`（淡蓝） | 该区域当前适用的已启用探索内容均已完成。 |
| **原色** | 保持原样 | 尚未探索；或缺少可靠判定依据；或启动后台校验尚未完成；或游戏文件版本不匹配。 |

> 区域变**蓝**只表示**当前阶段适用的**探索内容已清完，不代表剧情结束。随着流程推进，如果后续新增了可收集物、机关或互动目标，区域仍可能重新变红。

---

## 核心特性

### 三类追踪范围

- **有限物品收集：** 不仅涵盖场景中直接摆放的物品，也支持经验证的容器奖励、隐藏收集物、一次性互动奖励与永久属性升级等（不计入无限补给点及不可触及的背景物件）。
- **永久通行机关解锁**（可开关）：可永久打开的门锁、捷径及其他通行障碍。
- **特殊探索互动目标**（可开关）：在游戏内实际发现后的特殊探索互动点（不包含普通环境线索、可重复对话、补给设施及结局触发点）。

### 低剧透与轻量体验

- **不破坏原版玩法：** 不提示物品具体位置、谜题解法或剧情步骤；不新增地图标记、不改动原版图标，也不修改任何玩家存档。
- **轻量化刷新设计：** 启动游戏后在后台校验资源，地图颜色按需刷新，旨在避免首次打开地图时出现明显卡顿。若刚进游戏就立刻开图，区域可能会短暂保持原色，校验完成后会自动更新。

---

## 支持版本与依赖

- **游戏本体：**《银松镇》（*Silver Pines*）Windows x64 Steam 版，已验证基线为 App `2333000` / Build `26489514`（`Unity 6000.3.15f1`，IL2CPP）
- **前置框架：** **BepInEx 6（Unity IL2CPP x64）**，已验证版本为 `6.0.0-be.788`

无法保证兼容未来的所有游戏更新。在插件仍能正常加载的前提下，若官方更新改动了底层文件，受影响的区域（或整张地图）会回退为原版样式，避免显示误导性颜色。

---

## 安装与卸载

### 安装

1. 退出《银松镇》。
2. 安装 **BepInEx 6（Unity IL2CPP x64）** 至游戏根目录，先启动一次游戏再退出以完成初始化。
3. 将 [SilverPines-RoomClear-2.0.3.zip](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/download/v2.0.3/SilverPines-RoomClear-2.0.3.zip) 解压至游戏根目录，保留包内 `BepInEx/` 目录结构。DLL 应位于：
   ```text
   <游戏根目录>/BepInEx/plugins/SilverPines.RoomClear/SilverPines.RoomClear.dll
   ```
4. 启动游戏并打开地图，确认已探索区域正常上色。

*升级说明：* 建议先备份旧版 DLL 与配置文件，并保留原有的 `silverpines.roomclear.cfg` 以沿用个人设置。

### 卸载

退出游戏后删除 `BepInEx/plugins/SilverPines.RoomClear/SilverPines.RoomClear.dll`（可选一并删除 `BepInEx/config/silverpines.roomclear.cfg`）。不会影响玩家存档。

---

## 配置说明

首次运行后会自动生成 `BepInEx/config/silverpines.roomclear.cfg`。直接编辑保存后，**重启游戏生效**。

| 配置项 | 默认值 | 说明 |
| --- | --- | --- |
| `General.Enabled` | `true` | 地图染色总开关。 |
| `General.IncludePermanentAccessUnlocks` | `true` | 是否将永久通行机关解锁计入完成状态。 |
| `General.IncludeSpecialExplorationObjectives` | `true` | 是否将已发现的特殊探索互动目标计入完成状态。 |
| `General.DebugLogging` | `false` | 在 BepInEx 日志中输出诊断信息，便于排查问题。 |
| `Colors.Remaining` | `DB757AFF` | 未完成区域颜色（`RRGGBBAA` 或 `RRGGBB` 十六进制）。 |
| `Colors.Complete` | `6EABE0FF` | 已完成区域颜色（`RRGGBBAA` 或 `RRGGBB` 十六进制）。 |
| `Colors.Strength` | `0.55` | 染色与原版底色的混合强度（`0.0`～`1.0`）。 |

### 四种探索模式

两个范围开关彼此独立，可按习惯组合（配色和强度也可自由修改，例如调整为更适合色觉障碍的方案）：

| 探索模式 | `IncludePermanentAccessUnlocks` | `IncludeSpecialExplorationObjectives` | 追踪范围 |
| --- | :---: | :---: | --- |
| **完整探索**（默认） | `true` | `true` | 有限物品 + 永久通行 + 特殊探索 |
| **收集 + 通行** | `true` | `false` | 有限物品 + 永久通行 |
| **收集 + 特殊探索** | `false` | `true` | 有限物品 + 特殊探索 |
| **纯物品收集** | `false` | `false` | 仅有限物品收集 |

---

## 已知限制

- **保守判定，不宣称 100% 覆盖：** 并非所有动态掉落、复杂剧情事件或边界情况都已纳入。遇到无法可靠确认的状态时，MOD 会宁可保持原色，也不盲目染蓝。
- **不修改原版图标：** 仅控制区域底色，不改动或修复游戏原生地图图标的表现。
- **其他 MOD 共存：** 与其他 MOD（尤其是涉及地图 UI 的 MOD）同时使用的兼容性尚未穷举测试。

---

## 问题反馈

请通过 [GitHub Issues](https://github.com/ShiinaWhite/SilverPines-RoomClear/issues) 反馈，并参考[Bug 反馈模板](.github/ISSUE_TEMPLATE/bug_report.md)。

反馈异常时，建议尽量提供以下信息：

- MOD 版本、游戏 Steam Build、BepInEx 版本以及其他已安装 MOD
- `silverpines.roomclear.cfg` 中的开关配置
- 异常区域名称、当前剧情阶段与地图截图
- 预期表现、实际表现及简要复现步骤

不建议在公开 Issues 或社区帖子中直接上传完整存档或未经脱敏的日志；如排查确有需要，维护者会再请玩家通过适当的私下渠道提供相关材料。

---

## 许可证与免责声明

- **自编项目内容：** 采用 [MIT License](LICENSE)，Copyright (c) 2026 shiinaWhite，仅适用于本项目有权授权的内容，详见[第三方权利声明](THIRD-PARTY-NOTICES.md)。
- **游戏派生数据：** 不纳入本项目 MIT 授权，详见[数据分发与权利说明](docs/DISTRIBUTION.md)。

SilverPines-RoomClear 为非官方玩家自制 MOD，与《银松镇》（*Silver Pines*）的开发商及发行商无任何关联。游戏本体、Unity、BepInEx 及其他第三方材料的权利归各自权利人所有。


开发文档：[独立构建](docs/BUILD.md) · [配置](docs/CONFIGURATION.md) · [技术说明](docs/TECHNICAL.md) · [版本记录](CHANGELOG.md)。
