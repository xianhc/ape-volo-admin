# ape-volo-admin（基础版）1Panel Docker Compose 部署指南

本目录提供与 **1Panel OpenResty（统一 HTTPS 与泛域名证书）** 配合的生产 / 演示级容器编排模板。所有应用容器仅监听本机回环端口（`127.0.0.1:9001/9002`），与同机部署的 Pro 版（`8001/8002/8003`）彻底隔离。

## 1. 准备工作

1. 复制环境变量模板并填写实际密钥与配置：
   ```bash
   cp deploy/1panel/.env.example deploy/1panel/.env
   chmod 600 deploy/1panel/.env
   ```
2. 若使用外部数据库（MySQL / PostgreSQL / SQL Server）而非默认 SQLite，在 `deploy/1panel/` 下放置 `appsettings.Production.json`（填入 `DataConnection` 与 `LogDataConnection`），并在 `docker-compose.yml` 取消该文件只读挂载的注释。
3. 若数据库或 Redis 运行在 1Panel 的 `1panel-network` 容器网络中，取消 `docker-compose.yml` 中 `1panel-network` 的注释。

## 2. 构建与启动

```bash
cd deploy/1panel

# 构建并启动基础版（后端 9002 + 前端 9001）
docker compose up -d --build
```

首次初始化完成后，建议将 `.env` 中的 `APE_IS_INIT_DB` 改为 `false` 再重启 `ape-volo-api`，避免每次重启重复检查表结构。

## 3. 配置 1Panel 网站反向代理

参照 `deploy/1panel/nginx-site.conf.example`，在 1Panel 创建 `https://demo.apevolo.com` 站点并绑定 `*.apevolo.com` 证书：
- `/api`、`/uploads`、`/swagger` → `http://127.0.0.1:9002`
- `/` → `http://127.0.0.1:9001`

## 4. 升级与秒级回滚

- **镜像仓库发版**：更新 `.env` 中的 `APE_API_IMAGE` / `APE_WEB_IMAGE` 版本号标签，执行 `docker compose pull && docker compose up -d`。
- **回滚**：将 `.env` 中的镜像标签改回上一版本，执行 `docker compose up -d` 即可恢复。
