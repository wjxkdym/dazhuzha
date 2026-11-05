# 大猪扎 v1.2.0 下载与升级

- [GitHub Releases](https://github.com/wjxkdym/dazhuzha/releases/tag/v1.2.0)
- [百度网盘](https://pan.baidu.com/s/12-WcW1WVOOy_Hkjc8BMMlQ?pwd=rb3y)，提取码 **rb3y**，永久分享。

仅通过以上两个渠道分发，同名同版本文件一致。实际大小与 SHA-256 见下载目录中的 `SHA256SUMS.txt`、`release-report.json`。

## 已完整安装 v1.1.0-preview.2-lossless

下载 `Dazhuzha-v1.2.0-Update-from-v1.1.0-lossless.zip`，在新文件夹解压，退出游戏和配置器，运行“安装大猪扎.cmd”并选择已有游戏目录。无需重下全部素材。保留模块、单卡和单皮肤选择；安装器自动备份修改的文件。

增量包需要上版完整安装作为基础。它会核对所有未携带文件的 SHA-256，缺文件或不匹配会在覆盖前停止。遇到该提示，使用下方完整包；不要手动跳过校验。

## 首次安装、其他旧版本或修复缺失素材

下载以下 **5 个 ZIP**，合计约 3.69 GB：

1. `Dazhuzha-v1.2.0-Core.zip`
2. `Dazhuzha-v1.2.0-Assets-01.zip`
3. `Dazhuzha-v1.2.0-Assets-02.zip`
4. `Dazhuzha-v1.2.0-Assets-03.zip`
5. `Dazhuzha-v1.2.0-Assets-04.zip`（本次补齐的事件与野怪）

全部解压到同一位置，合并同名的 `Dazhuzha-v1.2.0` 文件夹。这些是独立 ZIP，不能只解压第一卷。预先安装匹配的 BepInEx 5，退出游戏和配置器，双击“安装大猪扎.cmd”并选择包含 `TheBazaar.exe` 的目录。双击“打开大猪扎配置器.cmd”选择内容、保存，再重新启动游戏。

升级同样保留个人配置。无需 Python 或 Node。GitHub Source code 源码包不能替代安装包。

## 安装器

v1.2.0 已包含 2026-10-25 的 UTF-8 读取修复，无需上版 InstallerFix。不要把旧 InstallerFix 覆盖到新版安装目录。

Mod 不提供皮肤解锁；游戏程序和 BepInEx 核心不包含在本包中。图像为原图基础上的 AI 辅助猪化，新增 PNG 的压缩保持分辨率、透明度和解码像素一致。
