# 史莱姆 · PuddingSlimes

**[0.8.7 · 储酒桶连续陈化与培养皿优先级调整](docs/updates/0.8.7.md)**
[下载 Windows 安装包](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.8.7/PuddingSlimes-0.8.7.zip) · [安装说明](mod/INSTALL.txt)

**[0.8.6 · 储酒桶自动出酒与炽钢史莱姆修复](docs/updates/0.8.6.md)**

**[0.8.5 · 史莱姆掉落与使用说明精简](docs/updates/0.8.5.md)**

**[0.8.4 · 仿生史莱姆新任务与酿酒建筑选材](docs/updates/0.8.4.md)**

**[0.8.3 · 泡泡史莱姆与藻类光合反应器](docs/updates/0.8.3.md)**

**[0.8.2 · 气态相变、TNT 发射保护与启动优化](docs/updates/0.8.2.md)**

**[0.8.1 · 原版启动修复](docs/updates/0.8.1.md)**

布丁制作的《缺氧》Windows 模组，需要《眼冒金星！》DLC。包括皇族在内，你能遇见 22 种史莱姆。你可以在凝露星开局，饲养史莱姆，探索皇族航天，或为仿生史莱姆分配工作。

**[0.7.0 · 科技树与百科优化](docs/updates/0.7.0-codex.md)**
科技树悬停提示简述用途。百科按主题列出操作细节，并补充 19 种史莱姆的掉落质量。

**[0.7.0 · 社区翻译支持](docs/updates/0.7.0-translations.md)**
从[翻译模板](mod/translations/template.pot)开始，或参考[韩语示例](tools/Localization/ko.example.po)。可以只翻译一部分。安装步骤见[玩家指南](mod/translations/README.md)。

**[0.7.0 · 富钛星残骸](docs/updates/0.7.0-remnant.md)**
实验室开局新增四块真空隔开的残骸、应急技术档案库，以及前往凝露星碎片和霜脊星的航线。

**[0.7.0 补充更新 · 种子补给与新餐点](docs/updates/0.7.0-food.md)**
所有开局均有机会从打印舱获得六种种植材料。普通史莱姆凝胶可以配制稀释凝胶液，厨房新增两道甜点和两款果饮。

**[0.7.0 化学&酿造](docs/updates/0.7.0.md)** 从湿谷和硫磺海采集原料，研究化学与酿酒技术，在无限贸易站出售成品。分馏塔尚未开放。

本地编译请参考[构建说明](BUILD.md)。升级前请备份存档，工坊版和本地版只启用一份。

[工坊介绍与配图](docs/workshop/0.7.0/Workshop-zh.md) · [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3860300081)

## R35 至 R42 更新

- R42：更新两阶段逃生、伽马流萤条件、实验体休眠表情与百科；R42-Dev 2.9 新增湿谷植物、化学设备、元素与溶剂换热，分馏暂未开放。
- R41：新增史莱姆与化学建造菜单和百科；修复捕捉取消后的电源按钮、沙盒芯片显示与淹水逃生。
- 仿生史莱姆支持批量供应，修复排队问题，更新建筑的白边蓝图。
- 新增 2×2 仿生史莱姆充电站，支持储存筛选和自动收集，保留旧充电桩兼容逻辑。
- [固态氧化剂舱](皇家航天.md)只显示一个建造按钮。新舱需要 500 kg 皇家合金，另选 100 kg 隔热质或 100 kg 凝釉瓷。旧凝釉瓷舱和在建旧订单保留原有 200 kg 规则，拆除按旧配方返还。
- 保留 [PR #2](https://github.com/Pudding-0101/PuddingSlimes/pull/2) 的加载修复，延后安装矿带补丁，避免过早初始化游戏数据库。

## 获取方式

| 用途 | 获取方式 |
|---|---|
| 参与开发 | 浏览 [C# 源码](src)、[测试](tests) 和 [构建说明](BUILD.md)，或克隆本仓库的 `main` 分支 |
| 下载 0.8.7 源码 | [PuddingSlimes-0.8.7-Source.zip](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.8.7/PuddingSlimes-0.8.7-Source.zip) |
| 直接安装 0.8.7 | [PuddingSlimes-0.8.7.zip](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.8.7/PuddingSlimes-0.8.7.zip) · [安装指南](mod/INSTALL.txt) |

## 协作与自动检查

参与开发请阅读[贡献指南](CONTRIBUTING.md)。外部贡献者先在 Issue 中确认分工。每个 PR 由另一位协作者或维护者评审。

[Slime CI](https://github.com/Pudding-0101/PuddingSlimes/actions/workflows/ci.yml) 检查发往 `main` 的 PR 及主分支推送。Windows 上可用 `.\build.ps1 -OfflineChecks` 复现离线检查。发布时另按[发布清单](docs/RELEASING.md)完成游戏 API、实机和包体核验。

## 构建源码

安装 .NET 8 SDK 和游戏本体及 DLC。在 PowerShell 中运行以下命令，将游戏路径改为自己的安装目录。

```powershell
git clone --depth 1 --single-branch --branch main https://github.com/Pudding-0101/PuddingSlimes.git
Set-Location PuddingSlimes
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Game "D:\SteamLibrary\steamapps\common\OxygenNotIncluded"
```

如果下载了 R34 源码压缩包，解压后进入包含 `build.ps1` 的 `Slime` 目录，只需运行最后一行。构建资源位于 [mod](mod) 和 [delivery](delivery)，游戏程序集从本机读取。

## 安装与存档

1. 退出游戏并备份存档。**R34 首次读档会重置旧仿生机体的成长经验与成长加点，保留已安装芯片及其配点。** 建议先用存档副本测试。
2. 将旧模组目录移到游戏模组目录之外。将构建生成的 `build\PuddingSlimes` 或试玩包内的 `PuddingSlimes` 文件夹复制到 Windows 文档目录下的 `Klei\OxygenNotIncluded\mods\local\`。
3. 确认 `PuddingSlimes` 内有 `mod.yaml` 和 `PuddingSlimes.dll`，启动游戏并在模组菜单中启用。

本轮维护通过离线检查、完整构建和中英文 API 检查。实机游玩和旧档回归待验证。独立的[湿谷美术归档](https://github.com/Pudding-0101/PuddingSlimes/tree/8b378727be901d441ec528fa4dcea4ee8be526f8/art/vale-next)含演示和预览，构建时无需下载。

[开发进度与生态设计](PROGRESS.md) · [历史版本记录](README.history.md) · [English guide](README.en.md)

## 文本与语言

游戏内文字跟随游戏语言：简体中文环境显示中文，其他语言环境显示英文，并可用玩家译文包覆盖（见[翻译说明](mod/translations/README.md)）。网页百科[PuddingSlimes-Wiki](https://github.com/Pudding-0101/PuddingSlimes-Wiki)默认跟随浏览器语言（非中文显示英文），右上角可手动切换中文、英文或中英对照；两边同一条目的说明保持同步。

## 使用许可

项目软件采用 [MPL-2.0](LICENSE)。项目有权授权的原创美术、动画、音视频、剧情和文档采用 [CC BY-NC-SA 4.0](LICENSE_ASSETS.md)。第三方内容保留原条款，使用前请核对[文件范围和外部依赖](NOTICE.md)及[贡献者署名](CREDITS.md)。
