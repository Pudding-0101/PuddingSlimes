# 贡献流程与治理过渡（Governance）

本文件补充 [CONTRIBUTING.md](../CONTRIBUTING.md)，说明当前仓库在平台门禁可用之前的受理方式、标签建议与人工检查清单。

> 适用基线：`main` = `112497e`（0.6.1 R42-Dev 2.9，2026-12-23）。流程现状与平台限制来自 2026-12-23 的只读审计（审计时基线为 `2c4c96c` / R41）；R42 未改动 README、PR 模板、CI 工作流、标签或仓库设置，故本文件的规则与人工过渡结论不变。本文件不创建标签、不修改仓库设置、不改动工作流。

## 1. 现状：人工过渡，不是平台门禁

- 仓库为**私有免费仓库**；`main` 当前未设置分支保护；调用 GitHub rulesets 接口返回 403，提示需要 GitHub Pro 或公开仓库。
- Slime CI 工作流已配置针对 `main` 的 `pull_request` 触发，但审计时此前 4 个已合并 PR 的 head 上未观察到 check-run，也未观察到 `pull_request` 事件运行；只看到 push `main` 的 CI 运行。fork PR 为何未在 PR head 生成检查，根因仍待查。
- 仓库目前只有 GitHub 默认的 10 个标签，没有 `status:*`、`area:*`，也没有自动 issue-claim 门禁、CODEOWNERS 或受理工作流。
- 因此 [CONTRIBUTING.md](../CONTRIBUTING.md) 中的“先受理再开 PR”“独立行 `Refs/Closes`”“非作者 review”“作者不自合”“等检查”等要求，目前都依靠维护者人工执行。**GitHub 不会拦截违反这些要求的 PR；不得对外声称平台门禁已经生效。**

## 2. 标签建议（尚未创建，需维护者决定）

| 标签 | 建议用途 |
|---|---|
| `status:needs-triage` | 新建 issue 待维护者分诊；可由人工在分诊前添加 |
| `status:accepted` | 维护者已受理并确认范围，可与指派（assignee）同时使用 |
| `status:declined` | 不受理或暂不处理，需在评论中说明原因 |
| `area:perf` | 性能相关 |
| `area:security` | 安全相关 |
| `area:save` | 存档兼容/存档读写相关 |
| `area:ci` | CI、构建、离线检查相关 |
| `area:docs` | 文档与模板相关 |

- 现有的 `bug`、`enhancement`、`documentation`、`question` 等默认标签可继续用于类型标注。
- 标签创建前，受理状态以维护者的 issue 评论和 assignee 为准；不要把“待审计/待受理”只写在标题里。
- 标签的创建、改名与权限由维护者在仓库设置中手动完成；本文件只是建议，不代表标签已存在。

## 3. 维护者受理评论模板

```markdown
感谢提案。采纳 <P0/P1/P2 范围>；<排除项与原因>。请按以下约束实施：

- 一 PR 一事；如拆多个 PR，请按 <顺序> 提交
- 不引入额外依赖；使用现有工具 <tools/...>
- 不改 <namespace/staticID/存档字段/资源>
- 验证要求：<离线命令/本机构建/实机/旧档>

受理状态：已加 `status:accepted`；指派给 @<login>。
```

（标签尚未创建时，把最后一行改为“受理状态：已受理；指派给 @<login>”，并保留评论作为受理记录。）

## 4. 合并前人工检查清单

- [ ] 外部贡献者的 issue 已由维护者受理并指派（owner / `write`+ 协作者按豁免规则说明）
- [ ] PR 正文有独立行 `Refs #N` 或 `Closes #N`；一 PR 一 issue/一件事
- [ ] 维护者要求拆分时，已按要求拆分或调整范围
- [ ] 离线检查（`.\build.ps1 -OfflineChecks`、涉及 YAML 时 `python tools/validate_yaml.py`）结果已贴出且通过
- [ ] 涉及游戏接口时，本机完整构建与中英文 API 检查结果已贴出；未执行的项目已如实标明
- [ ] 涉及存档/玩法时，实机结果与未验证项已如实写明（未实机 ≠ 通过）
- [ ] 至少一名非作者 review 通过；作者没有自合（紧急例外有记录）
- [ ] PR head 的检查结果已确认通过；没有 check-run 时，维护者已确认本地结果/CI run 并留痕
- [ ] 未包含游戏程序集、个人存档、凭据、生成的安装包或构建产物

## 5. 启用平台门禁的前置条件（尚未完成）

1. 仓库转为公开，或升级到支持 rulesets 的 GitHub 套餐；
2. 排查并修复 fork PR 未在上游生成 check-run 的原因；
3. 配置 `main` 分支保护/rulesets，把离线 CI 检查设为 required check；
4. 评估并部署自动 issue-claim 检查（参考外部项目的受理 + 指派门禁做法），明确 owner/write+ 豁免范围；
5. 在仓库设置中创建 `status:*`/`area:*` 标签，评估 CODEOWNERS 与受理自动化；
6. 更新 `CONTRIBUTING.md`、PR/issue 模板和 README 的协作说明，再向贡献者宣布平台门禁已生效。

第 6 步完成前，所有门禁都只是人工约定。

## 6. 流程演练与验收

按 issue #15 的验证建议，待维护者执行一次演练：

1. 新开一条 issue（使用模板）→ 维护者评论受理并指派；
2. 新开一条测试 PR，正文含独立 `Refs #N` 行；
3. 由非作者的维护者/协作者 review 通过；
4. 确认 PR head 出现 check 结果（或记录为何未出现及替代确认方式）；
5. 合并并确认 `Closes`/`Refs` 对 issue 的作用。

**本修复未执行演练**：不创建 issue/PR、不推送、不修改仓库设置、不改变标签；因此“模板在 GitHub 新 issue/新 PR 页面是否按预期展示”需要在合并后由维护者按上述步骤确认。本修复也未进行实机测试（纯文档/模板改动）。
