# FivePaws 五关第三轮增量素材

本包按 Unity 2022.3.62f1 正式工程整理，对照主分支 9b111f3c69292d7f0b028c643c9d2b5edb7f7199，收录 279 项新增资源和 980 项更新资源。[素材清单](素材清单.csv) 可按工程路径、类型和状态筛选，也可用 SHA-256 和 Unity GUID 核对文件。

| 内容 | 件数 | 位置 |
| --- | ---: | --- |
| 图片 | 1,077 | [探索区、首领房和远景](Unity/Assets/LevelArt/)、[管道](Unity/Assets/Resources/PipeSoft/)、[场景光影](Unity/Assets/Resources/Scenery/)及界面等 |
| 音频 | 120 | [十首配乐](Unity/Assets/Resources/MoonScore/)与[110 条音效](Unity/Assets/Resources/Art/Sound/)，参见[音频来源](音频来源.md) |
| 二进制图集 | 27 | [Firefly](Unity/Assets/Resources/Firefly/) |
| 场景资源 | 10 | 五个关卡的探索区和首领房 |
| 着色器和材质 | 14 | 含场景光影、管道、战斗提示和星晶 |
| 索引及配置 | 11 | 帧表、切片、剧情和灯光配置 |

## 使用方式

查看素材时从 [Unity/Assets](Unity/Assets/) 进入。工程根目录的 Assets 已含同一版文件，正常开发无需再次导入。素材包不含脚本、场景、预制体及未改动的依赖，单独运行游戏请使用对应提交的完整工程。

如需迁移，请先备份目标工程，再按原相对路径连同同名 .meta 一起复制。保留 35 份目录 .meta，避免把归档目录整体拖入已有 Assets 造成 GUID 重复。

图像和配置取自本次工程保存的版本。归档未收录旧版取景图、工程缓存、压缩包或构建产物。来源记录不授予额外的再分发许可。
