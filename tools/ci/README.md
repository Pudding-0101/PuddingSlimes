# 史莱姆启动回归

常规 push 和 PR 在 GitHub 的 Windows 环境检查 YAML、翻译、玩法、资源及启动日志判定。每个 v 标签还会检查同版本的 docs/releases/vX.Y.Z/runtime.json 是否覆盖五项、源码摘要一致、没有错误和非零退出码。云端校验记录，游戏运行在装有正版《缺氧》的 Windows 测试机上。

## 本机运行

使用独立测试账号和空闲的交互桌面。先登录 Steam，安装全部 DLC、Moono、.NET SDK 8、Python 3.12 及 tools/requirements-ci.txt 的依赖。启动过游戏并在模组菜单设好要对照的组合。退出原版和 Moono。请勿在测试期间手动启动游戏。存档参数应使用可测试的本地旧档，测试程序只读取其副本。

```powershell
./tools/ci/run-game.ps1 -Game $env:ONI_GAME -Moono $env:ONI_MOONO -LegacySave $env:ONI_TEST_SAVE -Results D:\SlimeTests\run001
```

- 原版仅眼冒金星、原版全 DLC、Moono 全 DLC 加当前启用的其他模组分别验证冷启动。候选包临时安装到 PuddingSlimesCI，原有史莱姆副本临时停用。
- 新世界使用原版眼冒金星砂岩星群，验证进入游戏和选人界面。旧档使用原版全 DLC 和当前模组组合，验证复制人、地图和星体。仅两项世界测试会额外加载 SlimeSmokeDriver，驱动不会进入发行包。
- 扫描加载失败、异常、自动禁用、实际 DLC 和模组列表、补丁就绪、成幼体注册、主菜单和场景。到达目标后继续观察 12 秒。超时、缺日志、进程提前退出和异常退出均失败。
- 结果目录必须是新路径。每轮结束核对设置恢复。电脑意外重启或同时启动其他游戏时，先退出所有游戏，再按该轮 backup/restore.json 核对并恢复 kplayerprefs.yaml 和 mods/mods.json，确认临时模组目录及 world-cache。不要提交日志、模组列表或存档。
- 按版本提交仅含摘要的 runtime.json。发布后等 Klei 同步，再给相同命令加 -WorkshopOnly，换新的结果目录，直接测试工坊订阅版。此时没有辅助模组。

## GitHub Actions

可在主分支的 Slime CI 选择 Run workflow 并启用 run_game。此项需要带 oni-test 标签、限制为可信工作流的隔离 Windows 测试机，使用独立的 Steam 测试环境。配置 ONI_GAME 为安装目录、ONI_MOONO 为启动程序、ONI_TEST_SAVE 为回归存档。没有此环境时使用上述本机命令。禁止将个人游戏桌面作为开放的公共 PR 执行器。结果摘要保留在测试机，工作流不会上传个人日志或游戏程序集。
