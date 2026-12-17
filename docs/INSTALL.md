# 安装和卸载

RoomClear 2.0.6 适配 Steam Build 27470357。使用旧版游戏时，请选择[对应的历史版本](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases)。

先正常退出游戏。准备与游戏匹配的 BepInEx 6 IL2CPP x64 环境；本项目验证基线为 6.0.0-be.788。先按框架说明运行一次游戏以生成 interop，再使用发行包中的 DLL，或自行构建本 MOD。

将 `SilverPines.RoomClear.dll` 放入游戏的 `BepInEx/plugins/SilverPines.RoomClear/`。升级前备份旧 DLL 和 `BepInEx/config/silverpines.roomclear.cfg`；保留自己的配置，首次加载会生成缺少的默认配置项。不要用示例配置覆盖已有配置。

启动游戏并打开已探索地图检查状态。未验证资源会安全保留原色；不要通过替换哈希来绕过校验。

卸载时退出游戏，移除本插件 DLL；可选择保留配置以便恢复。无需修改玩家存档、原版资源或其他 MOD。
