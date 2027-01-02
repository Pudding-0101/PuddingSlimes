# 文档导航

> **English**: [`README.en.md`](README.en.md) · 根门面：[`README.md`](../README.md) / [`README.en.md`](../README.en.md)
>
> 本目录按「一类文档一个去处」组织：**版本历史进 CHANGELOG，安装获取进 INSTALL，反馈进 SUPPORT，工坊介绍进 workshop/**。根 README 只做入口，不重复这些细节。

## 从需求找入口

| 你想…… | 先读 | 内容 |
|---|---|---|
| 30 秒了解游戏内容与玩法亮点 | [工坊介绍稿 · 中文](workshop/Workshop-zh.md) · [English](workshop/Workshop-en.md) | 配图介绍：牧场、化学、酿造、贸易、爆震、星际运输、皇族剧情、火箭与成就 |
| 安装、卸载、选工坊还是本地版、升级与存档 | [INSTALL.md](INSTALL.md) · [English](INSTALL.en.md) | 获取方式表、安装步骤、升级注意、沙盒起步、校验 |
| 查某个版本改了什么 | [CHANGELOG.md](CHANGELOG.md) · [English](CHANGELOG.en.md) | 0.8.7 起逐版摘要，链接到 `updates/` 原文 |
| 查逐版完整说明 | [updates/](updates/) | 0.7.0 至 0.8.7 中英逐版原文、R43 日志、湿谷开发进度 |
| 报错、崩溃、提 Issue 前准备什么 | [SUPPORT.md](SUPPORT.md) · [English](SUPPORT.en.md) | 游戏版本/DLC/日志清单、GitHub 与 Steam 入口 |
| 自己编译源码 | [BUILD.md](../BUILD.md) | 构建命令、资源清单与测试入口 |
| 参与开发、评审与发布流程 | [CONTRIBUTING.md](../CONTRIBUTING.md) · [governance.md](governance.md) · [RELEASING.md](RELEASING.md) | 分工、PR 检查、评审清单、发布清单 |
| 查旧版（0.5.26 及更早）与历史进度 | [README.history.md](../README.history.md) · [PROGRESS.md](../PROGRESS.md) | 历史版本记录与开发进度快照，不代表当前实现 |
| 查软件/素材许可与署名 | [NOTICE.md](../NOTICE.md) · [LICENSE_ASSETS.md](../LICENSE_ASSETS.md) · [CREDITS.md](../CREDITS.md) | MPL-2.0 / CC BY-NC-SA 4.0 范围与贡献者 |
| 查社区译文怎么写 | [玩家翻译指南](../mod/translations/README.md) · [模板](../mod/translations/template.pot) · [韩语示例](../tools/Localization/ko.example.po) | `.po` 配置与格式规则 |
| 查某版发布包与校验值 | [releases/](releases/) | `SHA256SUMS.txt` 与 `runtime.json` |

## 目录结构

| 位置 | 放什么 | 更新规则 |
|---|---|---|
| `docs/` 顶层 | 常青用户文档（CHANGELOG / INSTALL / SUPPORT）与维护文档（BUILD 在根、RELEASING / governance 在此） | 随版本更新；中英同名成对（`*.en.md`） |
| `docs/workshop/` | 当前 Steam 创意工坊介绍稿（中/英）与 `images/` 配图 | 改介绍时两份对照同步；配图共用同一目录。取代旧的 `0.7.0/` 介绍稿（历史见 git） |
| `docs/updates/` | 逐版发布说明原文（中/英） | 发版时新增；不手改已发布历史 |
| `docs/releases/` | 每版发布产物清单、SHA256SUMS、runtime.json | 发版流程生成，见 RELEASING.md |
| `docs/experiments/` | 交互实验页面 | 与模组运行无关 |
| `README.history.md` / `PROGRESS.md`（仓库根） | 0.5.26 及更早历史、开发进度快照 | 只读历史；新内容写 CHANGELOG 或 updates |

## 写作约定

- 根 README 是**入口页**，不放版本公告长表、安装步骤全文、排错长表和数值细节；新增内容先问「该住哪个文档」。
- 带版本号的变更写 `CHANGELOG.md` + `updates/`，不在 README 复述。
- 中英文档成对维护：中文 `X.md`、英文 `X.en.md`，结构与事实一致。
- 历史快照（`README.history.md`、`PROGRESS.md`）开头标明性质，不作为当前实现依据。
