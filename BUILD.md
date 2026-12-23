# slime | 史莱姆 0.6.1 R42-Dev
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

在项目根目录运行以下命令。离线检查不依赖游戏安装，地图检查需要本机游戏文件。

    ./build.ps1 -OfflineChecks
    ./TestMap.ps1 -Game $Game
    ./tests/TestDewdropTerrain.ps1 -Game $Game
    ./TestStartFauna.ps1 -Game $Game
    ./TestTitanium.ps1 -Game $Game

将 $Game 设为上文的游戏目录。完整构建也会检查游戏 API。构建只从 src 递归收集源码，按文件名和路径排序，避免移动目录改变编译次序。

离线检查在 2026-12-23 于 `main` `112497e` 实测通过：218 套 KAnim、10092 段动作、266885 帧、739 个资源文件与 79 处源码 KAnim 引用（31 个建筑蓝图、42 帧独立放置帧）。该检查不编译模组，也不运行游戏 API 或实机测试。
