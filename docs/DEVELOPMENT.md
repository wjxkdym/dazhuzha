# 构建与测试

## 结构

`src/` 为运行时插件与配置器；`Configurator/web/` 为静态界面；`Configurator/catalog.json` 为独立选择项。各插件的 JSON 清单存放在 `BepInEx/plugins/` 中。完整美术素材仅在安装包分发，不进入 Git。

## 构建

Windows 自带 .NET Framework C# 编译器用于构建配置器：

```powershell
.\Build.ps1 -ConfiguratorOnly
```

构建全部插件需要本地合法安装的游戏及 BepInEx 5 依赖：

```powershell
.\Build.ps1 -GamePath '你的游戏目录'
```

脚本只读取游戏依赖，不将这些第三方 DLL 复制进仓库。现有编译器可能报告 Newtonsoft.Json 对 netstandard 版本的 CS1701 兼容性警告；编译成功不等同于已完成游戏内验证。

## 测试

安装器必须在 Windows PowerShell 5.1 和 PowerShell 7 中分别运行隔离测试。测试使用新建的假游戏目录，只模拟进程查询，不访问真实游戏目录。

```powershell
powershell.exe -NoProfile -File tests/Test-Installer.ps1
pwsh -NoProfile -File tests/Test-Installer.ps1
```

可加 `-ReleaseManifest '完整发布包/package-files.json'`，验证包含中文品牌名称的完整 UTF-8 清单。安装器不能依赖系统默认编码。

```powershell
pwsh -File tests/Test-SkinIndex.ps1
pwsh -File tests/Test-Gates.ps1
```

API 测试在完整安装包目录运行，需要 Python 3；测试工具使用单独的假游戏目录：

```powershell
pwsh -File tests/Run-ApiTests.ps1
```

不会连接真实游戏配置。GitHub Actions 只做不依赖游戏程序与完整素材的源码编译和配置逻辑测试。

## 制作发布包

先准备包含最新 DLL、素材与 catalog 的完整工作包，再执行：

```powershell
python scripts/prepare_release.py --suite '完整工作包路径' --output '发布输出目录'
```

该脚本校验引用、每张运行时素材的 SHA-256、皮肤数量和清单一致性；只收录当前引用的预览与允许的文件。PNG 母版字节不变。输出 Core ZIP、按大小分组的 Assets ZIP、SHA256SUMS、发布说明与检查报告。

保留现有插件 ID、配置 ID 与路径，避免把旧用户的逐项选择重置。换皮只更改显示素材，不改变皮肤拥有状态。

## 当前客户端与增量包

`tests/Test-ClientCompatibility.ps1 -GamePath '游戏目录'` 检查当前游戏 IL 与编译插件，不替代实际游戏测试。v1.3.0 分别验证战场与预览加载，还检查图鉴两条创建路径和原生尺寸、附魔、绘制的执行顺序。

`python scripts/prepare_update.py --base '上版完整目录' --release '新版发布输出目录'` 生成增量 ZIP。增量包包含完整目标清单、变更文件和安装入口；未携带文件必须在已有安装中哈希匹配，不能用于首次安装。


## 图鉴和界面回归检查

```powershell
node --check Configurator/web/app.js
node tests/test_catalog_filter.js
pwsh -File tests/Test-ClientCompatibility.ps1 -GamePath '游戏目录'
pwsh -File tests/Test-MainMenuGeometry.ps1 -GamePath '游戏目录' -CandidatePath 'BepInEx/plugins/PigMainMenuArt/PigMainMenuArt.dll' -BaselinePath '上一公开版的 PigMainMenuArt.dll' -ReportPath 'geometry-report.json'
```

用 .NET Framework `csc.exe` 引用游戏安装中的 `BepInEx/core/0Harmony.dll` 编译 `tests/Test-CardHookIsolation.cs`。运行时依次传入游戏目录与本次编译的 `PigCardArt.dll` 的完整路径。该测试对两个独立的示例方法模拟部分初始化失败，检查回滚与另一侧的可用性。

发布打包脚本使用 Python 3.11 或更高版本。使用配置器无需安装这些开发依赖。
