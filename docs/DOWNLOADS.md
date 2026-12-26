# 大猪扎 v1.3.0 下载与升级

[GitHub Releases](https://github.com/wjxkdym/dazhuzha/releases/tag/v1.3.0)　·　[百度网盘](https://pan.baidu.com/s/1Y-psr7qzt8DSTwXW7qU8lg?pwd=5g36)　提取码 **5g36**

两个渠道提供同一构建的 ZIP。任选一个渠道下载。网盘“新绘卡图”文件夹可单独浏览，安装时无需下载。

| 你的情况 | 需要下载 |
| --- | --- |
| 已完整安装 v1.2.0 | 只下载 `Dazhuzha-v1.3.0-Update-from-v1.2.0.zip` |
| 首次安装、其他旧版、素材缺失或损坏 | 一起下载 v1.3.0 的 `Core` 和 `Assets-01`、`Assets-02`、`Assets-03`，共 4 个 ZIP |

| 文件 | 作用 |
| --- | --- |
| [Dazhuzha-v1.3.0-Core.zip](https://github.com/wjxkdym/dazhuzha/releases/download/v1.3.0/Dazhuzha-v1.3.0-Core.zip) | 插件、配置器、安装入口和说明 |
| [Dazhuzha-v1.3.0-Assets-01.zip](https://github.com/wjxkdym/dazhuzha/releases/download/v1.3.0/Dazhuzha-v1.3.0-Assets-01.zip) | 完整安装素材 1 / 3 |
| [Dazhuzha-v1.3.0-Assets-02.zip](https://github.com/wjxkdym/dazhuzha/releases/download/v1.3.0/Dazhuzha-v1.3.0-Assets-02.zip) | 完整安装素材 2 / 3 |
| [Dazhuzha-v1.3.0-Assets-03.zip](https://github.com/wjxkdym/dazhuzha/releases/download/v1.3.0/Dazhuzha-v1.3.0-Assets-03.zip) | 完整安装素材 3 / 3 |
| [Dazhuzha-v1.3.0-Update-from-v1.2.0.zip](https://github.com/wjxkdym/dazhuzha/releases/download/v1.3.0/Dazhuzha-v1.3.0-Update-from-v1.2.0.zip) | 已装 v1.2.0 的增量包 |

## 操作步骤

本版以 Windows、BepInEx 5.4.23.5 及 Steam Build 27551845 测试。开始前先确认该游戏目录的 BepInEx 5 可以正常加载。安装包不包含游戏或加载器。

1. 先退出游戏和大猪扎配置器。若只关了浏览器，请从系统托盘退出配置器。
2. 把下载的 ZIP 解压到同一父目录，允许合并同名文件夹。完整安装的四个压缩包会合并成一个 `Dazhuzha-v1.3.0` 目录，增量包单独解压即可。
3. 在解压后的目录中双击 `安装大猪扎.cmd`，选择包含 `TheBazaar.exe` 的游戏目录。Steam 用户可通过“管理 → 浏览本地文件”找到它。
4. 安装完成后双击 `打开大猪扎配置器.cmd`。在“卡牌”或“英雄皮肤”中选择“本次更新”，点开图片就能看原图对照。
5. 挑好想保留的外观，点击“保存并应用配置”，重新启动游戏。

## 下载后如何核对

下载同一版本的 [SHA256SUMS.txt](https://github.com/wjxkdym/dazhuzha/releases/download/v1.3.0/SHA256SUMS.txt)，在下载目录打开 PowerShell 执行以下命令。比较每个已下载 ZIP 的 Hash 和清单中同名文件的摘要。

```powershell
Get-FileHash -Algorithm SHA256 -Path .\Dazhuzha-v1.3.0-*.zip | Format-List Path, Hash
```

增量安装会逐个核对需要保留的旧文件。如果出现 `Update requires the previous complete installation`，先确认选择了正确的游戏目录。仍不匹配时改用上表的四个完整包。请勿混用旧版本素材包。

下载内容中只有安装包是必需的。`INSTALL.txt`、`RELEASE_NOTES.md`、`release-report.json` 和 `SHA256SUMS.txt` 供查阅。GitHub 的 Source code 仅用于开发。
