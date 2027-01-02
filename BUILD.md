# slime | 史莱姆 0.8.7
作者：布丁

## 从源码构建

在 Windows 安装 .NET 8 SDK、《缺氧》和《眼冒金星！》。解压后，在本目录用 PowerShell 运行以下命令，把 -Game 改为实际游戏目录。

    powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Game "D:\SteamLibrary\steamapps\common\OxygenNotIncluded"

输出位于 build\PuddingSlimes。将这个文件夹放到文档下的 Klei\OxygenNotIncluded\mods\local。勿把源码目录当成安装版。游戏程序集由脚本读取本机安装，未随包分发。

src 包含模组 C# 源码，tests 包含测试，mod 和 delivery 合起来提供全部构建资源。movie 保留制作辅助脚本，重新制作影片需要另备工具和制作素材，正常编译直接使用已打包的成片。部分历史设计文档描述早期版本，以源码为准。

## 地图

src\Worldgen\Dewdrop.cs 在游戏加载地形配置时注册独立星群，无需覆盖游戏原文件。地图测试可单独用 .\TestMap.ps1 -Game "游戏路径" 运行，使用 .NET 8 和本机游戏配置。测试不包含 Unity 内实际开局。

## 源码与测试目录

- 核心入口和共用规则在 src/Core，普通史莱姆在 src/Slime，王室剧情在 src/Royal，仿生机体在 src/Bionic。
- 地图生成在 src/Worldgen，火箭和太空采集在 src/Space，建筑与材料在 src/Content。
- 百科在 src/Codex，图标与动画绑定在 src/Presentation。跨功能的分部类随各自功能归档。
- 单元测试按功能放在 tests 下，资源检查在 tests/Assets，游戏程序集相关检查在 tests/Game，世界列表在 tests/Data。MapTestEntry 仅供两个地图检查单独编译，正式构建使用 src/Core/Entities.cs 中的入口。

在项目根目录运行以下命令。离线检查不依赖游戏安装，地图检查需要本机游戏文件。离线检查不复制 `mod/movies` 下约 107 MB 的过场影片，只核对源影片清单；因此 `build/offline/PuddingSlimes` 不含 `movies`，仅用于检查，不能直接装入游戏。KAnim、图标/头像、模板与清单仍完整校验（`verify-offline.ps1` 做一次源↔包 SHA-256 比对）。完整构建仍复制全部影片并保留原有的逐文件 SHA-256 复制校验。

    ./build.ps1 -OfflineChecks
    ./TestMap.ps1 -Game $Game
    ./tests/TestDewdropTerrain.ps1 -Game $Game
    ./TestStartFauna.ps1 -Game $Game
    ./TestTitanium.ps1 -Game $Game

将 $Game 设为上文的游戏目录。完整构建也会检查游戏 API。构建只从 src 递归收集源码，按文件名和路径排序，避免移动目录改变编译次序。

本轮验证的资源计数和测试范围见[开发进度](PROGRESS.md)。

## 只下载当前源码

```powershell
git clone --depth 1 --single-branch --branch main https://github.com/Pudding-0101/PuddingSlimes.git
```

`mod/` 与 `delivery/` 已包含构建所需的全部素材。`archive/vale-next` 保存[独立美术包](https://github.com/Pudding-0101/PuddingSlimes/tree/8b378727be901d441ec528fa4dcea4ee8be526f8/art/vale-next)，共 203 个文件，67,696,005 字节。它保留了 `112497e` 中 `art/vale-next/` 的原始路径、演示、动画及校验文件。预览材料与游戏内实际使用的素材可独立演进。

只需要当前版本时使用上面的浅克隆命令。完整克隆仍包含早期历史，已有克隆也会保留先前下载的对象。

## 离线轮廓工具

0.8.7 已包含调整后的 17 张图集，常规构建可直接使用。若要复现轮廓处理，请从 [0.8.6 源码包](https://github.com/Pudding-0101/PuddingSlimes/releases/download/v0.8.6/PuddingSlimes-0.8.6-Source.zip) 取出原始的 `mod/anim/assets` 目录。在 Windows 上使用引用 System.Drawing 的 C# 编译器单独编译 `tools/KAnimContour.cs`，依次传入原始图集目录、尚未创建的输出目录和 `tools/KAnimContour.tsv`。

清单中的 `before` 和 `after` 分别记录处理前后的 PNG SHA-256。工具会先核对输入摘要，保留原始图集并将结果写到新目录。
