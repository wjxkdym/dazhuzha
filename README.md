<p align="center"><img src="docs/images/logo.png" width="600" alt="大猪扎"></p>

# 大猪扎 v1.3.0

《大巴扎》非官方外观 Mod，适配 Windows 客户端 **1.0.13638**（Steam Build **27551845**）。在配置器里可以逐张选择卡图，也可以单独切换英雄皮肤、事件、野怪、储存箱和主界面。

[GitHub Releases](https://github.com/wjxkdym/dazhuzha/releases/tag/v1.3.0)　·　[百度网盘](https://pan.baidu.com/s/1Y-psr7qzt8DSTwXW7qU8lg?pwd=5g36)　提取码 **5g36**

| 你的情况 | 需要下载 |
| --- | --- |
| 已完整安装 v1.2.0 | 只下载 `Dazhuzha-v1.3.0-Update-from-v1.2.0.zip` |
| 首次安装、其他旧版、素材缺失或损坏 | 一起下载 v1.3.0 的 `Core` 和 `Assets-01`、`Assets-02`、`Assets-03`，共 4 个 ZIP |

**需要已安装并启用的 BepInEx 5。** 在 GitHub 的 Assets 列表中下载上表的文件。自动生成的 Source code 只有源码，缺少完整美术资源。详见[下载与升级](docs/DOWNLOADS.md)。

## 这次画了什么

<p align="center"><img src="docs/images/1.3.0/card-86f3d6.webp" alt="蔓越莓松饼" width="31%"> <img src="docs/images/1.3.0/card-00bc52.webp" alt="和弦轰击枪" width="31%"> <img src="docs/images/1.3.0/card-f23cb5.webp" alt="贾巴利冰封星球" width="31%"></p>

相较于 v1.2.0，新增 29 张卡图，按新版原画重绘「聚焦核心」，另补齐 7 套皮肤的头像和立绘。配置器增加“本次更新”筛选。两种尺寸的「黄金门票」沿用原名，能分别选择。「皮普的重掷代币」也有了独立卡图。

**[看全部 30 张新绘卡图和 7 套皮肤](docs/gallery-1.3.0.md)**　·　[更新记录](CHANGELOG.md)

- 修复部分大厅人物和装饰变形的问题。战场与图鉴的卡图加载分开处理，降低游戏更新后两处同时失效的风险。
- 沿用原卡名和游戏的附魔材质、遮罩及动画。Mod 只更换本地显示，不改变卡牌数值、获取条件或皮肤解锁状态。

## 安装与设置

1. 先退出游戏和大猪扎配置器。若只关了浏览器，请从系统托盘退出配置器。
2. 把下载的 ZIP 解压到同一父目录，允许合并同名文件夹。完整安装的四个压缩包会合并成一个 `Dazhuzha-v1.3.0` 目录，增量包单独解压即可。
3. 在解压后的目录中双击 `安装大猪扎.cmd`，选择包含 `TheBazaar.exe` 的游戏目录。Steam 用户可通过“管理 → 浏览本地文件”找到它。
4. 安装完成后双击 `打开大猪扎配置器.cmd`。在“卡牌”或“英雄皮肤”中选择“本次更新”，点开图片就能看原图对照。
5. 挑好想保留的外观，点击“保存并应用配置”，重新启动游戏。

配置器使用本机浏览器，不需要另外安装 Python 或 Node.js。升级保留 `BepInEx/config/PigModSuite/settings.json`。安装器会备份变更前的文件。

| 模块 | 可配置内容 |
| --- | --- |
| 卡牌 | 1,444 项中 1,427 张可切换，另有 17 张概念卡停用 |
| 英雄皮肤 | 183 套，366 张头像与立绘，每套独立开关 |
| 事件与野怪 | 242 项事件、136 个野怪，相关图层成组切换 |
| 储存箱 | 默认储存箱插画 |
| 主界面 | 16 组、23 个图层，保留城市和原有动画 |

收录数量涵盖客户端资源和兼容旧配置的条目。具体出场、可见性和上架情况由游戏决定。

<p align="center"><img src="docs/images/configurator.png" width="730" alt="配置器操作示例，版本和数量以当前安装为准"></p>

## 验证和帮助

已在本版客户端的大厅和图鉴实测。运行日志记录了 218 张不同卡图，包含 6 张本次新绘卡图，均与清单对应。未进入对局。[验证范围](docs/VERIFICATION.md) · [安装排查与卸载](docs/USAGE.md) · [反馈问题](https://github.com/wjxkdym/dazhuzha/issues/new/choose)

[构建与测试](docs/DEVELOPMENT.md) · [发布步骤](docs/RELEASING.md) · [本版发布说明](RELEASE_NOTES.md) · [素材与第三方说明](THIRD_PARTY_NOTICES.md)

项目代码采用 [MIT 许可](LICENSE)。游戏原始素材、派生美术、Logo 和第三方商标不在许可范围内。美术含 AI 辅助重绘，项目与游戏官方无隶属关系。
