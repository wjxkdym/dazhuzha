# 大猪扎 v1.2.0

2026-11-05 客户端适配更新，已核对最新热修复 Build 26443971（游戏 1.0.13082）。

- 新增 **22 张**猪化卡图，包括耗尽装置、火柴魔杖、尺寸调节仪、藤壶、咬咬王与食蕉系列等；按新版原画重新绘制**聚焦核心、壮胆酒**，共更新 24 张。
- 补齐 **2 个野怪、7 项事件**：食蕉首领、藤壶大亨、小芽、盛大开业、我在哪、搭档传送门及富尔佳商店入口、燃烧的图书馆、以太能量枢纽。8 幅独立原画逐张猪化，不新增文字；两个共用商店素材的入口仍可分别配置。
- 卡牌以游戏原图为基础，保留场景、构图与已有文字，增加可爱的猪元素。新增 PNG 无损优化后逐张验证 RGBA 像素一致。
- 适配新版客户端的异步卡牌材质与英雄头像加载接口；每张卡保留原生附魔材质、遮罩、颜色和动画，只替换主贴图。
- 配置器收录 1,415 张卡，其中 1,398 张可启用；全部模块合计 1,986 个独立选项。更新保留原有模块与单卡选择。
- 新增完整性校验的增量升级包；继续兼容 Windows PowerShell 5.1 的 UTF-8 文件清单。

## 下载

- [GitHub Releases](https://github.com/wjxkdym/dazhuzha/releases/tag/v1.2.0)
- [百度网盘](https://pan.baidu.com/s/12-WcW1WVOOy_Hkjc8BMMlQ?pwd=rb3y)，提取码 **rb3y**，永久分享。

**老用户（已完整安装 v1.1.0-preview.2-lossless）**：仅下载 `Dazhuzha-v1.2.0-Update-from-v1.1.0-lossless.zip`，解压到新文件夹，退出游戏和配置器，运行“安装大猪扎.cmd”，选择原游戏目录。增量包会校验未携带素材是否已安装且哈希匹配；如果提示基础文件缺失或不一致，请改用完整包。

**新用户或其他旧版本**：下载 `Dazhuzha-v1.2.0-Core.zip` 与全部 4 个 `Dazhuzha-v1.2.0-Assets-XX.zip`，解压到同一目录并合并同名文件夹，再运行安装。BepInEx 5 需预先安装；本包不含游戏程序或 BepInEx 核心。

完整包与增量包二选一，不要混用不同版本。GitHub 自动生成的 Source code 不包含美术素材。

全部 ZIP 校验值见同目录 `SHA256SUMS.txt`；[检查范围](https://github.com/wjxkdym/dazhuzha/blob/main/docs/VERIFICATION.md)、[事件野怪更新清单](https://github.com/wjxkdym/dazhuzha/blob/main/docs/encounter-update-1.2.0.json)与[逐卡更新清单](https://github.com/wjxkdym/dazhuzha/blob/main/docs/card-update-1.2.0.json)可查看。美术包含 AI 辅助重绘，项目与官方无隶属关系。
