---
name: implementation-plans
description: 编写或接手设计规格、实施计划与执行记录，协调阶段依赖与交接。
---

# ape-volo-admin 计划与交接

中大型或跨前后端功能的设计、计划与执行记录集中存放在仓库级 `docs/superpowers/`，不将同一功能拆散到 `backend/` 或 `frontend/`。

| 文档 | 路径 | 内容 |
| --- | --- | --- |
| Spec | `docs/superpowers/specs/YYYY-MM-DD-<feature-name>-design.md` | 为什么做、目标、架构及关键约束 |
| Plan | `docs/superpowers/plans/YYYY-MM-DD-<feature-name>.md` | Phase / Task、文件、接口、模型、依赖、风险及 Task / Phase / Final 验证 |
| Execution Log | `docs/superpowers/executions/YYYY-MM-DD-<feature-name>.md` | 实际完成内容、决策、验证、偏差、问题及下一步 |

- 小型文案、样式和低风险机械修改采用轻量流程，不默认创建 Spec、Plan 或 Execution Log。中大型任务、复杂行为和需要交接的工作按需要形成文档。执行已有计划时必须维护对应 Execution Log。
- 对于需要设计与实施计划的任务，设计规格必须独立写入 Spec，实施计划独立写入 Plan，不以减少重复为由将设计规格合并到 Plan。Plan 必须引用对应 Spec，设计决策在 Spec 维护，Plan 只保留实施所需摘要、步骤与验证安排。
- 设计达成共识且已形成可执行方案时，Agent 应自动创建或更新对应 Spec 和 Plan，并在 Plan 头部明确引用 Spec 的准确路径，不要求用户另行提出生成计划、关联文档或重复提供 Spec。用户明确只要讨论或设计时按其指定范围交付。生成 Plan 不等于开始实施。
- 用户仅指定执行某个 Plan 即视为指定其关联设计，Agent 必须从 Plan 的引用自动定位并按当前 Task 需要读取 Spec，不依赖聊天记忆或仅凭文件名猜测。开始实施时创建或更新对应 Execution Log。仅设计或编写计划时不提前创建执行记录。
- Plan 与 Execution Log 一一对应。计划已明确文件和接口时直接使用，不重复全仓发现。
- 执行记录以 Phase 为主要粒度，记录已完成 Task、实际文件、重要决策、验证范围与结果、偏差、未解决问题及下一 Phase 所需信息。
- 不记录逐次读取、搜索、工具调用、完整终端日志或大段测试输出。失败只保留有助定位的关键摘要。
- 决策、完成状态和未解决问题必须可从文档恢复，不依赖特定 Agent 的隐藏上下文。

## 接手已有任务

按 `适用 AGENTS → 对应 Plan → 对应 Execution Log → 关联 Spec 的任务相关约束 → 当前未完成 Task 的文件` 恢复上下文。Spec 由 Plan 头部引用自动定位，无需用户另行指定。仅在计划歧义、实现冲突或需确认更完整设计时扩大 Spec 的读取范围，不默认重读全部设计。

不要重新扫描整个仓库、读取全部设计或分析已完成 Phase。执行记录已完成的 Task 不重复实现。记录与实际文件冲突时先核实并更新状态。

执行记录建议保持以下结构，省略不适用的空项：

```markdown
# [Feature] Execution Log

**Plan:** `docs/superpowers/plans/YYYY-MM-DD-feature.md`

## Phase 1 — [Name]

**Status:** Completed / In Progress / Blocked

### Completed

- 已完成 Task

### Changed Files

- 实际文件路径

### Decisions

- 重要实现决策

### Verification

- 检查命令、覆盖范围、结果。复用证据注明来源及有效条件

### Deviations / Remaining / Next

- 与计划的偏差、未解决问题、下一步所需信息
```

## 并行与交接

是否使用并行 Agent / Worker / Subagent 取决于执行环境及授权，不依赖这些能力，不为使用 Agent 而强制并行。

适合并行：任务独立、文件不重叠、契约稳定、无前序接口依赖、每个 Worker 上下文较小。核心文件重叠、架构演化、共享上下文过大或集成风险高时顺序执行。

并行时划清共享文件的唯一维护人（尤其是 `SystemPermissions.cs`、种子数据、路由与执行记录）。接收并行结果时核对实际差异和集成证据，不能仅凭子任务汇报勾选完成。验证按 `test-verification`，交付按根规范。
