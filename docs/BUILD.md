# 本地独立构建

需要 Windows PowerShell、.NET SDK 6.0.410（`global.json` 允许同系列补丁）、Python 3.13，以及本机合法安装的匹配游戏和 BepInEx core / 已生成的 interop。依赖程序集只从本机引用，不分发。

```powershell
python -m pip install -r tools/requirements.txt
# 将环境变量设置为自己的游戏安装目录
./scripts/build.ps1 -GameDir $env:SILVER_PINES_GAME_DIR
```

依赖已经安装后，构建和测试可离线执行。脚本运行 Python 测试、Catalog 静态校验、核心测试、RuntimeState 和 TintRenderer 替身测试、正式 DLL 构建及只读 PE/CLR Hook 签名验证。输出为 `artifacts/SilverPines.RoomClear.dll`。脚本不会安装插件或启动游戏。

正式静态 Catalog 已包含在源码中，无须从游戏重新提取资源。原生资源普查、重新生成正式 Catalog、私人存档回放及原生地址佐证属于私人开发流程，不是公开构建前置条件。公开保留规则模块和合成 fixture 测试；不包含完整原生生成器及其私人证据输入。

2.0.5 独立源码版核心测试预期 1424 项，私人完整工程为 1446 项。22 项差额为明确跳过的私人 fixture 及冻结存档断言。另有 Python 178 项、RuntimeState 1179 项、TintRenderer 97 项、47 个 Hook 签名检查。

`test_binary_catalog.py` 的一个本机资源测试通过 `SILVER_PINES_GAME_DIR` 定位 Addressables；没有提供游戏时明确跳过。正式插件构建仍需要游戏 interop。

PathMap 将工程路径映射到 `/_/`，嵌入调试信息不应包含本机构建目录。源码仓库不纳入 bin、obj、PDB、日志或构建 DLL。私人与公开工作区之间没有符号链接，也无需访问任何私人目录。

公开源码使用预生成且经过指纹审计的Catalog，可在独立目录构建和运行合成测试。完整私人Catalog重生成还需要本机正版游戏资源和私人生成器证据链；独立构建能力不代表源码包含完整私人研究。

本地打包可运行 `./scripts/package.ps1 -GameDir $env:SILVER_PINES_GAME_DIR`，它先构建，再按 `release-files.json` 明确清单生成安装包和源码包，输出到新的 `dist/` 子目录，不覆盖旧包。游戏派生材料不纳入MIT授权，维护者保留现有内嵌Catalog方案并接受尚无官方明确分发许可的不确定性。详见 [数据分发与权利说明](DISTRIBUTION.md) 与 [第三方声明](../THIRD-PARTY-NOTICES.md)。


## 2.0.3 validation

Format10 is generated from native resource contracts and reproducible resource-proof dependency tracking. Private Core tests: 1356; standalone Core tests: 1334 (the same 22 private fixture assertions are explicitly skipped). Python: 166; production RuntimeState with managed substitutes: 201; real TintRenderer with managed substitutes: 97; exact Hook target signatures and native address alias checks: 47. Private validation additionally reuses all 188 inputs / 412096 four-configuration area comparisons, 158 reviewed boundary assertions and 8 recursive asset-closure cases. Full outputs match the approved 116 transitions, with zero additional changes. No game initialization or player in-game acceptance is performed by these tests.

## 2.0.4 validation

Format10 remains unchanged. The accepted DLL uses deterministic Release compilation, `PathMap=/_/` and `DOTNET_CLI_UI_LANGUAGE=en-US`; the build script fixes the CLI language to avoid locale-dependent generated-source/PDB differences. Standalone Core: 1366; Python: 172; RuntimeState managed-substitute checks: 347; TintRenderer: 97; Hook targets: 47. Private regression covers 208 inputs / 455936 four-configuration area comparisons. Public source does not contain personal save data or private replay fixtures. Player in-game validation is separate and has passed.

## 2.0.5 validation

Format10 and the deterministic build options above are unchanged. The standalone suite includes 1424 Core assertions, 178 Python tests, 1179 RuntimeState assertions with managed substitutes and 97 renderer assertions. The additional private replay checks use 216 inputs and four independent settings combinations (473472 area comparisons). Neither a managed simulation nor a replay is a substitute for in-game testing.
