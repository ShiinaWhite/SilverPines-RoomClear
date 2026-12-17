# 实现与静态数据边界

核心求值器根据可靠持久状态、有限收集义务、可选永久通行义务及特殊探索目标聚合状态。未探索区域保持原色；确定未完成可为红色；证据不足不推断完成。全局机关只有一个状态，操作义务归属与共享刷新区域分开。

正式 Catalog 格式 10 包含区域标识、有限来源身份、原生接口键、义务定义、适用条件、文件及结构哈希。它用于运行时定位、保守状态判断和资源兼容验证，不是完整场景序列化文件，不含游戏二进制、美术、模型或音频。源码同时保留 gzip 嵌入副本，两者必须一致。标准化战利品测试事实只包含规则输入和预期，不含玩家数据。

这些派生身份及指纹数据对当前正式 DLL 字节可复现是必要的；可从中读出部分游戏内部名称和区域关系，开发者阅读可能遇到剧透。技术和隐私审计不构成第三方分发权利的法律保证，维护者保留现有方案并接受官方分发权限尚未明确的不确定性，详见 [数据分发与权利说明](DISTRIBUTION.md)。

47 个 Harmony Hook 提示状态变化；0.25 秒去抖、0.35 秒单次补查、地图重开及会话重置维护缓存。没有每帧全场景扫描、磁盘存档轮询、主动场景加载或原生状态写入。

启动时同步检查原生程序集、metadata及Addressables；共享与场景资源在有界单worker中校验，主线程整批消费结果；特定证据绑定场景资源及玩家交互胶囊契约。全局校验不符时停用，局部证据失败时保守原色。不要仅改资源哈希强行启用未知版本。

咖啡以独立 Coffee 结构声明煮好标志与杯子完成键，旧格式安全拒绝，研究投影键不得进入正式数据。永久体力升级通知仅使缓存失效，并触发约 0.35、1、2 秒三次有界补读（受 0.25 秒去抖和帧时序影响）。通知本身不能证明奖励完成；不执行每帧扫描或无界重试。

物理不可达、无交互背景文档副本与无限灌装补给均采用静态组件结构指纹绑定，不使用对象名称或简单坐标阈值捷径。`AuditedNoEntry` 来源若出现显式原生未完成记录（包括 `Remaining > 0`、`Lore`/`Money` 显式 `PickedUp == false` 或活体残留）会立即保守降级为 Unknown；运行时状态读取器同时阻止已排除的 `Item` 来源在场景加载后进入活体残留集合。

特殊探索目标通过 ObjectiveSpec 和 AreaObjectiveRefs 关联到区域。目标身份独立于原生图标GUID；独立状态优先，可信唯一关注点使用其已审计的持久发现/清除记录。资源失配、类型不符或真实状态冲突降级为Unknown；未来分支未调查不能否定可靠的当前未完成证据。47个纳入目标分为40个独立状态目标和7个可信原生关注点。沿用只观察的 Hook 与 MPB 渲染器，新增状态读取仅在事件驱动快照/缓存失效时发生，并使用两次有界补读。


## 1.9.1 性能实现

资源校验与当前存档会话分离，完整证据集合未缩小。Pending/Running均不能作为成功，文件结果只由主线程发布；结果不携带旧会话判定。native状态/对象始终只在Unity线程访问，颜色提交放到LateUpdate合并。重复呈现不再同步逐次重建。保留0.25秒的可见地图visited/难度轻量检查和原有有界迟写补读，空闲不遍历材质。相同颜色免写前读取实际属性块；原版Refresh、楼层和Active变化仍可强制应用。Hook仍45个，正式DLL不含诊断19个围栏，后台只运行一次有限文件批次，无磁盘轮询。


## 1.9.2 间接事件获取入口

生成器按组件与PPtr识别合法交互面、初始对话finished回调、持久触发器的transition强制交互、一次性PickupItem/DisableSelf命令和独立ItemPickup身份。共享剧情控制、固定正数量、无补货或reset及可靠地图归属满足时，补充既有EventPickup证据。循环对话不自动构成奖励；触发器false不是Dormant条件，true也不是领取证据。

场景、MonoScript与物品定义资源指纹及结构签名随获取入口证明保存，继续走原后台验证与失配Unknown保护。没有新增Core判定、运行时状态类型、Harmony Hook、扫描、定时器或同步资源读取。StateAreas/ResourceAreas和资源manifest经正式回归核对不变。


## 2.0.0 release metadata

Based on player-accepted 1.9.2. Only assembly/plugin version and BepInEx display-name metadata changed in production code. Catalog Format9 JSON/GZ, rules, defaults and all 45 hooks remain unchanged. See [data and license scope](DISTRIBUTION.md).


## 2.0.1 exploration-state fixes

Three resource-bound Catalog evidence corrections passed final player validation. Core evaluation, runtime state adapters, rendering, configuration and performance optimizations are unchanged. No additional runtime scanning, timers or resource verification files were introduced.


## 2.0.2 exploration-state fixes

Five resource-bound fixes passed final player validation. The clinic's independent key-door obligation includes loaded-entry and same-load timing protection. Three obligation types, all four configuration combinations, 45 existing hook targets and the existing bounded resource-verification and cache architecture are preserved. No new polling loop or timer was added. TintRenderer is unchanged; the bus station small room received supplemental investigation only, with no evaluation or rendering change.


## 2.0.3 state and resource evidence

Format10 adds exact asset-GUID ownership evidence for three audited sources, scoped valve command/variable evidence, and per-area generated-resource dependencies. Native/live positive pickup remainder still takes priority. Inventory restore prefixes revoke readiness; postfixes attest the exact current persistent inventory argument, live inventory instance and session generation. Cached ownership follows the attested live list. Clear/load/new-game boundaries revoke previous readiness. Five additional prefix attachments reuse existing targets; all 45 previous Hook targets remain and two inventory restore targets bring the total to 47. Inventory enumeration is event-driven and cached, with no added idle polling or world scans. TintRenderer and ResourceVerifier retain the 1.9.1 architecture.

Final in-game player validation has passed for 2.0.3. Static and managed-substitute tests establish their respective offline contracts; player validation is a separate acceptance result. Existing features, configuration and the prior performance architecture are preserved. The fixes are based on RoomClear's independent investigation and implementation; related issue leads were provided by wrekklol, author of SilverPinesPlus.

## 2.0.4 scoped evidence

Format10, three obligation types and 47 Hook targets are retained. The cafe uses a resource-bound dynamic entry and seven distinct persistent-record states. The audited gallery passage uses exact shared-variable evidence with operation-side ownership checks. The cable-car finite reward uses exact live-container identity and session generation, with separately verified absent-scene reload evidence; depletion and conflicting data are not overwritten by stale instances. No new Hook, polling loop or world scan is introduced. These are scoped contracts, not general rules for missing records or every dynamic container.

## 2.0.5 scoped evidence

The clinic's duplicate reminder is retired only for a matching unique reward, a locally initialized empty entry, verified depletion at its other location and current ownership. The crossing reuses the finite initial-item proof for one additional gated source. The lighthouse distinguishes an inactive obligation from a collected item: normal absence of an actionable entry is not transferable completion. A same-session selection with matching object, contact and command can establish an active reminder. Invalid identities or contradictory records stay unknown. The checks reuse the existing binding walk and visible-map cadence; no new hook or independent timer was added.

## 2.0.6 compatibility

The Format 10 Catalog targets Steam Build 27470357. It covers 548 map areas and 746 collection sources. A map marker can survive a change in the underlying object. For affected sources, a marker alone cannot establish whether a reward remains or has already been collected. Resource verification still applies before tinting.
