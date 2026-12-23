# 发布清单与版本对应规则（Releasing）

本文件是人工发布清单，不代表已有自动化发布流程或平台门禁。截至 2026-12-23，仓库没有 release 工作流，`main` 也没有可用的标签保护/rulesets（私有免费仓库接口 403）；发布必须由维护者在完整验证后手动执行，并在发布前取得明确确认。

## 1. 当前已知历史问题（v0.6.1）

- tag `v0.6.1` 指向 `a7aaf5a`（2026-12-20 的一个文档提交），该提交**没有 `build.ps1`**；Release 发布于 2026-12-20，而 `0.6.1 R34` 的源码提交 `c348edb` 直到 2026-12-21 才提交。
- 这次发布早于对应源码约 17.5 小时，因此 `v0.6.1` 的 Playtest/源码资产**不能从该 tag 直接复现**；`mod/mod_info.yaml` 的 `version` 仍为 `0.6.1`，R34/R41/R42 等修订号只出现在提交与归档名称中。
- 当时的 Release 只给 Playtest 一个 SHA-256，没有覆盖全部资产的 `SHA256SUMS.txt`，也没有发布工作流。历史 tag 与 Release 不应为了“修好”而移动或重写；如需可复现构建，应发布新的修订版本，并在 release body 中说明旧版的限制。

## 2. 版本号与 tag 规则（建议，需维护者确认）

- `mod/mod_info.yaml` 的 `version` 保持游戏模组使用的语义版本（当前为 `0.6.1`）；修订号 `R<N>` 不写入该字段，而是写入提交信息、Release 标题/正文和资产文件名（例如 `Slime-0.6.1-R42-Dev-Playtest.zip`）。
- **一个已发布版本一个 tag，tag 打在包含 `build.ps1`、源码与构建资源的源码提交上**，并确保打包来源就是该 tag。不要用纯文档提交或打包后的提交打 tag。
- 仅修订号变化时，建议新 tag 采用 `v0.6.1-r42` 这类可区分的名称（需维护者确认命名）；已有 `v0.6.1` 不移动、不复用给新源码。
- tag 发布后不移动、不删除；修正必须通过新版本发布。

## 3. 发布前验证（按顺序）

在待发布的源码提交（不是文档提交）上执行：

1. 确认分支、提交与 `mod_info.yaml`：
   ```powershell
   git status --short
   git rev-parse HEAD
   Get-Content .\mod\mod_info.yaml -Encoding utf8
   ```
2. 运行离线检查并保存输出摘要/退出码：
   ```powershell
   .\build.ps1 -OfflineChecks
   ```
   2026-12-23 在 `main` `112497e` 的实测基准：218 套 KAnim、10092 段动作、266885 帧、739 个资源文件、79 处源码 KAnim 引用（31 个建筑蓝图、42 帧独立放置帧）；该检查**不编译模组、不跑游戏 API**。
3. 在装有《缺氧》+《眼冒金星！》和 .NET 8 SDK 的机器上运行完整构建（同时编译 `PuddingSlimes.dll` 并运行中英文 API 检查）：
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Game "<游戏目录>"
   ```
   记录中英文 API 检查结果、构建输出与任何未执行项。当前本机审计环境**未完成这一步**，因此 R42-Dev 不能被声称为“已验证可发布”。
4. 如涉及存档、玩法、剧情或影片回退，按 issue 要求进行实机/旧档测试（建议用存档副本），记录游戏版本与步骤；未执行就明确写“未验证/未执行”，不得写成通过。

## 4. 生成资产

以下命令是参考命令，路径/名称按待发布版本替换；执行前确认工作区干净、tag 已确定。

```powershell
$tag = 'v0.6.1-r42'   # 示例，按第 2 节确认后的实际 tag 替换
$rev = 'R42-Dev'
git status --short
git archive --format=zip --prefix=Slime/ -o "Slime-0.6.1-$rev-Source.zip" $tag
# 完整构建成功后，build\PuddingSlimes 是可直接放入 mods\local 的模组目录
Compress-Archive -Path .\build\PuddingSlimes -DestinationPath "Slime-0.6.1-$rev-Playtest.zip" -Force
```

资产要求：

- **源码包**：来自与 tag 相同的提交，包含 `build.ps1`、`src/`、`tests/`、`mod/`、`delivery/`、`tools/` 等构建资源；不要把 `build/` 产物、个人存档、程序集或凭据打入源码包。
- **安装包（Playtest）**：来自同一提交的完整构建输出 `build\PuddingSlimes`，包含 `mod.yaml` 与 `PuddingSlimes.dll`；只包含模组目录，方便解压到 `mods\local`。
- **校验文件**：至少为本次全部资产生成 `SHA256SUMS.txt`（`SHA-256`），并在 Release 正文中指向它；不要只给某一个资产写 hash。

```powershell
Get-FileHash -Algorithm SHA256 "Slime-0.6.1-$rev-Source.zip","Slime-0.6.1-$rev-Playtest.zip" |
  ForEach-Object { "{0}  {1}" -f $_.Hash.ToLower(), [IO.Path]::GetFileName($_.Path) } |
  Set-Content -LiteralPath SHA256SUMS.txt -Encoding ascii
Get-Content -LiteralPath SHA256SUMS.txt
```

## 5. 创建 Release（人工确认后）

1. 确认 tag 指向第 3 步验证的提交，且资产来自同一提交。
2. 在 GitHub 创建 Release（或由维护者执行 `gh release create <tag> <资产...> --title "<标题>" --notes-file <说明>`），附带源码包、安装包、`SHA256SUMS.txt`。
3. Release 正文至少写明：
   - 版本/修订号与对应提交/tag；
   - 离线检查、完整构建、中英文 API、实机/旧档的执行情况与未验证项；
   - 资产列表与 `SHA256SUMS.txt` 位置；
   - 已知问题与回滚/兼容说明；
   - 若仍是试玩版，明确“试玩版”与存档备份提示。
4. 不要启用自动合并、不要跳过人工检查；平台保护不可用期间，由维护者人工确认。

## 6. 发布后核对

- 从 Release 重新下载全部资产，按 `SHA256SUMS.txt` 校验通过。
- 用源码包做干净解压，在装有游戏环境的机器上运行 `.\build.ps1 -OfflineChecks` 与完整构建，确认能复现发布包；至少核对 `mod.yaml`、`PuddingSlimes.dll` 与资源计数。
- 把本次发布对应的 tag、提交、资产 hash、验证结果和未验证项写入 Release 正文或项目进度文档；不要只在聊天中留记录。

## 7. 当前缺口

- 没有自动 release 工作流，也没有自动编译/API 检查作为必过门禁；本清单依赖人工执行与复核。
- 标签保护/必过检查需要在仓库公开或升级套餐、并排查 fork PR 未生成 check-run 后另行配置；条件变化时更新本文件。
- 本文件写入时未执行任何发布、推送或 tag 操作；`v0.6.1` 的历史不可复现问题仍然存在。
