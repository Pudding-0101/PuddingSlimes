# 史莱姆 · PuddingSlimes

布丁制作的《缺氧》Windows 模组，需要《眼冒金星！》DLC。你可以在凝露星开局，饲养史莱姆，探索皇族航天，或为仿生史莱姆分配工作。

**主分支当前为 0.6.1 R42-Dev 开发源码（`112497e`，湿谷化学测试版 2.9）。** 请从 `main` 构建 R42-Dev。下方的试玩安装包和 R34 源码归档均为较早版本。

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
| 下载固定版本的源码 | [Slime-0.6.1-R34-Source.zip](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.6.1/Slime-0.6.1-R34-Source.zip) |
| 直接安装原试玩版 | [Slime-0.6.1-Playtest.zip](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.6.1/Slime-0.6.1-Playtest.zip) · [版本说明](https://github.com/Pudding-0101/PuddingSlimes/releases/tag/v0.6.1) |

## 协作与自动检查

请从最新的 `main` 创建工作分支，向 `main` 提交 PR，等维护者审核并确认检查通过后再合并。请勿强制推送或删除主分支。当前这些约定由协作者执行，GitHub 未强制拦截。

[Slime CI](https://github.com/Pudding-0101/PuddingSlimes/actions/workflows/ci.yml) 在推送 `main` 时运行，配置上也面向针对 `main` 的 PR；但截至 2026-12-23 的审计，已合并 PR 的 head 上未观察到 check-run。合并前请以本地检查结果或维护者确认的 CI run 为准。Windows 上可用 `.\build.ps1 -OfflineChecks` 复现规则、仿生调度及动画资源检查。完整模组编译、中英文 API 检查和实机测试需要本机游戏环境。CI 不会发布版本。发布前的人工清单见 [docs/RELEASING.md](docs/RELEASING.md)。

## 构建源码

安装 .NET 8 SDK 和游戏本体及 DLC。在 PowerShell 中运行以下命令，将游戏路径改为自己的安装目录。

```powershell
git clone --branch main https://github.com/Pudding-0101/PuddingSlimes.git
Set-Location PuddingSlimes
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Game "D:\SteamLibrary\steamapps\common\OxygenNotIncluded"
```

如果下载了 R34 源码压缩包，解压后进入包含 `build.ps1` 的 `Slime` 目录，只需运行最后一行。构建资源位于 [mod](mod) 和 [delivery](delivery)，游戏程序集从本机读取。

## 安装与存档

1. 退出游戏并备份存档。**R34 首次读档会重置旧仿生机体的成长经验与成长加点，保留已安装芯片及其配点。** 建议先用存档副本测试。
2. 将旧模组目录移到游戏模组目录之外。将构建生成的 `build\PuddingSlimes` 或试玩包内的 `PuddingSlimes` 文件夹复制到 Windows 文档目录下的 `Klei\OxygenNotIncluded\mods\local\`。
3. 确认 `PuddingSlimes` 内有 `mod.yaml` 和 `PuddingSlimes.dll`，启动游戏并在模组菜单中启用。

截至 2026-12-23，`main` 的 R42-Dev 只完成了离线检查与静态审计；本机未执行完整模组编译或启动验证。完整游玩流程和旧存档兼容性仍需实机验证。

[开发进度与生态设计](PROGRESS.md) · [历史版本记录](README.history.md) · [English guide](README.en.md)
