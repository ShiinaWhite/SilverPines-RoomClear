# Changelog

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
