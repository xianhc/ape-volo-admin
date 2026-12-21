---
name: fullstack-contracts
description: 核对动态路由、请求参数、响应格式、字段类型精度、权限码与前后端契约变更影响。
---

# ape-volo-admin 前后端契约

开始联调或契约修改前，先明确授权范围（仅后端、仅前端或前后端联动）。只授权一侧时不擅自修改另一侧，但必须指出对另一侧的契约影响与配合点。详细规则同步核对 [docs/contract.md](../../../docs/contract.md)。

## 动态路由与动词约定

- 继承 `IApplicationService`（`IRemoteService`）的契约接口自动生成动态端点，路由格式为 `{DynamicApi:RoutePrefix}/{模块}/{动作}`（默认前缀 `api`）。接口名去掉开头的 `I` 和结尾的 `Service`（保留 `Manager`），方法名去掉结尾的 `Async`，转为小写短横线（kebab-case）。
- 动词按方法名前缀确定：
  - `GetList`、`GetAll`、`Get` → `GET`
  - `Put`、`Update` → `PUT`
  - `Delete`、`Remove` → `DELETE`
  - `Create`、`Add`、`Insert`、`Post` → `POST`
  - `Patch` → `PATCH`
  - 其他前缀（含 `Find`、`Query`、`Download`）→ `POST`
- 重命名契约接口或公开方法会直接改变公开 HTTP 路由，禁止当作内部重构处理。内部方法使用 `[RemoteService(false)]` 关闭暴露；登录、刷新与 multipart 上传保留显式控制器。
- 源码入口：`backend/src/Ape.Volo.Web/DynamicApi/DynamicApiRegistry.cs`、`DynamicApiApplicationModelProvider.cs`。

## 请求与字段类型精度

- 前端 Axios 基础地址由 `VITE_BASE_API`（默认 `/api`）配置，模块封装仅写相对路径（如 `/position/get-list`）；修改路由前缀时同步核对前端环境配置、开发代理与 `IpRateLimit.json`。
- 分页参数固定为 `pageIndex`（`>= 1`）、`pageSize`（`1..100`）、`sorting`。合法越界页返回空 `items` 与真实 `totalCount`，前端最多补查一次最后一页，空表回第 1 页。
- 可空查询字段以 `null` 表示不筛选；树根节点筛选使用 `IsRoot`。
- 正文长整型集合仅接受按参数名包装的 JSON 对象（如删除接口 `{"ids":["1","2"]}`），不接受裸数组 `[1,2]`。
- 后端 `long` 统一序列化为字符串（包括主键与凭证过期时间戳）；前端主键保持字符串（`EntityId`），凭证时间戳在认证适配层转为数字毫秒值；`totalCount` 为 `int`；日期时间格式为 `yyyy-MM-dd HH:mm:ss`。
- 创建与修改 DTO 只接收业务字段及所需 `id`，不接收审计和软删除字段；字段校验提示来自实体或 DTO 的 XML 注释。
- 文件上传 `contentType` 由服务端按扩展名解析，`contentTypeName`、`contentTypeNameEn` 分别为分类名和目录标识；文件访问路径为 `/uploads/file/`（不带 `/api`）。

## 响应与错误语义

| 场景 | 约定 |
| --- | --- |
| 分页 | `{ items, totalCount }` |
| 操作成功 | `{ isSuccess: true, message }` |
| 业务失败 | HTTP 400（`OperateResult.IsSuccess = false` 由 `DynamicApiOperateResultFilter` 转换），含 `status`、`message`、`actionError`、`timestamp`、`path` |
| 参数校验失败 | HTTP 400，字段错误位于 `actionError.errors`（根级错误键为 `$`） |
| 未认证 / 会话失效 | HTTP 401 |
| 权限不足 | HTTP 403 |
| 导出 | 文件流响应（`DynamicApiExportFilter`） |

- 响应头 `X-Request-ID` 用于关联后端请求日志，CORS 暴露该头。

## 权限与敏感操作联动

- 同步核对后端 `SystemPermissions`、服务实现方法上的 `HasPerm` / `HasRole`、菜单种子权限标识与前端 `v-has-perm` / `v-has-role`。
- 用户、角色、菜单的高危敏感字段（新增用户/角色、修改用户角色或部门、修改角色代码/数据范围/自定义部门、新增或修改带权限标识菜单及其类型/启用状态）除常规权限外还要求 `admin` 角色，前后端保持一致且以服务端最终授权为准。
- 内嵌与外链菜单的 `component` 必须是完整 `http://` 或 `https://` 地址，且不能配置权限标识。
- 修改接口后按实际改动执行后端与前端检查，并核对请求路径、动词、参数、响应结构与权限表现。
