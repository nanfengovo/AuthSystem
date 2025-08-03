# AuthSystem - 模块化权限管理系统

基于 .NET Core WebAPI 和 Vue.js 的高并发、模块化权限管理系统，采用领域驱动设计（DDD）架构模式。

## 项目架构

```
src/
├── AuthSystem.API/          # API层 - Web API控制器和中间件
├── AuthSystem.Application/  # 应用层 - 应用服务和接口
├── AuthSystem.Domain/       # 领域层 - 实体、值对象和领域服务
└── AuthSystem.Infrastructure/ # 基础设施层 - 数据访问和外部服务
```

## 技术栈

- **后端**: .NET 9.0, Entity Framework Core, PostgreSQL, Redis
- **认证**: JWT Bearer Token
- **日志**: Serilog
- **缓存**: Redis (StackExchange.Redis)
- **容器化**: Docker, Docker Compose

## 快速开始

### 前置要求

- .NET 9.0 SDK
- Docker 和 Docker Compose
- PostgreSQL 15+ (可通过 Docker 运行)
- Redis 7+ (可通过 Docker 运行)

### 1. 启动基础设施服务

使用 Docker Compose 启动 PostgreSQL 和 Redis：

```bash
docker-compose up -d postgres redis
```

### 2. 构建和运行应用

```bash
# 还原依赖
dotnet restore

# 构建项目
dotnet build

# 运行 API
dotnet run --project src/AuthSystem.API
```

应用将在 `https://localhost:7000` 和 `http://localhost:5000` 上运行。

### 3. 验证安装

访问以下端点验证系统是否正常运行：

- 健康检查: `GET /health`
- API 测试: `GET /api/test`
- 缓存测试: `GET /api/test/cache-test`
- OpenAPI 文档: `GET /openapi/v1.json` (开发环境)

## 配置

### 数据库连接

在 `appsettings.json` 或 `appsettings.Development.json` 中配置：

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=AuthSystem;Username=postgres;Password=YourPassword123!",
    "ReadOnlyConnection": "Host=localhost;Database=AuthSystem;Username=postgres;Password=YourPassword123!"
  }
}
```

### Redis 配置

```json
{
  "Redis": {
    "ConnectionString": "localhost:6379",
    "InstanceName": "AuthSystem"
  }
}
```

### JWT 配置

```json
{
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
    "Issuer": "AuthSystem",
    "Audience": "AuthSystemUsers",
    "ExpirationInMinutes": 60,
    "RefreshTokenExpirationInDays": 7
  }
}
```

## 开发

### 项目结构说明

- **Domain Layer**: 包含业务实体、值对象、聚合根和领域服务
- **Application Layer**: 包含应用服务、接口定义和数据传输对象
- **Infrastructure Layer**: 包含数据访问、缓存服务和外部系统集成
- **API Layer**: 包含控制器、中间件和API配置

### 核心组件

1. **Repository Pattern**: 数据访问抽象
2. **Unit of Work**: 事务管理
3. **Cache Service**: Redis 缓存服务
4. **Global Exception Middleware**: 全局异常处理
5. **JWT Authentication**: 基于令牌的认证

## Docker 部署

### 构建镜像

```bash
docker build -f src/AuthSystem.API/Dockerfile -t authsystem-api .
```

### 使用 Docker Compose 运行完整系统

```bash
# 取消注释 docker-compose.yml 中的 authsystem-api 服务
docker-compose up -d
```

## 健康检查

系统提供以下健康检查：

- PostgreSQL 数据库连接
- Redis 缓存连接
- 应用程序整体状态

访问 `/health` 端点查看系统健康状态。

## 日志

系统使用 Serilog 进行结构化日志记录：

- 控制台输出（开发环境）
- 文件输出（`logs/authsystem-*.txt`）
- 支持环境变量和进程信息丰富

## 无 Docker 环境部署

如果您不想使用 Docker，可以按照以下步骤在本地环境中运行：

### 1. 安装 PostgreSQL

- 下载并安装 PostgreSQL 15+
- 创建数据库和用户：

```sql
-- 以管理员身份连接 PostgreSQL
CREATE USER postgres WITH PASSWORD 'YourPassword123!';
CREATE DATABASE AuthSystem OWNER postgres;
CREATE DATABASE AuthSystem_Dev OWNER postgres;
GRANT ALL PRIVILEGES ON DATABASE AuthSystem TO postgres;
GRANT ALL PRIVILEGES ON DATABASE AuthSystem_Dev TO postgres;
```

### 2. 配置数据库连接

编辑 `src/AuthSystem.API/appsettings.Development.json`：

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=AuthSystem_Dev;Username=postgres;Password=你的密码;Pooling=true;MinPoolSize=1;MaxPoolSize=20;"
  },
  "Redis": {
    "Enabled": false
  }
}
```

### 3. 安装 Redis (可选)

- 如果需要 Redis 缓存性能，请安装 Redis 并设置 `"Redis": { "Enabled": true }`
- 如果不安装 Redis，系统会自动使用内存缓存，设置 `"Redis": { "Enabled": false }`

### 4. 运行应用

```bash
# 构建项目
dotnet build

# 运行 API 服务
dotnet run --project src/AuthSystem.API
```

### 故障排除

1. **数据库连接失败**：
   - 检查 PostgreSQL 服务是否启动
   - 验证用户名、密码和数据库名是否正确
   - 确认端口 5432 是否可访问

2. **Redis 连接失败**：
   - 设置 `"Redis": { "Enabled": false }` 使用内存缓存
   - 或安装 Redis 服务

3. **端口冲突**：
   - 修改 `launchSettings.json` 中的端口配置

## 下一步

当前实现了基础架构搭建，后续任务将包括：

1. 领域模型和实体设计
2. 数据访问层实现
3. 核心权限服务实现
4. API 层实现
5. 前端 Vue.js 应用开发

## 贡献

请参考项目的 DDD 架构原则和编码规范进行开发。