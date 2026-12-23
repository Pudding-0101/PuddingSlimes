# 贡献指南（CONTRIBUTING）

本文说明 PuddingSlimes 的 issue 受理、PR 提交、验证与合并约定。参与贡献前请先读 [README.md](README.md) 和本文件。

> **当前是人工约定，不是平台门禁。** 截至 2026-12-23 的审计快照，本仓库是私有免费仓库：`main` 未设置分支保护，GitHub rulesets 接口返回 403（提示需 GitHub Pro 或公开仓库）；Slime CI 工作流虽配置了针对 `main` 的 `pull_request` 触发，但此前已合并 PR 的 head 上未观察到 check-run，只看到 push `main` 后的 CI 运行（根因待查）；仓库也没有自动 issue-claim 门禁或 `status:*`/`area:*` 标签。这些规则依靠维护者在评审和合并时人工执行，GitHub 不会自动拦截不合规的 PR。详见 [docs/governance.md](docs/governance.md)。

## 流程概览 / Workflow

1. **开 issue**：外部贡献者先按模板提交 issue；owner 与有写权限的协作者可豁免“先获受理再开 PR”的门禁（见下）。
2. **维护者受理**：维护者确认范围、验证要求并指派作者；标签可用后加 `status:accepted`。
3. **开 PR**：从最新 `main` 建工作分支；PR 正文写独立行 `Refs #N` 或 `Closes #N`；一个 PR 只对应一个 issue、只做一件事。
4. **评审与检查**：至少一名非作者 review；作者不得自合；等待 PR head 检查结果（或维护者确认本地检查结果）。
5. **合并与收尾**：按 `Closes` 自动关闭 issue，或用 `Refs` 并在合并后回写进展。

## 1. 先开 issue / Issue first

- **外部贡献者**（没有本仓库写权限、不是 owner，也不是当前 GitHub 权限为 `write`/`maintain`/`admin` 的协作者）：必须先按 [issue 模板](.github/ISSUE_TEMPLATE/issue.md) 提交 issue，获得维护者受理并指派给作者后，才能创建 PR；未获受理前不要创建 PR（包括 Draft PR）。维护者可要求补充信息，或说明原因后不受理。
- **owner / `write`+ 协作者**：豁免“先获受理再开 PR”的门禁，可直接创建 PR，但仍需遵守本文的 issue 关联、一 PR 一事、评审、等待检查与作者不自合等约定，也建议先开 issue 记录范围。受理、指派和范围确认以维护者在 issue 中的评论为准；如平台限制对外部账号指派，维护者在评论中明确“受理并指派给 @作者”可视为受理/指派记录。
- 受理状态应写在 issue 评论和指派里，不要只写在标题中。标签建立后，维护者受理时加 `status:accepted` 并移除 `status:needs-triage`；不受理时说明原因并加 `status:declined`。在标签创建前，以维护者评论 + assignee 为准（见 [docs/governance.md](docs/governance.md)）。
- 受理只确认当前 issue 的范围和验证要求，不代表同意无限扩大改动范围。

## 2. PR 要求 / Pull requests

- **分支**：从最新的 `main` 创建工作分支，名称建议包含 issue 编号，例如 `fix/<issue>-<主题>`、`docs/<issue>-<主题>`（如 `docs/15-governance`）。请新建独立工作分支，不要把 fork 的 `main` 直接当作 PR head；不要直接向 `main` 推送，也不要强推或删除主分支。
- **关联 issue（必填）**：PR 正文必须有独立行 `Refs #N` 或 `Closes #N`，一行一个 issue：
  - `Refs #N`：部分完成或进行中；
  - `Closes #N`：完整修复，PR 合并后自动关闭 issue。
  不要加“关联 issue：”之类前缀，不要写句号，不要只放在评论或行内文字里；引用父 Epic 不能替代具体的 issue。
- **无对应 issue 的例外**：外部贡献者不得无 issue 直接提 PR。owner/`write`+ 协作者确需这样做的，必须在 PR 正文写明“无对应 issue，原因：……”并事先取得维护者同意；不要把它当作常规路径。
- **一 PR 一 issue / 一件事**：一个 PR 只解决一个 issue、只做一件独立可验证的事，不要顺手格式化或重构无关文件。维护者要求拆分时，必须按拆分后的范围调整或重开 PR，等拆分完成后再合并；确需在同一个 PR 处理多个紧耦合改动的，先在该 issue 评论征得维护者同意，并在 PR 正文写明理由。
- **提交**：提交信息用中文写清改了什么、为什么；涉及 issue 时带上编号（如 `#15`）；按逻辑小步提交，便于审阅和回滚。
- **不要提交**：游戏程序集（DLL）、个人存档、凭据、生成的安装包或构建产物；不要改动 `mod.yaml` 的 `staticID: Pudding.Slimes`，也不要随意更改既有存档字段（确需变更时按 issue 中的兼容方案处理）。

## 3. 验证要求 / Verification

在 PR 正文的验证段贴出实际执行的命令、退出码或关键输出摘要；**未执行不等于通过**，没有实机测试就不要写“已验证”。

- **离线检查**：改动 `src/**`、`tests/**` 或构建脚本时，运行并贴出 `.\build.ps1 -OfflineChecks` 的结果。该检查不编译 mod，也不运行游戏 API 测试。
- **YAML 校验**：改动 `mod/**` 的 YAML 或室内模板时，运行 `python tools/validate_yaml.py`（需要 PyYAML 6.0.3，依赖清单见 `tools/requirements-ci.txt`）。
- **游戏接口**：涉及游戏程序集或游戏接口时，在本机做完整构建并运行中英文 API 检查；示例命令：`powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Game "<游戏目录>"`。需要《缺氧》本体和《眼冒金星》DLC；CI 不会代替这一步。
- **实机与旧档**：涉及存档或玩法时，在本机做实机测试（建议使用存档副本），记录游戏版本、开档/读档步骤和结果。未做或未验证的项目必须单列并写明“未执行/未验证”。
- **CI 的边界**：Slime CI 只做离线检查（`validate_yaml.py`、`.\build.ps1 -OfflineChecks` 和摘要），不会编译 mod、运行中英文 API 检查、实机测试或发布版本；因此“CI 绿”不等于可编译、可运行或可发布。
- **合并前必须确认检查结果**：PR head 的检查应已运行并通过。此前已观察到 PR head 不生成 check-run 的现象（根因待查）；若本次仍没有 PR check，请在 PR 评论贴出本地检查输出或 CI run 链接，并等待维护者确认。不要先合并再等检查。

## 4. 评审与合并 / Review and merge

- **至少一名非作者 review**：合并前至少有一名非作者的维护者或有写权限协作者在 GitHub 上 review 通过（Approve，或明确评论“审核通过”）。作者自己的评论不算独立评审。
- **作者不自合**：PR 作者不得自行合并，owner 也不例外。紧急修复的例外必须在 issue 或 PR 中明确记录原因、范围、验证与事后复核安排，并尽快补上非作者评审；不能把例外当作默认流程。
- **等待检查**：合并前确认 PR head 检查已出且成功；若 PR 上暂时没有 check-run，由维护者确认本地检查或 CI run 结果并在 PR 留痕。不得因为 PR 页面没有显示检查就跳过验证。
- **合并前检查清单**（维护者/评审者）：
  - [ ] 外部贡献者的 issue 已受理并指派；依赖豁免的 PR 已说明原因
  - [ ] PR 正文有独立 `Refs #N` / `Closes #N` 行，且一 PR 一 issue/一件事
  - [ ] 至少一名非作者 review 通过，作者没有自合
  - [ ] 离线检查、游戏接口构建/API、实机与未验证项均已如实填写；无禁止提交的文件
  - [ ] 检查结果已确认；维护者要求拆分时已先拆分
- **合并后**：用 `Closes` 的 issue 会由 GitHub 自动关闭；用 `Refs` 的 issue 保持打开，由作者或维护者在合并后回写进展与证据。需要后续工作时另开 issue 并在原 issue 互链。

## 5. 维护者受理 / Maintainer triage

- 维护者检查 issue 是否包含摘要、现象与证据、位置、影响、建议修复、验证方法、置信度与优先级以及待确认事项，并按 [docs/governance.md](docs/governance.md) 的受理评论模板确认范围、约束和验证要求。
- 受理时：在 issue 评论确认范围并指派作者；标签可用后加 `status:accepted` 并移除 `status:needs-triage`。不受理或暂缓时说明原因；标签可用后加 `status:declined` 或保持待定。
- 评审者如认为 PR 超出受理范围、夹带无关改动或未满足验证要求，应要求拆分/修改或关闭，不得直接合并。

## 6. 当前限制与过渡 / Current limits

- 本仓库目前为私有免费仓库，`main` 没有平台级分支保护，rulesets 不可用；仓库也没有自动 issue-claim 检查、CODEOWNERS 或受理标签。**本文件和模板都是人工约定的起点，不代表平台门禁已经生效。**
- 启用平台门禁的前置条件（尚未完成）：升级 GitHub Pro 或将仓库公开后配置 rulesets/分支保护/必过检查；排查 fork PR 未在上游生成 check-run 的原因；再考虑自动 issue-claim 检查和标签配置。条件变化后应同步更新本文件、模板与 README，不能提前声称门禁已启用。
- 在平台门禁可用之前，维护者需要人工拒绝或退回不符合本文要求的 PR；是否受理、拆分和例外决定都应留下 issue/PR 记录。

## 7. 相关文件

- [docs/governance.md](docs/governance.md)：标签建议、维护者受理评论模板、合并前检查与流程演练步骤
- [.github/ISSUE_TEMPLATE/issue.md](.github/ISSUE_TEMPLATE/issue.md)：issue 模板
- [.github/pull_request_template.md](.github/pull_request_template.md)：PR 模板
- [README.md](README.md)、[BUILD.md](BUILD.md)：构建、安装与存档说明
