# FivePaws 0.4.0 五关实装素材

[新增素材清单](新增素材.csv) 按 Unity 路径列出 1,210 个文件的用途、字节数、SHA-256 和 GUID。[已有素材对照](已有素材对照.csv) 可查找仓库内已收录的贴图、图集与音效。

本目录是五关试玩版的增量素材归档，适用 Unity 2022.3.62f1。它不包含场景、预制体、脚本、关卡数据或可执行程序。仓库根目录的协作工程不会导入这里的文件。

## 去哪里找

| 素材 | 数量 | 对应位置 |
| --- | ---: | --- |
| 罐头夜市、墙面和平台镶边 | 60 + 37 | [Market01](Unity/Assets/LevelArt/Market01/) · [Market01Inlay](Unity/Assets/LevelArt/Market01Inlay/) |
| 曼波森林 | 97 | [Grove02](Unity/Assets/LevelArt/Grove02/) |
| 废弃罐头工坊 | 187 | [Works03](Unity/Assets/LevelArt/Works03/) |
| 霓虹喵喵城 | 187 | [Neon04](Unity/Assets/LevelArt/Neon04/) |
| 失落喵星 | 209 | [Orbit05](Unity/Assets/LevelArt/Orbit05/) |
| 五关首领房装饰、十幅远景 | 109 + 10 | [BossDress](Unity/Assets/LevelArt/BossDress/) · [DistantViews](Unity/Assets/LevelArt/DistantViews/) |
| 内嵌地形贴图、精灵裁切 | 185 + 105 | [Platforms](Unity/Assets/LevelArt/Platforms/) · [Frames](Unity/Assets/LevelArt/Frames/) |
| 叶印、Meowl 特效、草丛与机关接头 | 7 + 7 | [Effects](Unity/Assets/Resources/Art/Effects/) · [Mechanisms](Unity/Assets/Resources/Art/Mechanisms/) |
| 穿戴底图、部件图和 61 段动作索引 | 3 | [Wear](Unity/Assets/Resources/Art/Wear/) |
| 动画帧表、高清界面切片表 | 2 | [Frames.txt](Unity/Assets/Resources/Art/Frames.txt) · [Slices.txt](Unity/Assets/Resources/PawsUI/Slices.txt) |
| 五关配乐 | 5 | [Music](Unity/Assets/Resources/Music/) |

音乐依次为《鱼灯照夜》《树梢上的曼波》《生锈的发条》《午夜猫步》《九命星轨》。保留原 MP3 的署名、Suno 来源和 Unity 流式导入设置。对外发行前请核实音乐使用许可。

## 在 FivePaws 工程中复用

1. 在已有的 FivePaws 0.4.0 工程副本中，按 [Unity/Assets](Unity/Assets/) 的相对路径查找所需文件。保留文件和目录的原始 .meta。遇到同名资源，先核对 GUID 和清单中的 SHA-256。
2. 105 个场景精灵中有 8 个直接使用本包新增的纹理，另 97 个复用仓库已有的纹理。筛选对照表中的「精灵直接引用」即可按精灵文件名查到贴图、提交和原 GUID。部分贴图来自 [机关分支](https://github.com/X1aofeng233/meow-adventure/pull/9) 和 [森林炸弹分支](https://github.com/X1aofeng233/meow-adventure/pull/8)。[冒险地图](https://github.com/X1aofeng233/meow-adventure/tree/6b6901a495d6fc2af2062071bc4906e2737c98c4/完整素材/15_UI包/AdventureMap) 已在主分支。
3. 若工程缺少已有贴图，可从表内指定的提交取出原文件，核对 Git blob 后放回 FivePaws 相对路径。若一并缺少 .meta，在 [导入设置](已有素材导入设置.json) 中按「导入模板」读取对应的字符串，将其中的 `{GUID}` 替换为该行「原 GUID」，按 UTF-8 原样保存到文件名后加 .meta 的路径。打开 Unity 前先检查 GUID 唯一性。

## 核对范围

按构建入口 Start、十个 StageLayouts 预制体的 GUID 依赖和运行时加载代码筛选。按文件内容比对仓库所有分支。对照表的「帧表登记」表示该路径在原始帧表中，不能据此判断每一帧在实机触发过。帧表保留原貌。旧圆环特效 fx/round 只在帧表中登记，未找到实际调用，因此未收录对应的 G02.png。Slices.txt 的换行从 CRLF 统一为 LF，85 行切片数据均保持原值。

按路径计共 912 张 PNG、290 个 Unity 精灵资源、5 首 MP3、3 份索引。131 个场景贴图路径与其他新路径的文件内容相同，各自有独立 GUID，按原路径保留。另有 1,228 份 .meta，含 18 个文件夹的导入记录。
