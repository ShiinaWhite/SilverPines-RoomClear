# 已知问题及反馈

部分来源的可获取性、激活时序或持久记录尚未闭合；这些未知保留原色，或在已有可靠未完成义务的区域中潜伏。并非所有动态掉落、剧情阶段内容或复杂机关都已纳入。已探索区域变蓝不代表剧情结束，也不保证以后不会新增适用义务。

资源基线更新会触发兼容保护。2.0.0基于玩家已实机验收的1.9.2；三类探索义务、正常探索染色、首次开图改善及一次性NPC奖励修正已有玩家确认。2.0.0最终玩家实机验收已通过；全部回调边界和其他MOD组合未穷举，替身测试与离线回放不能代替未覆盖场景的实机验证。

反馈问题时，请提供 MOD 版本、游戏 Build、BepInEx 版本、相关配置、期望与实际表现、最小复现步骤。可附已去除个人信息和剧情内容的局部截图或日志片段。不要公开完整存档、Steam 标识、用户名、绝对路径、账号信息或完整运行日志。当前没有指定公开反馈账号或联系方式。

1.9.0 在保留 1.7.0 咖啡最终完成判定与悬挂奖励获取验证的基础上，排除 9 项经指纹审计的无实际获取入口来源并将 1 项无限灌装循环补给标记为 `Replenishable`。若未来版本变更场景障碍、交互胶囊或补给结构，相关指纹校验会拒绝生效并保守回退为原色。证据未闭合的独立 Unknown 来源与未探索区域潜在异常仍需玩家在后续正常游玩中继续观察。

原生共享GUID及遗漏图标清除的问题由游戏管理；本MOD仅纠正经审计目标的区域颜色，不修补原生图标。所有Unity时序边界与多MOD组合未穷举。范围内独立目标的状态读取失败仍会保留Unknown。


## 1.9.1 性能边界

资源验证尚未完成时保持原色，完成后集中刷新；首次开图卡顿的显著改善已由玩家确认。后台仍有必要的文件读取、CPU和内存开销，可能与游戏加载竞争，不保证消除原版初始化、Interop或GPU卡顿。资源读取失败会保守停用相关证据（共享全局前提失败则不着色），没有无限重试；修复资源后正常重启游戏。极早开图、实时迟写与其他MOD共存的全部边界仍未穷举。


## 2.0.0 支持边界

保留1.9.2已实机通过的间接获取入口修正；不支持所有NPC对话或任意剧情发奖系统。当前状态缺失、矛盾、资源校验失败继续保守Unknown。对话取消、背包空间不足及MOD共存的全部边界未穷举；不为测试提前推进剧情。后台验证和地图性能优化保持，2.0.0未改变这些运行时行为。


## 2.0.1 支持边界

本版三项探索状态判定修正已通过玩家最终实机验收。缺失、错类型、矛盾及加载历史证据不足的状态继续保守处理。原有功能、配置与性能优化保持不变。


## 2.0.2 支持边界

本版已通过玩家最终实机验收。诊所地下及室内、灯塔右侧、墓地水井和教堂场地的五项判定修正保留既有三类义务、配置和性能优化。公交车站小房间是独立地图区域，两个来源已统计；其原生填充很窄、边框保持原版。该房间仅完成补充调查，本版未修改其判定或渲染逻辑，不将其列为已修复Bug。

资源验证未完成时仍可能短暂保留原色；原版黄色问号不等于MOD证据不足状态。缺失、错类型、矛盾与未闭合的生命周期证据继续保守处理。实机验收通过不代表所有Unity回调边界、未来游戏版本及其他MOD组合均已穷举。


## 2.0.3 支持边界 / Acceptance boundary

2.0.3 已通过玩家最终实机验收，正式发布。完成状态、收集状态、历史判定阻断、公寓地下洗衣房后部染色以及库存/存档生命周期保护的修复均保留既有功能、配置及性能优化。资源或库存证据不受支持时继续保守保留原色。实机验收通过不代表未来游戏版本、所有回调边界或其他 MOD 组合均已穷举。

Final in-game player validation has passed. Unsupported resource or inventory evidence still retains native map styling. Acceptance does not establish exhaustive compatibility with future game builds, every callback boundary or every combination of other mods.

## 2.0.4 支持边界 / Acceptance boundary

本版三个区域的染色修复已通过玩家实机验收。限定规则不泛化为“缺少记录即未完成”；错误类型、冲突、未初始化及读取失败仍保留未知状态保护。不保证未来游戏更新或所有 MOD 组合的兼容性。

All three scoped map-color fixes passed player validation. Missing data is not a general remaining-item rule; invalid, conflicting, uninitialized or unreadable evidence remains conservative. Future game updates and all mod combinations are not exhaustively covered.

## 2.0.5 支持边界 / Validation boundary

灯塔右侧的例外仅适用于这一个经过核对的来源。日常路线缺少有效获取入口时，不把它当作待办；这不意味着已经拾取，也不表示所有可能路线都已穷尽。实际可操作时仍可重新提示，证据冲突时保留保守判定。

This single lighthouse exception is a judgment about ordinary routes, not proof that every possible approach is blocked. It does not credit a pickup. A confirmed, actionable selection can restore the reminder. Conflicting evidence still blocks completion.

## 2.0.6 支持边界 / Compatibility

游戏更新后，旧存档中的地图标记可能无法确认当前探索状态。证据不足时区域会保留原色。若遇到显示异常，请重新打开地图或重新进入区域。若问题持续，请附上版本和复现步骤。

After a game update, map markers in older saves may no longer confirm the current status. Areas with insufficient information can retain their original color. If a tint looks wrong, try reopening the map or revisiting the area. Please report persistent issues with your versions and steps to reproduce.
