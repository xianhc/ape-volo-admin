---
name: frontend-development
description: 开发或修改 frontend/ 的 Vue 页面、表单、列表、状态、会话与请求交互。
---

# ape-volo-admin 前端开发

先读取 [frontend/AGENTS.md](../../../frontend/AGENTS.md) 与 `frontend/package.json`。详细约定与示例同步参考 [docs/frontend.md](../../../docs/frontend.md) 与 [岗位模块前端示例](../../../docs/examples/frontend-page-example.md)。涉及接口、字段类型或权限码变更时同时读取 `fullstack-contracts`。

- 在 `frontend/` 执行 `pnpm install`，统一维护 `frontend/pnpm-lock.yaml`，不混用其他包管理器。
- 列表与 CRUD 页面可参照 `src/views/organization/position/index.vue`、`src/views/organization/position/module/formPanel.vue` 与 `src/api/organization/position/`。

## 复用既有能力

优先复用现有组件、组合函数与服务，不重复造轮子：

| 能力 | 入口 |
| --- | --- |
| CRUD 协调 | `src/components/crud/UseCrud.ts`、`src/components/crud/crudContext.ts` |
| 列表、分页与排序 | `src/composables/useTableController.ts` |
| 表单草稿与编辑 | `src/composables/useEntityEditor.ts` |
| 导出操作 | `src/composables/useExportAction.ts` |
| 单次变更操作 | `src/composables/useMutationAction.ts` |
| 字典加载与展示 | `src/composables/useDictionary.ts` |
| 公共图标 | `src/components/AppIcon.vue` |
| 确认弹窗 | `src/services/feedback/confirmation.ts` |

## 技术栈、状态与目录归属

- 统一使用 Vue 3 Composition API 与 `<script setup lang="ts">`，不引入 Options API，不将 TypeScript 改为 JavaScript。
- 不直接修改 Props，通过 Event、`v-model` 或 Pinia 协调；派生状态优先 `computed`，副作用用 `watch` 或生命周期，避免无必要 `deep` watch。列表使用稳定唯一 `key`，组件卸载时清理定时器、事件监听、订阅与未完成请求。
- 全局跨页状态放 `src/pinia/`；页面局部表单、分页、选择状态留页面或 composable。无 Vue / Pinia / Router / UI 依赖的纯通用函数归 `src/utils/`；HTTP、会话、外观、导航、反馈与日志适配归 `src/services/<能力>/`。
- 缓存页面通过 `defineOptions({ name })` 与后端动态路由名严格一致。
- Element Plus 在 `src/plugins/index.ts` 全量注册，样式在 `src/main.ts` 全量加载；函数式 API（如 `ElMessage`、`ElMessageBox`）显式导入。样式使用 UnoCSS 与 `src/style/` 设计变量，优先局部样式，不污染全局 CSS。

## 请求、会话与权限

- 业务请求经 `src/api/` → `src/utils/request.ts` → `src/services/http/client.ts`；认证经独立 `src/api/authClient.ts`。模块接口只写相对路径（如 `/position/get-list`），不重复拼接 `/api`。
- 正确定义 Interface、Props、Emits 与 API 类型，避免无理由 `any`、强制断言或非空断言。主键与长整型 ID 保留为字符串（`EntityId`）；删除提交 `{ ids }` 对象。
- 写入使用 `*WriteRequest` 或显式组装业务字段，不提交审计字段、树节点或其他展示属性。
- 列表查询传递 `AbortSignal`，新查询与组件卸载取消旧请求，保留代次检查防止旧响应覆盖；合法越界页最多补查一次。
- 完整处理 Loading、Empty、Failure、Submitting、Disabled 与重复提交保护；HTTP 错误由 `httpFeedback.ts` 统一提示，局部自定义反馈时传 `errorFeedback: false`，避免双弹提示。
- 会话改动须核对：401 刷新重放一次、同页合并刷新、跨标签 `navigator.locks` 协调；刷新超时 / 429 / 5xx 保留凭证，400 / 401 / 403 或无效响应清理会话并跳登录；其他标签页切换账号或退出时清理状态并重挂应用，同会话令牌轮换不重载；时间戳在认证适配层转为数字毫秒值。
- 密码加密通过 `src/utils/rsaEncrypt.ts` 无缓存读取 `keys/password-public.pem`，加载失败立即终止。静态资源用 `getStaticBaseUrl()`，接口用 `getBaseUrl()`。
- 按钮权限使用 `v-has-perm`、`v-has-role`，与后端 `SystemPermissions` 和菜单权限标识一致。内嵌与外链仅接受完整 `http://` / `https://` 地址，iframe 保留沙箱、禁用同源权限且不发送 Referer；不直接渲染不可信 HTML。

## TypeScript / JavaScript 文档注释（强制）

适用于本次新增或修改的 TS、JS 与 Vue `<script setup>` 导出声明：

- 使用多行 JSDoc（`/**`、正文、`*/` 各占一行，不加空星号行），正文为一行中文短语，末尾不加句号。
- 省去“该方法用于”“返回 Promise 对象”等冗余套话，禁用 `@summary`、`@return`、`@returns`、`@remarks`；`@param` 每项一行，不重复 TS 类型签名，自明参数按根规范可整组省略。
- 类型、接口属性、Props、Emits 按需用简短中文短语说明业务含义；并发、取消、防重等非显然原因写在实现旁。

```ts
/**
 * 分页查询岗位列表
 * @param params 查询参数
 * @param options 请求选项
 */
export const get = (
  params: PositionQueryParams,
  options: RequestOptions = {}
): Promise<AxiosResponse<PositionPageResponse>> => {
  // ...
}
```
