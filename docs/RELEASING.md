# 发布流程

1. 根据当前正式版游戏清单更新资源、可用状态和插件。保留未改变内容的文件名和配置 ID。
2. 运行 [构建和测试](DEVELOPMENT.md)，记录真实测试范围。核对 `release-status.json`、README 和发布说明中的版本、计数及链接。
3. 用 `scripts/prepare_release.py` 在新目录里准备完整安装包。素材单独分组，按未压缩数据约 1.5 GiB 分包。所有包解压到同名根目录。
4. 用 `scripts/prepare_update.py` 比较前一版完整清单和新版输出，生成增量包。解压实际 ZIP，在隔离目录核验全新安装和升级路径，对每个安装目标比对 SHA-256。
5. 排除个人配置、日志、会话地址、备份、游戏程序及第三方依赖。提交源码、清单和公开预览，把对应 tag 推送到仓库。
6. 可用下述脚本在已推送的 tag 上创建草稿。核对 ZIP、校验值、安装说明和报告的远端大小及摘要后，公开正式版。

```powershell
.\scripts\Create-DraftRelease.ps1 -Repository 'wjxkdym/dazhuzha' -Artifacts '发布输出目录'
```

百度网盘使用独立版本文件夹，上传同一构建的 ZIP。用分享链接核对完整清单、版本号和提取码。保留旧版，让已有用户能按需回退。
