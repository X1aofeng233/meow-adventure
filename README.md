# 猫咪大冒险

五人协作的 Unity 2D 工程。首版来自《失落喵星》第五关测试工程，路线到首领房门口。商店和首领战尚未开放。

## 运行第五关

1. 在 Unity Hub 添加当前仓库根目录，使用 Unity **2022.3.62f1**。首次导入等编译完成。
2. 双击 `Assets/Scenes/Level05_Graybox.unity` 后按 Play。原始 Build Settings 指向 SampleScene，不能直接用默认构建验收第五关。
3. 用 A / D 移动，空格二段跳，落地后 E 交互。路线和测试见[第五关试玩说明](第五关试玩说明.md)。当前主角在 `Assets/HajimiV11/`，请勿直接覆盖为其他版本。

## 协作

每个任务从最新 origin/main 新建一个分支，先在 Issue 认领场景和文件，按 [AGENTS.md](AGENTS.md) 检查，再提交面向 main 的 Pull Request。由另一人复核，组长合并。不要在 main 直接开发。

| 岗位 | 分支示例 | 修改范围 |
| --- | --- | --- |
| 美术、素材与优化 | art/l05-stars-12 | 指定美术文件，如 Assets/Meow05/StarArt/ 下的贴图。优化场景前先完成交接 |
| 开发 A、B、C | dev-a/l05-route-13 | 各自认领的关卡。其余前缀为 dev-b 和 dev-c，关卡编号按任务分配 |
| 关卡设计 | design/l05-map-14 | Docs/Design/ 下的草图、参数、路线和验收条件 |

设计先写验收条件，开发完成可玩路线，美术接手优化，设计与开发复测。共享主角、Packages 和 ProjectSettings 的调整要单列任务。版本以合并后的 main 提交为准，试玩包作为 Release 附件单独管理。
