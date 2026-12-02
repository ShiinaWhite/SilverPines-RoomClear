# 配置

BepInEx配置文件：`BepInEx/config/silverpines.roomclear.cfg`。

| 项目 | 默认值 | 含义 |
|---|---|---|
| General.Enabled | true | 启用状态着色 |
| General.DebugLogging | false | 输出聚合诊断，不提供隐藏物品或剧情步骤 |
| General.IncludePermanentAccessUnlocks | true | 纳入经审计的永久通行义务 |
| General.IncludeSpecialExplorationObjectives | true | 纳入经审计且可靠发现的特殊探索目标；关闭恢复1.8.0的区域判定 |
| Colors.Remaining | DB757AFF | 未完成颜色，RGBA十六进制 |
| Colors.Complete | 6EABE0FF | 完成颜色，RGBA十六进制 |
| Colors.Strength | 0.55 | 与原生填充混合强度，0到1 |

两个范围开关独立，支持纯有限收集、有限收集加永久通行、有限收集加特殊探索、三类完整探索四种模式。所有模式均先保护未探索区域。切换配置会使缓存失效；升级仅新增缺少的配置项，保留原有设置。
