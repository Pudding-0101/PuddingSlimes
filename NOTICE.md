# PuddingSlimes 使用许可与来源

先按文件用途确定许可，再核对其中的第三方内容。两项许可分别适用，不能任选其一。各作者保留对自己贡献的权利，见[贡献者](CREDITS.md)。

## 软件 · MPL-2.0

以下范围内由项目贡献者享有授权权利的软件适用 [Mozilla Public License 2.0](LICENSE)。

- `src/`、`tests/`、`tools/`、`movie/` 中的 C#、Python、JavaScript、PowerShell、项目文件、依赖配置和测试数据。
- 根目录的 PowerShell 脚本、`global.json`、`.gitignore` 和 `.github/workflows/` 中的工作流。
- `mod/` 的模组配置和世界生成 YAML、`docs/experiments/` 中的交互程序，以及本项目编写的可执行逻辑。

> This Source Code Form is subject to the terms of the Mozilla Public
> License, v. 2.0. If a copy of the MPL was not distributed with this
> file, You can obtain one at https://mozilla.org/MPL/2.0/.

允许商业使用软件。对外分发受许可的源码文件及其修改时，须按 MPL-2.0 提供这些文件。分发 DLL 时应告知接收者如何取得相应受许可源码，包括对这些文件的修改。使用与该版本对应的源码附件或可访问的固定提交链接。

## 作品 · CC BY-NC-SA 4.0

[素材与文档许可](LICENSE_ASSETS.md)列出适用范围、署名方式和例外。工具的许可与工具产出的美术、音乐和影片分别判断。代码中单独可识别的原创剧情、百科正文及翻译按作品许可使用，程序逻辑仍适用 MPL-2.0。

## 外部内容与依赖

| 来源 | 关联位置与用途 | 使用边界 |
| --- | --- | --- |
| [Klei Entertainment](https://store.steampowered.com/eula/457140_eula_0) | 游戏程序集、游戏内名称、画面、原版图像、声音与动画 | 由游戏提供或受原权利约束。项目不授予原游戏内容、商标或标识的权利。 |
| [Unity](https://unity.com/legal)、[Harmony](https://github.com/pardeike/Harmony)、[FMOD](https://www.fmod.com/) | `build.ps1` 引用本机游戏环境中的程序集 | 引用不改变原许可。发布包不应复制游戏安装目录的程序集。 |
| [.NET](https://github.com/dotnet/sdk)、[Roslyn](https://github.com/dotnet/roslyn)、[PyYAML](https://github.com/yaml/pyyaml) | 构建、翻译工具与离线验证 | 由开发环境或 CI 提供，分别遵循上游许可。 |
| [@napi-rs/canvas](https://github.com/Brooooooklyn/canvas)、[NumPy](https://numpy.org/)、[FFmpeg](https://ffmpeg.org/legal.html) | 美术工具、配乐脚本和影片编码 | 工具本身不在项目授权范围。分发工具时另行核对版本、构建方式和上游条款。 |

上表记录依赖关系，不能作为某张图片或某段录音的授权证明。新增外部内容时，按路径记录作品名、作者、原始链接、许可版本、修改和再分发依据。未经核实的第三方文件不得随包发布。

## 素材来源与使用边界

维护者确认，除游戏画面和运行时引用外，仓库、历史试玩包和美术归档中的美术与音视频由项目成员制作或生成，团队有权公开分发。以下按来源说明可复用范围，旧版本的许可范围见下节。

| 路径 | 来源和使用方式 |
| --- | --- |
| `mod/anim/`、`delivery/anim/`、`mod/icons/`、`mod/portraits/` 及独立贴图 | 项目制作的角色、物品、建筑和地形资源。部分图像由生成工具辅助制作，其中带有 OpenAI 来源信息的图像保留了原有标记。参见 [OpenAI 使用条款](https://openai.com/policies/terms-of-use/)。 |
| [锡火山](src/Worldgen/TinVolcanoSkin.cs) | 随模组提供独立的备用动画。游戏运行时可读取玩家已安装的原版金火山动画并重新着色。原版动画、符号和纹理不在项目授权范围内。 |
| `mod/movies/Anomaly*` | 团队制作的过场、音效与配乐。见[配乐脚本](movie/score.py)及[影片工具](movie/)。不授予原版游戏影片或音乐的使用权。 |
| `docs/workshop/`、`docs/updates/` | 模组演示、截图和介绍材料。游戏画面中属于 Klei 的部分不受本项目的知识共享许可覆盖，不能据此提取、再授权游戏资源。 |

发布或改编模组前请阅读 [Klei 模组与用户生成内容指南](https://support.klei.com/hc/en-us/articles/27787028069012-General-Mod-and-UGC-Guidelines)。若引入外部作品，请提供对应作者的授权链接或适用的公共许可链接，并按要求署名。项目许可仅在贡献者有权授予的范围内适用。

## 版本范围

适用于随附本声明的版本。旧标签、已发布附件、独立 Wiki 和 `archive/vale-next` 分支不因本次声明自动换证。许可正文和第三方声明保留各自的条款。
