---
name: code-review
description: 审查 ape-volo-admin 改动的业务回归、授权、数据范围、事务缓存、可读性与注释完整性。
---

# ape-volo-admin 代码审查

先用 `git status --short`、目标路径的 `git diff` 和 `git diff --cached` 区分用户已有改动、当前任务改动与新文件。显式代码审查时先按严重性报告可复现的问题（位置、触发条件、影响与修正建议），再列出验证证据或缺口；没有确认的问题直接说明，不因审查自动修改代码。

## 后端审查清单

- **分层与依赖**：核对 `Application.Contracts` 不引用 `Entity`，`Application` 不依赖 `HttpContext`、`IFormFile` 或 `ActionResult`。
- **动态路由与授权**：核对契约接口/方法命名是否意外改变公开路由；内部方法是否标注 `[RemoteService(false)]`；实现方法是否标注正确的 `HasPerm` / `HasRole` 与 `SystemPermissions`；通过 DI 接口调用确保经过 Autofac 授权/事务/缓存切面；高危用户/角色/菜单操作是否校验 `admin`。
- **数据范围与软删除**：核对普通查询是否保留软删除与数据范围过滤，空范围是否拒绝访问；跨范围读取是否使用 `ISugarQueryProvider.QueryWithoutDataScopeAsync` 而非直接清理共用客户端过滤器；删除操作是否防止混入范围外 ID。
- **事务与缓存**：核对显式事务是否在调用方同步开启；缓存失效与会话撤销是否通过 `AfterCommitAsync` 登记且不随客户端取消；用户/角色/菜单/部门变更后是否清理权限与数据范围缓存；业务缓存是否直接保存 JSON/字符串、事务内是否避免读写共享缓存。
- **异步与资源**：核对 `CancellationToken` 传递，无新增 `.Result` / `.Wait()` / `Task.Run` 包装 I/O，无吞异常或敏感信息日志泄漏。

## 前后端契约与前端审查清单

- **契约一致性**：核对路由前缀与相对路径、HTTP 动词、分页参数、删除 `{ ids }` 对象包装、`long` 字符串精度、`OperateResult` 400 错误格式与 `actionError.errors` 展示。
- **前端行为**：核对 `AbortSignal` 取消与代次保护、防重复提交、表单写入不含审计/展示字段、`errorFeedback` 避免双弹提示、按钮权限 `v-has-perm` / `v-has-role`、缓存页面 `defineOptions({ name })`、外链/iframe 协议与沙箱限制，以及卸载清理。
- **会话链路**：涉及登录、刷新、退出或多标签页同步时，核对 401 刷新重放、同页合并、跨标签锁、400/401/403 清理与 429/5xx 保留凭证策略。

## 可读性与注释自查

- 按根规范第 5 节逐项核对本次 diff：命名清晰无含糊缩写、语句不堆叠多个操作或隐藏副作用、无嵌套三元表达式、条件不过度嵌套。
- 按 `backend-development` / `frontend-development` 核对本次新增和修改的 XML 注释与 JSDoc 是否准确、简短，无占位文案或空标签；确认 `Entity`、`Application.Contracts` 的字段中文注释完整。
- 交付前发现本次引入的问题先修正再交付；未获授权的无关历史问题仅指出，不顺带重构。
