# 使用和卸载

在安装目录打开 `打开大猪扎配置器.cmd`，或使用游戏根目录中的 `Open-PigModConfigurator.cmd`。配置器会打开一个只连接本机的页面。

- 在卡牌或英雄皮肤模块中，按“本次更新”筛选，点开图片查看原版与猪化对照。英雄可切换查看头像和立绘。
- 可以搜索中文名、英文名或 ID。两张「黄金门票」可用尺寸筛选区分。选择“全部猪化”或“全部原版”时请注意是整个配置还是当前筛选结果，后者包含其他分页。
- 关闭模块会保留其中每一项的选择。停用的概念卡只能查看。部分外观对应的物品或皮肤在游戏中有指定获取条件。
- `/` 搜索，`Ctrl+S` 保存，`Ctrl+Z` 撤销。导出包含当前草稿，导入后请检查再保存。若其他窗口已写入配置，请先重新载入。
- 点击“保存并应用配置”后重启游戏。关网页后，配置器可能仍在系统托盘运行，升级前请退出。

## 配置和备份

`BepInEx/config/PigModSuite/settings.json` 保存选择，旁边的 `backups/` 保存历史配置。可用配置器导入备份。安装器在 `BepInEx/PigModSuite-backups/` 中按时间保存被替换文件和清单。升级保留现有配置。

## 问题排查

- **事件变了，卡牌仍是原图**　检查配置器的卡牌模块和具体单卡是否启用，保存后完全重启游戏。在 `BepInEx/LogOutput.log` 中查找“大猪扎 · 卡牌”，正常情况下能看到 `Board=True, preview=True`。若有一项为 False，请反馈发生位置、版本号、卡名和该模块附近的日志。
- **所有模块都没有变化**　用 Steam 的“浏览本地文件”核实游戏目录，再看日志是否出现“大猪扎”。如果安装器提示 Preloader 缺失或 Doorstop 关闭，请检查原先安装的 BepInEx 5 加载环境。大猪扎不会重装加载器或开启已关闭的设置。
- **提示缺失文件或哈希不一致**　增量包需要完整的 v1.2.0 基础文件。若已经损坏，改用同一版本的 Core 和所有 Assets ZIP，合并解压后重试。详见[下载说明](DOWNLOADS.md)。
- **某张卡或皮肤找不到**　配置器里收录了指定来源、当前不参与常规生成的物品和未必已开放的皮肤。外观设置不会改变获得方式。

[提交反馈](https://github.com/wjxkdym/dazhuzha/issues/new/choose)前，请遮住账号、个人文件路径和本机配置器地址。只需附问题附近的几行日志。

## 停用与卸载

临时停用时，在配置器选择“全部使用原版”，保存后重启游戏。

完全卸载时先退出游戏和配置器。将 `PigCardArt`、`PigEncounterArt`、`PigPortraitArt`、`PigStorageArt`、`PigMainMenuArt` 这五个文件夹移出 `BepInEx/plugins/`，再移出游戏根目录的 `PigModConfigurator/` 和 `Open-PigModConfigurator.cmd`。保留 `BepInEx/config/PigModSuite/` 便于以后恢复设置。请保留其他插件及其加载器。
