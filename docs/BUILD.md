# 本地独立构建

需要 Windows PowerShell、.NET SDK 6.0.410（`global.json` 允许同系列补丁）、Python 3.13，以及本机合法安装的匹配游戏和 BepInEx core / 已生成的 interop。依赖程序集只从本机引用，不分发。

```powershell
python -m pip install -r tools/requirements.txt
# 将环境变量设置为自己的游戏安装目录
./scripts/build.ps1 -GameDir $env:SILVER_PINES_GAME_DIR
```

依赖已经安装后，构建和测试可离线执行。脚本运行 Python 测试、Catalog 静态校验、核心测试、RuntimeState 和 TintRenderer 替身测试、正式 DLL 构建及只读 PE/CLR Hook 签名验证。输出为 `artifacts/SilverPines.RoomClear.dll`。脚本不会安装插件或启动游戏。

正式静态 Catalog 已包含在源码中，无须从游戏重新提取资源。原生资源普查、重新生成正式 Catalog、私人存档回放及原生地址佐证属于私人开发流程，不是公开构建前置条件。公开保留规则模块和合成 fixture 测试；不包含完整原生生成器及其私人证据输入。

2.0.1公开源码核心测试预期 1332 项；私人完整工程为 1354 项。差额 22 项来自 1.4 私人 fixture 断言（14 项）及 4 份冻结存档的两项通用回放断言（8 项）。另有140份输入的历史和生命周期逐区回放，其统计不计入此 22 项。缺少私人输入时测试明确输出跳过提示，这些回放没有被声称通过。Python 148 项（保留2.0.0全部124项，增加24项证据登记测试）、RuntimeState 129 项、TintRenderer 97 项及 45 个 Hook 签名审计可在提供匹配游戏环境后运行。

`test_binary_catalog.py` 的一个本机资源测试通过 `SILVER_PINES_GAME_DIR` 定位 Addressables；没有提供游戏时明确跳过。正式插件构建仍需要游戏 interop。

PathMap 将工程路径映射到 `/_/`，嵌入调试信息不应包含本机构建目录。源码仓库不纳入 bin、obj、PDB、日志或构建 DLL。私人与公开工作区之间没有符号链接，也无需访问任何私人目录。

公开源码使用预生成且经过指纹审计的Catalog，可在独立目录构建和运行合成测试。完整私人Catalog重生成还需要本机正版游戏资源和私人生成器证据链；独立构建能力不代表源码包含完整私人研究。

本地打包可运行 `./scripts/package.ps1 -GameDir $env:SILVER_PINES_GAME_DIR`，它先构建，再按 `release-files.json` 明确清单生成安装包和源码包，输出到新的 `dist/` 子目录，不覆盖旧包。游戏派生材料不纳入MIT授权，维护者保留现有内嵌Catalog方案并接受尚无官方明确分发许可的不确定性。详见 [数据分发与权利说明](DISTRIBUTION.md) 与 [第三方声明](../THIRD-PARTY-NOTICES.md)。
