# 冒险地图 · Route Map

适用于 FivePaws 0.4.0，使用 Unity 2022.3.62f1。点击关卡名称旁的语言链接可查看实机画面。

| 探索关卡 | 中文 | English | 最少击败数 |
| --- | --- | --- | ---: |
| 01 罐头夜市 | [查看](Preview/zh-CN/01.png) | [Tin Can Night Market](Preview/en/01.png) | 8 |
| 02 曼波森林 | [查看](Preview/zh-CN/02.png) | [Mambo Forest](Preview/en/02.png) | 12 |
| 03 废弃罐头工坊 | [查看](Preview/zh-CN/03.png) | [Abandoned Cannery](Preview/en/03.png) | 16 |
| 04 霓虹喵喵城 | [查看](Preview/zh-CN/04.png) | [Neon Cat City](Preview/en/04.png) | 18 |
| 05 失落喵星 | [查看](Preview/zh-CN/05.png) | [Lost Cat Planet](Preview/en/05.png) | 24 |

![第五关英文地图](Preview/en/05.png)

## 游戏内操作

按 **M** 或点地图按钮打开，按 **M** 或 **Esc** 返回。打开时暂停探索，按 **L** 可在当前画面切换语言，镜头和高亮保持不变。地图跟随游戏已保存的语言设置。

- 点概览可定位下方的三倍放大窗，点「恢复跟随」回到玩家位置。横纵使用相同的世界单位比例。
- 点右侧敌人类别可高亮同类，再点一次取消。击败的敌人从地图消失。数字只显示该类还需击败的数量。练习猫不计入，多击败某一类不能抵扣其他类别。
- 悬停传送点会标出同组入口和出口。小锁表示机关条件尚未满足。集齐所需碎片并达成各类击败目标后，首领门开启。

## 分层稿与 Unity 接入

[中文分层稿](Aseprite/AdventureMap_zh-CN.aseprite) 和 [English source](Aseprite/AdventureMap_EN.aseprite) 均为 1280 × 720，15 个图层。时间轴第 1 至 5 帧分别对应五关。源稿展示初始布局，游戏中的平台、角色和进度由运行时数据驱动。

[Unity/Assets](Unity/Assets/) 按 **FivePaws** 目录组织，依赖该工程的 `Paws.Adventure`、关卡数据和绘制组件。仓库根目录的协作工程使用另一套脚本，放在素材区的文件不会参与其编译。

1. 在 FivePaws 中备份已有的 `Assets/Scripts/RoutePanel.cs`。用本包同名文件替换它，保留项目内已有脚本的 `.meta` 和 GUID。
2. 把 `Assets/Resources/AdventureMap` 连同文件夹的 `.meta` 一并放入对应位置。包内 160 张 PNG 已含导入设置。英文专用图使用 `en_` 前缀，两种语言共用地形、装饰和标记。
3. 导入后在探索场景按 **M**，按 **L** 切换语言。第一关练习猫不应减少目标数。第三关拉铃后检查管道锁，第四关拾取碎片后检查 C 管。

## 验证记录

五关共 218 个平台和 101 名正式敌人。Unity 自动化测试覆盖 350 次语言切换、五种击败计数、管道与碎片、首领门及连续切关。Windows 验证版通过「共享」和「交托」两条结局回放。
