---
name: server-development
description: 实现或修改 server/ 业务服务、契约与 DTO、授权与数据范围、SqlSugar 查询、事务或缓存。
---

# ape-volo-admin 后端开发

从 `server/` 定位。以 `Ape.Volo.Admin.slnx`、`Directory.Build.props` 和 `Directory.Packages.props` 核对目标框架（`net10.0`、`Nullable=enable`）、依赖版本与项目关系。

- 涉及路由、参数、响应、字段精度或权限码变更时，同时读取 `fullstack-contracts`。
- 新增或修改业务模块可参照 `Organization/Positions/`（`Position` → `IPositionService` → `PositionService` → `PositionsMapping`）。

## 分层与依赖边界

`server/src/` 下项目均以 `Ape.Volo.` 开头，严格遵守以下依赖方向：

| 项目 | 职责与直接依赖 |
| --- | --- |
| `Ape.Volo.Api` | HTTP、认证、动态 API、上传、调度和日志宿主；依赖 Application、Contracts、Core、Common、Entity、Shared |
| `Ape.Volo.Application` | 业务服务实现与 Mapster 映射；依赖 Contracts、Core、Common、Entity |
| `Ape.Volo.Core` | SqlSugar 仓储、工作单元、事务、缓存、AOP 切面与种子初始化；依赖 Contracts、Common、Entity |
| `Ape.Volo.Application.Contracts` | 对外服务契约、DTO、查询与返回模型、权限常量；依赖 Shared |
| `Ape.Volo.Common`、`Ape.Volo.Entity` | 通用工具 / 特性、持久化实体；依赖 Shared |
| `Ape.Volo.Shared` | 跨层常量、枚举、异常与通用模型，无项目依赖 |

- `Application.Contracts` 不得引用 `Entity`。
- `Application` 不得依赖 `HttpContext`、`IFormFile`、`ActionResult` 等 HTTP 类型；文件上传使用 `UploadFile` 契约，由 `Web` 适配。
- `Identity` 承载用户、角色、认证、会话与权限；`Organization` 在契约、实体、服务与映射各层统一使用 `Departments/`、`Positions/` 子目录。

## 契约、授权与切面

- 对外服务接口继承 `IApplicationService`（`IRemoteService`），放 `Application.Contracts`；实现类继承 `BaseService<TEntity>` 并实现对应契约，放 `Application`。
- 创建与修改 DTO 使用带 `init` 属性的 `sealed record`，只声明业务字段及所需的 `Id`，不继承审计基类，防止 Over-posting。
- 业务校验失败返回 `OperateResult.Error(...)`，优先复用 `BaseService` 的 `NotFound`、`AlreadyExists`、`Required`。字段中文说明读取实体或 DTO 的 XML 注释，发布构建保留 `Entity` 与 `Application.Contracts` 的 XML 文档。
- `HasPerm`、`HasRole` 写在服务实现方法上，权限码统一使用 `SystemPermissions`。通过 DI 注入接口调用服务，切面由 Autofac 接口代理按「授权 → 事务 → 缓存」执行；类内自调不会经过切面。
- 动态端点默认要求登录，未声明具体权限不代表可匿名访问。仅内部调用且不对外暴露的接口或方法标记 `[RemoteService(false)]`，登录、刷新与 multipart 上传保留显式控制器。
- 角色与权限满足任意一项即通过；涉及用户角色/部门变更、角色代码/数据范围变更或带权限标识菜单变更等额外管理员要求时，在方法内调用 `IApplicationAuthorizationService.CheckAsync`。
- 方法全程传递 `CancellationToken`；提交后的必要清理（如缓存失效、会话撤销）不随客户端请求取消。

## 数据访问与初始化

- 主键为 `long`，通过注入的单例 `IIdGenerator.NewId()` 生成；`SnowflakeId:WorkerId` 与 `DataCenterId` 组合在多节点部署时须唯一。
- 按数据范围需求选择实体基类：`AuditedEntity` 含审计与软删除，`DataScopedEntity` 额外参与组织数据范围过滤；日志等无数据范围限制的实体不继承 `DataScopedEntity`。新增时创建人与创建时间由服务端覆盖。
- 普通查询与写入保留软删除及数据范围过滤，空范围不授予访问权。内部跨数据范围读取使用 `ISugarQueryProvider.QueryWithoutDataScopeAsync`（仍保留软删除过滤），禁止直接修改共用客户端的过滤器集合。
- 分页使用 `PageAsync` 与 `PagedResultDto<T>`，`QueryOptions` 控制分页、条件、导航白名单与分表；不使用 `NoLock` 或 ORM 查询缓存。导航属性通过 `IncludePropertyNameList` 显式加载；树顶级 `ParentId` 为 `null`，根查询使用 `IsRoot`。
- 表结构由 SqlSugar CodeFirst 管理，`System:IsInitDb` 控制启动初始化，全局禁止自动删列。种子位于 `server/src/Ape.Volo.Api/resources/db/`，不覆盖已有记录。涉及字段或建表变更须兼顾 SQLite、MySQL、SQL Server、PostgreSQL（小写命名、大文本 `CodeFirst_BigString`）与 Oracle。

## 事务、缓存与资源

- SqlSugar 连接上下文依赖 `AsyncLocal`，显式事务必须在调用方同步开启，禁止在独立 `async` 封装方法内开启后返回：

```csharp
await using var transaction = unitOfWork.BeginTransaction(Propagation.Required);
// 数据写入
await transaction.CommitAsync(ct);
```

- 提交后动作使用 `unitOfWork.AfterCommitAsync(...)` 登记：无事务时立即执行，有事务时待根事务提交后执行，回滚时丢弃。提交后动作失败不回滚已提交数据，也不持久化重试。`[UseTran]` 仅用于返回 `Task` 或 `Task<T>` 的方法。
- 权限缓存由 `PermissionCacheService` 管理，键前缀按 `auth:`、`identity:`、`setting:`、`dict:` 等业务域直接分组。用户、角色、菜单、组织成员或部门树变更提交后须失效关联缓存与数据范围缓存；会话撤销在提交后执行。
- 业务缓存直接保存字符串或 JSON（无 CLR 类型外壳），读取由调用方指定类型；依赖当前用户的结果必须使用用户缓存键，事务内直接查库不读写共享结果。`UseCache.Expiration` 单位为分钟，缓存键不包含 `CancellationToken`。
- 缓存契约区分 `ICache` 与 `ICacheKeyCatalog`；在线用户枚举依赖 Redis（`System:UseRedisCache`），进程内缓存不跨进程共享也不支持全量在线用户枚举。
- 内置系统设置键名统一使用 `SettingNames`（`server/src/Ape.Volo.Shared/Settings/SettingNames.cs`），禁止在业务代码中硬编码设置名称字符串。
- 文件上传允许类型由 `FileUploadPolicy` 判定，`FileTypeResolver` 按扩展名解析 MIME，不信任客户端传入的 `Content-Type`。
- 事务内避免慢速外部调用；异步 I/O 正确 `await`，禁止新增 `.Result`、`.Wait()` 或用 `Task.Run` 包装异步 I/O。及时释放自行创建的 Stream 与连接，不手动释放 DI 管理的共享服务。
- 异常、操作和作业日志由 Web 经内存队列写入日志库月分表；Application 日志服务只做查询、统计与导出。不吞异常，不向客户端暴露内部堆栈，日志不记录密码、Token、连接字符串或私钥。

## C# XML 文档注释格式（强制）

适用于本次新增或修改的后端声明：

- `Entity`、`Application.Contracts`（接口、DTO、查询与返回模型）和显式控制器必须提供准确中文 XML 注释；实现接口的成员可使用 `/// <inheritdoc />`，其余成员与私有方法写简短中文 `summary`。
- `summary` 采用多行格式（起始标签、正文、结束标签各占一行），正文为一行中文短语，末尾不加句号。方法写“动作 + 对象”（如“获取岗位详情”），类型、属性、字段、枚举写业务含义（如“岗位名称”“是否启用”）。
- 省去“该方法用于”“负责处理”等开场白，不写空 `<param>` 或空 `<returns>` 标签；参数含义清晰（如 `ct`、`id`）且无歧义时可省略整组参数注释，需要解释其中一项时逐项写全。
- 注释与声明同缩进，紧贴特性或声明，不加空 `///` 行。

```csharp
/// <summary>
/// 获取岗位列表
/// </summary>
/// <param name="positionQueryCriteria">岗位查询条件</param>
/// <param name="ct">取消令牌</param>
Task<PagedResultDto<PositionVo>> GetListAsync(PositionQueryCriteria positionQueryCriteria, CancellationToken ct = default);
```
