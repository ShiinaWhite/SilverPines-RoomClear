# Changelog

## 2.0.6

- Restored map colors for the latest *Silver Pines* update, **Steam Build 27470357**.
- Updated map data and collectible tracking. RoomClear now handles older saves more reliably after the game update.
- Improved error handling, stability and diagnostic logging.

Your settings carry over. Some previously cleared areas may need another visit to confirm their status. If you play on an older game build, keep using the matching [earlier release](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases).

## 2.0.6 — 简体中文

- 适配《银松镇》最新游戏更新，恢复 **Steam Build 27470357** 的地图探索状态染色。
- 更新地图资源和收集目标数据，改进游戏更新后旧存档的探索状态判定。
- 改进异常处理、运行稳定性和诊断日志。

沿用已有设置。游戏更新后，部分原本已完成的区域可能需要再次探索才能确认状态。仍在使用旧版游戏的玩家可以继续使用[对应的历史版本](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases)。

## 2.0.5

- Fixed the room on the right of the veterinary clinic switching between red and blue when you left and re-entered without making any further progress.
- Fixed a false red hint to the right of the lighthouse.
- Fixed how the map tracks exploration at the river crossing northeast of the gallery.

Existing settings are unchanged. This release has passed in-game testing.

## 2.0.5 — 简体中文

- 修复探索进度不变时，进出宠物诊所导致右侧房间反复在红色和蓝色之间切换的问题。
- 修复灯塔右侧区域的误红问题。
- 修复画廊右上方跨河区域的探索状态判定问题。

沿用已有设置。已通过玩家实机验收。

## 2.0.4

- Fixed the Quiet Moments cafe not being colored correctly after story progression, before re-entering it.
- Fixed the room to the left of the gallery retaining its original color while a passage mechanism remained locked.
- Fixed the cable-car exterior road not being colored correctly during storm weather.

Existing features, configuration, conservative unknown-state protection and performance optimizations are preserved. Final in-game player validation has passed.

## 2.0.4 — 简体中文

- 修复宁静时刻咖啡馆在剧情推进后、尚未重新进入时无法正确染色的问题。
- 修复画廊左侧房间尚有未解锁通行机关时保持原色的问题。
- 修复缆车站外部道路在风暴天气下无法正确染色的问题。

保留现有功能、配置、未知状态保护及性能优化。已通过玩家实机验收，正式发布。

## 2.0.3

- Improved completion-state checks for three sewer valves.
- Fixed collection-state checks for the clinic's dual-location memento and underground areas.
- Resolved legacy completion-check blockers in two sewer areas.
- Fixed the rear section of the apartment basement laundry room remaining incorrectly uncolored.
- Strengthened consistency safeguards between inventory state and the save lifecycle.

Existing features, configuration and performance optimizations are preserved. Final in-game player validation has passed.

Thanks to wrekklol, author of SilverPinesPlus, for the related issue leads. The fixes in this release are based on RoomClear's own independent investigation and implementation.

## 2.0.3 — 简体中文

- 完善三个下水道阀门的完成状态判定。
- 修复诊所双位置纪念品及地下区域的收集状态判定。
- 解决两个下水道区域的历史遗留判定阻断问题。
- 修复公寓地下洗衣房后部长期未正确染色的问题。
- 加强库存状态与存档生命周期的一致性保护。

保留既有功能、配置及性能优化。本版已通过玩家最终实机验收。

感谢 SilverPinesPlus 作者 wrekklol 提供的相关问题线索。本版本修复基于 RoomClear 自身独立调查及实现。

## 2.0.2

- Fixed the clinic basement area's tinting issue.
- Fixed the clinic interior turning blue while a permanent-access mechanism remained locked.
- Fixed the tinting issue in the area to the right of the lighthouse.
- Fixed exploration-state evaluation for the cemetery well and church grounds.
- Preserved existing features, configuration and performance optimizations.

Final in-game player validation has passed. The bus station small room received supplemental investigation only; its evaluation and rendering logic were not changed and it is not listed as a fixed bug.

## 2.0.2 — 简体中文

- 修复诊所地下区域的染色异常。
- 修复诊所室内尚有未解锁通行机关时提前变蓝的问题。
- 修复灯塔右侧区域的染色异常。
- 修复墓地水井及教堂场地的探索状态判定。
- 保留既有功能、配置及性能优化。

本版已通过玩家最终实机验收。公交车站小房间仅完成补充调查，未修改判定或渲染逻辑，不列为已修复Bug。

## 2.0.1

- Fixed areas associated with the concrete mixer sometimes losing their tint while unfinished.
- Fixed the left side of the assembly hall not turning red while a container reward remained unclaimed.
- Fixed the cable station exterior road not turning blue after unlocking a passage at the current stage.
- This release only fixes exploration-state evaluation. Existing features, configuration and performance optimizations are unchanged. Final in-game player validation has passed.

## 2.0.1 — 简体中文

- 修复混凝土搅拌机相关区域未完成时可能失去染色的问题。
- 修复大会堂左侧未领取容器奖励时未正确染红的问题。
- 修复缆车站外部道路在当前阶段解锁通行机关后未正确染蓝的问题。
- 本版仅修复探索状态判定，原有功能、配置及性能优化保持不变，已通过玩家最终实机验收。

## 2.0.0 — First public release

- Low-spoiler red/blue fills for explored map areas, inspired by Resident Evil 2 Remake.
- Tracks verified finite pickups, optional permanent passage unlocks, and optional discovered special exploration objectives.
- Conservative handling of unknown state and changed game resources.
- Background resource verification and on-demand map refresh.
- English and Simplified Chinese player guides, an in-game Outskirts screenshot, and a concise bug report template.
- Based on player-accepted private 1.9.2, including its one-time NPC reward correction. No gameplay rules or configuration defaults changed for 2.0.0.
- BepInEx display name: SilverPines RoomClear. Plugin GUID, DLL filename and config path are unchanged.

Project-authored content is licensed under MIT, Copyright (c) 2026 shiinaWhite. Third-party game data and dependencies retain their separate rights; see THIRD-PARTY-NOTICES.md.
