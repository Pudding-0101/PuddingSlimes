# slime | 史莱姆 0.6.1 R34
作者：布丁

## 从源码构建

在 Windows 安装 .NET 8 SDK、《缺氧》和《眼冒金星！》。解压后，在本目录用 PowerShell 运行以下命令，把 -Game 改为实际游戏目录。

    powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Game "D:\SteamLibrary\steamapps\common\OxygenNotIncluded"

输出位于 build\PuddingSlimes。将这个文件夹放到文档下的 Klei\OxygenNotIncluded\mods\local。勿把源码目录当成安装版。游戏程序集由脚本读取本机安装，未随包分发。

src 包含模组 C# 源码，tests 包含测试，mod 和 delivery 合起来提供全部构建资源。movie 保留制作辅助脚本，重新制作影片需要另备工具和制作素材，正常编译直接使用已打包的成片。部分历史设计文档描述早期版本，以源码为准。

## 地图

src\Dewdrop.cs 在游戏加载地形配置时注册独立星群，无需覆盖游戏原文件。地图测试可单独用 .\TestMap.ps1 -Game "游戏路径" 运行，使用 .NET 8 和本机游戏配置。测试不包含 Unity 内实际开局。
