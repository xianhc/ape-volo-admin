# 前端开发与命名约定

本文件补充根级 `AGENTS.md`，适用于 `frontend/`。

## 工程与依赖

- 依赖与脚本以 `frontend/package.json` 为准。在 `frontend/` 执行 `pnpm install`，统一维护 `frontend/pnpm-lock.yaml`，不混用其他包管理器或锁文件。
- Node.js 要求 `^24.0.0 || ^26.0.0`，pnpm 要求 `>=12`。
- Element Plus 当前在 `src/plugins/index.ts` 全量注册，在 `src/main.ts` 加载完整样式；页面模板无需逐个导入 Element Plus 组件，函数式 API（如消息、弹窗）仍需显式导入。调整加载策略时须同步核对插件注册、样式入口与 `vite.config.ts`。
- 样式使用 UnoCSS（`uno.config.ts`）和 `src/style/` 设计变量。

## 目录归属与命名

- 源码位于 `frontend/src/`：
  - `api/`：接口封装与传输类型，按业务领域分组（如 `identity/`、`organization/department/`、`organization/position/`、`system/`、`monitor/`、`log/`、`message/`）。
  - `views/`：业务页面及页面私有组件，按领域与功能组织；入口统一 `index.vue`，页面私有子组件归所属目录的 `module/` 或 `components/`。
  - `components/`：跨页面复用的公共组件与 CRUD 套件（如 `crud/`、`AppIcon.vue`）。
  - `composables/`：依赖 Vue 响应式或生命周期的复用逻辑（如 `useTableController.ts`、`useEntityEditor.ts`、`useExportAction.ts`、`useMutationAction.ts`、`useDictionary.ts`）。
  - `services/`：应用级能力与适配（`http/`、`session/`、`appearance/`、`navigation/`、`feedback/`、`logging/`）。
  - `pinia/`：全局跨页状态；页面临时表单、分页和选择状态优先放页面局部或 composable。
  - `router/`、`directive/`、`plugins/`、`enums/`、`types/`、`utils/`、`style/`、`assets/`：按既有职责维护。`utils/` 放置无 Vue / Pinia / Router / UI 依赖的纯通用函数。
- 目录统一使用小驼峰（lowerCamelCase）；TypeScript 文件使用小驼峰（如 `useTableController.ts`、`authClient.ts`），导出的类型与枚举使用大驼峰（PascalCase）；公共 Vue 组件使用大驼峰（如 `AppIcon.vue`、`TablePage.vue`），页面入口统一 `index.vue`，应用入口保留 `App.vue`。
- 缓存页面必须通过 `defineOptions({ name })` 与后端动态路由名保持一致。

## 请求、会话与安全

- 业务请求链路为 `src/api/` → `src/utils/request.ts` → `src/services/http/client.ts`；认证使用独立 `src/api/authClient.ts`。
- Axios 基础地址为 `VITE_BASE_API`（默认 `/api`），模块接口只写相对路径（如 `/position/get-list`），不重复拼接 `/api`。响应数据位于 `response.data`。静态头像与上传文件使用 `getStaticBaseUrl()`，接口使用 `getBaseUrl()`。
- 列表查询传递 `AbortSignal`，新查询与卸载取消旧请求，代次检查防止旧响应覆盖；合法越界页最多补查一次。
- 写入请求使用 `*WriteRequest` 或显式组装字段，不提交审计字段、树节点或其他展示数据。长整型主键在前端保留为字符串（`EntityId`），删除接口提交 `{ ids }` 对象而非裸数组。
- 密码操作通过 `src/utils/rsaEncrypt.ts` 每次无缓存读取 `keys/password-public.pem`，加载失败时终止操作。
- HTTP 错误由 `httpFeedback.ts` 统一提示，局部处理时显式设 `errorFeedback: false`，避免重复提示。
- 按钮权限使用 `v-has-perm`、`v-has-role`，与后端 `SystemPermissions` 和菜单权限标识保持一致；前端隐藏或禁用不能替代后端授权。
- 内嵌与外链仅接受完整 `http://` 或 `https://` 地址；iframe 保留沙箱、禁用同源权限且不发送 Referer。

## 前端检查

在 `frontend/` 执行：

```powershell
pnpm type-check
pnpm lint
pnpm build
pnpm test
```

`build` 已包含类型检查，同一状态下不重复执行。基础测试位于 `frontend/tests/`；页面交互与权限显示需浏览器验证，会话链路改动须验证登录、刷新、退出及跨标签页账号切换。
