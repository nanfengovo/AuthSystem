# 设计文档

## 概述

本系统采用领域驱动设计（DDD）架构，构建一个高并发、模块化的权限管理系统。后端使用 .NET Core WebAPI 提供RESTful服务，前端使用 Vue.js 构建响应式用户界面。系统支持水平扩展，通过Redis缓存和消息队列实现高性能，采用微服务架构支持模块化部署。

## 架构

### 整体架构图

```mermaid
graph TB
    subgraph "前端层"
        VueApp[Vue.js 应用]
        AdminUI[管理界面]
        MobileUI[移动端适配]
    end
    
    subgraph "API网关层"
        Gateway[API Gateway]
        RateLimit[速率限制]
        Auth[认证中间件]
    end
    
    subgraph "应用服务层"
        UserAPI[用户服务API]
        RoleAPI[角色服务API]
        PermAPI[权限服务API]
        AuditAPI[审计服务API]
    end
    
    subgraph "领域服务层"
        UserDomain[用户领域服务]
        RoleDomain[角色领域服务]
        PermDomain[权限领域服务]
        AuditDomain[审计领域服务]
    end
    
    subgraph "基础设施层"
        UserRepo[用户仓储]
        RoleRepo[角色仓储]
        PermRepo[权限仓储]
        AuditRepo[审计仓储]
        Cache[Redis缓存]
        MQ[消息队列]
    end
    
    subgraph "数据层"
        MainDB[(PostgreSQL主库)]
        ReadDB[(PostgreSQL读库)]
        LogDB[(PostgreSQL日志库)]
    end
    
    VueApp --> Gateway
    AdminUI --> Gateway
    MobileUI --> Gateway
    
    Gateway --> UserAPI
    Gateway --> RoleAPI
    Gateway --> PermAPI
    Gateway --> AuditAPI
    
    UserAPI --> UserDomain
    RoleAPI --> RoleDomain
    PermAPI --> PermDomain
    AuditAPI --> AuditDomain
    
    UserDomain --> UserRepo
    RoleDomain --> RoleRepo
    PermDomain --> PermRepo
    AuditDomain --> AuditRepo
    
    UserRepo --> MainDB
    RoleRepo --> MainDB
    PermRepo --> MainDB
    AuditRepo --> LogDB
    
    UserRepo --> Cache
    RoleRepo --> Cache
    PermRepo --> Cache
    
    UserDomain --> MQ
    RoleDomain --> MQ
    PermDomain --> MQ
```

### DDD领域划分

#### 用户管理领域 (User Management)
- **聚合根**: User
- **实体**: UserProfile, UserCredential
- **值对象**: Email, PhoneNumber, Password
- **领域服务**: UserAuthenticationService, PasswordPolicyService

#### 权限管理领域 (Permission Management)  
- **聚合根**: Role, Permission, DataPermission
- **实体**: RolePermission, UserRole, RowLevelPermission, ColumnLevelPermission
- **值对象**: PermissionCode, ResourcePath, DataFilter, ColumnMask
- **领域服务**: PermissionEvaluationService, RoleAssignmentService, DataPermissionService

#### 审计领域 (Audit)
- **聚合根**: AuditLog
- **实体**: SecurityEvent, OperationLog
- **值对象**: EventType, Severity
- **领域服务**: AuditTrailService, SecurityMonitoringService

#### 模块管理领域 (Module Management)
- **聚合根**: Module
- **实体**: ModulePermission, ModuleConfiguration
- **值对象**: ModuleVersion, ModuleStatus
- **领域服务**: ModuleRegistrationService, ModuleLifecycleService

## 组件和接口

### 后端核心组件

#### 1. 认证授权中间件
```csharp
public class JwtAuthenticationMiddleware
{
    - ValidateTokenAsync(string token)
    - ExtractClaimsAsync(string token)
    - RefreshTokenAsync(string refreshToken)
}

public class PermissionAuthorizationHandler
{
    - HandleRequirementAsync(AuthorizationHandlerContext context)
    - EvaluatePermissionAsync(string userId, string resource, string action)
}
```

#### 2. 缓存管理组件
```csharp
public interface ICacheManager
{
    Task<T> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan expiration);
    Task RemoveAsync(string key);
    Task RemovePatternAsync(string pattern);
}

public class DistributedCacheManager : ICacheManager
{
    - Redis连接管理
    - 缓存键命名策略
    - 缓存失效策略
}
```

#### 3. 数据级权限控制组件
```csharp
public interface IDataPermissionService
{
    Task<DataFilter> GetRowLevelFilterAsync(Guid userId, string resourceTable);
    Task<ColumnMask> GetColumnLevelMaskAsync(Guid userId, string resourceTable);
    Task<bool> HasDataAccessAsync(Guid userId, string resourceTable, object entity);
    Task ApplyDataFiltersAsync<T>(IQueryable<T> query, Guid userId, string resourceTable);
}

public class DataPermissionService : IDataPermissionService
{
    public async Task<DataFilter> GetRowLevelFilterAsync(Guid userId, string resourceTable)
    {
        var userPermissions = await _dataPermissionRepository.GetByUserAndResourceAsync(userId, resourceTable);
        var rolePermissions = await _dataPermissionRepository.GetByUserRolesAndResourceAsync(userId, resourceTable);
        
        return _filterBuilder.BuildCombinedFilter(userPermissions, rolePermissions);
    }
    
    public async Task ApplyDataFiltersAsync<T>(IQueryable<T> query, Guid userId, string resourceTable)
    {
        var filter = await GetRowLevelFilterAsync(userId, resourceTable);
        return _queryFilterApplier.ApplyFilter(query, filter);
    }
}

public class QueryFilterApplier
{
    public IQueryable<T> ApplyFilter<T>(IQueryable<T> query, DataFilter filter)
    {
        foreach (var rule in filter.Rules)
        {
            query = rule.Operator switch
            {
                "eq" => query.Where(BuildEqualExpression<T>(rule.FieldName, rule.Value)),
                "in" => query.Where(BuildInExpression<T>(rule.FieldName, rule.Values)),
                "contains" => query.Where(BuildContainsExpression<T>(rule.FieldName, rule.Value)),
                "department_hierarchy" => query.Where(BuildDepartmentHierarchyExpression<T>(rule.FieldName, rule.Value)),
                _ => query
            };
        }
        return query;
    }
}
```

#### 4. 模块化插件系统
```csharp
public interface IModulePlugin
{
    string ModuleName { get; }
    Version Version { get; }
    Task InitializeAsync(IServiceProvider serviceProvider);
    Task<IEnumerable<Permission>> GetPermissionsAsync();
    Task<IEnumerable<DataPermissionTemplate>> GetDataPermissionTemplatesAsync();
}

public class ModuleManager
{
    - LoadModulesAsync()
    - RegisterModuleAsync(IModulePlugin module)
    - UnloadModuleAsync(string moduleName)
    - RegisterDataPermissionTemplatesAsync(string moduleName)
}
```

### 前端核心组件

#### 1. 权限控制组件
```javascript
// 权限指令
Vue.directive('permission', {
  bind(el, binding) {
    const permission = binding.value;
    if (!hasPermission(permission)) {
      el.style.display = 'none';
    }
  }
});

// 权限路由守卫
const permissionGuard = (to, from, next) => {
  const requiredPermissions = to.meta.permissions;
  if (hasAllPermissions(requiredPermissions)) {
    next();
  } else {
    next('/unauthorized');
  }
};
```

#### 2. 状态管理 (Pinia)
```javascript
// 认证状态管理
export const useAuthStore = defineStore('auth', {
  state: () => ({
    user: null,
    token: null,
    refreshToken: null,
    permissions: [],
    dataPermissions: []
  }),
  
  getters: {
    isAuthenticated: (state) => !!state.token,
    hasPermission: (state) => (permission) => state.permissions.includes(permission),
    getDataFilter: (state) => (resource) => state.dataPermissions
      .filter(dp => dp.resource === resource)
      .map(dp => dp.filter)
  },
  
  actions: {
    async login(credentials) {
      const response = await authApi.login(credentials);
      this.setAuth(response.data);
    },
    
    async loadPermissions() {
      const response = await authApi.getPermissions();
      this.permissions = response.data.permissions;
      this.dataPermissions = response.data.dataPermissions;
    },
    
    setAuth(authData) {
      this.user = authData.user;
      this.token = authData.token;
      this.refreshToken = authData.refreshToken;
    }
  }
});

// 用户管理状态
export const useUserStore = defineStore('user', {
  state: () => ({
    users: [],
    currentUser: null,
    roles: [],
    loading: false
  }),
  
  actions: {
    async fetchUsers(filters = {}) {
      this.loading = true;
      const response = await userApi.getUsers(filters);
      this.users = response.data;
      this.loading = false;
    }
  }
});

// 权限管理状态
export const usePermissionStore = defineStore('permission', {
  state: () => ({
    roles: [],
    permissions: [],
    dataPermissions: [],
    modules: []
  }),
  
  actions: {
    async fetchRoles() {
      const response = await permissionApi.getRoles();
      this.roles = response.data;
    },
    
    async updateDataPermission(userId, resource, filters) {
      await permissionApi.updateDataPermission(userId, resource, filters);
      await this.fetchDataPermissions();
    }
  }
});
```

## 数据模型

### 核心实体关系图

```mermaid
erDiagram
    User ||--o{ UserRole : has
    Role ||--o{ UserRole : assigned_to
    Role ||--o{ RolePermission : contains
    Permission ||--o{ RolePermission : granted_by
    Module ||--o{ Permission : defines
    User ||--o{ AuditLog : generates
    User ||--o{ DataPermission : has_data_access
    Role ||--o{ DataPermission : role_data_access
    DataPermission ||--o{ RowLevelRule : contains
    DataPermission ||--o{ ColumnLevelRule : contains
    
    User {
        uuid Id PK
        varchar Username UK
        varchar Email UK
        varchar PasswordHash
        varchar Salt
        timestamptz CreatedAt
        timestamptz UpdatedAt
        boolean IsActive
        integer FailedLoginAttempts
        timestamptz LastLoginAt
        timestamptz LockedUntil
        varchar Department
        varchar Organization
    }
    
    Role {
        uuid Id PK
        varchar Name UK
        text Description
        boolean IsSystemRole
        timestamptz CreatedAt
        timestamptz UpdatedAt
        integer Priority
    }
    
    Permission {
        uuid Id PK
        varchar Code UK
        varchar Name
        text Description
        varchar Resource
        varchar Action
        uuid ModuleId FK
        timestamptz CreatedAt
        boolean IsDataSensitive
    }
    
    DataPermission {
        uuid Id PK
        uuid UserId FK
        uuid RoleId FK
        varchar ResourceTable
        varchar PermissionType
        jsonb FilterConditions
        jsonb ColumnMasks
        boolean IsActive
        timestamptz CreatedAt
        timestamptz UpdatedAt
        uuid CreatedBy FK
    }
    
    RowLevelRule {
        uuid Id PK
        uuid DataPermissionId FK
        varchar FieldName
        varchar Operator
        varchar Value
        varchar LogicalOperator
        integer Priority
        timestamptz CreatedAt
    }
    
    ColumnLevelRule {
        uuid Id PK
        uuid DataPermissionId FK
        varchar ColumnName
        varchar AccessType
        varchar MaskType
        varchar MaskPattern
        timestamptz CreatedAt
    }
    
    Module {
        uuid Id PK
        varchar Name UK
        varchar Version
        text Description
        boolean IsEnabled
        timestamptz RegisteredAt
        jsonb ConfigurationJson
    }
    
    UserRole {
        uuid UserId FK
        uuid RoleId FK
        timestamptz AssignedAt
        uuid AssignedBy FK
        timestamptz ExpiresAt
    }
    
    RolePermission {
        uuid RoleId FK
        uuid PermissionId FK
        timestamptz GrantedAt
        uuid GrantedBy FK
    }
    
    AuditLog {
        uuid Id PK
        uuid UserId FK
        varchar Action
        varchar Resource
        jsonb Details
        inet IpAddress
        text UserAgent
        timestamptz Timestamp
        varchar Result
        varchar SessionId
    }
```

### 数据访问层设计

#### 仓储模式实现
```csharp
public interface IRepository<T> where T : IAggregateRoot
{
    Task<T> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<T> AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(Guid id);
}

public interface IUserRepository : IRepository<User>
{
    Task<User> GetByUsernameAsync(string username);
    Task<User> GetByEmailAsync(string email);
    Task<IEnumerable<User>> GetByRoleAsync(Guid roleId);
    Task<bool> IsUsernameExistsAsync(string username);
}
```

#### 工作单元模式
```csharp
public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IRoleRepository Roles { get; }
    IPermissionRepository Permissions { get; }
    IAuditLogRepository AuditLogs { get; }
    
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
```

## 错误处理

### 异常处理策略

#### 1. 全局异常处理中间件
```csharp
public class GlobalExceptionMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }
    
    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var response = exception switch
        {
            ValidationException => new ErrorResponse(400, "Validation failed", exception.Message),
            UnauthorizedException => new ErrorResponse(401, "Unauthorized", "Access denied"),
            ForbiddenException => new ErrorResponse(403, "Forbidden", "Insufficient permissions"),
            NotFoundException => new ErrorResponse(404, "Not found", exception.Message),
            ConcurrencyException => new ErrorResponse(409, "Conflict", "Resource was modified"),
            _ => new ErrorResponse(500, "Internal server error", "An unexpected error occurred")
        };
        
        context.Response.StatusCode = response.StatusCode;
        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
```

#### 2. 领域异常定义
```csharp
public class DomainException : Exception
{
    public string ErrorCode { get; }
    public DomainException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }
}

public class UserNotFoundException : DomainException
{
    public UserNotFoundException(Guid userId) 
        : base("USER_NOT_FOUND", $"User with ID {userId} was not found") { }
}

public class InvalidPermissionException : DomainException
{
    public InvalidPermissionException(string permission) 
        : base("INVALID_PERMISSION", $"Permission {permission} is invalid") { }
}
```

### 前端错误处理

#### HTTP拦截器
```javascript
// Axios 响应拦截器
axios.interceptors.response.use(
  response => response,
  error => {
    const { status, data } = error.response;
    
    switch (status) {
      case 401:
        store.dispatch('auth/logout');
        router.push('/login');
        break;
      case 403:
        Message.error('权限不足');
        break;
      case 429:
        Message.error('请求过于频繁，请稍后再试');
        break;
      default:
        Message.error(data.message || '系统错误');
    }
    
    return Promise.reject(error);
  }
);
```

## 测试策略

### 测试金字塔

#### 1. 单元测试 (70%)
- 领域实体和值对象测试
- 领域服务业务逻辑测试
- 工具类和扩展方法测试

```csharp
[Test]
public async Task CreateUser_WithValidData_ShouldSucceed()
{
    // Arrange
    var userService = new UserDomainService(_mockPasswordService.Object);
    var userData = new CreateUserCommand("testuser", "test@example.com", "Password123!");
    
    // Act
    var result = await userService.CreateUserAsync(userData);
    
    // Assert
    Assert.That(result.IsSuccess, Is.True);
    Assert.That(result.Value.Username, Is.EqualTo("testuser"));
}
```

#### 2. 集成测试 (20%)
- API端点测试
- 数据库集成测试
- 缓存集成测试

```csharp
[Test]
public async Task Login_WithValidCredentials_ShouldReturnToken()
{
    // Arrange
    var client = _factory.CreateClient();
    var loginRequest = new { Username = "admin", Password = "Admin123!" };
    
    // Act
    var response = await client.PostAsJsonAsync("/api/auth/login", loginRequest);
    
    // Assert
    response.EnsureSuccessStatusCode();
    var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
    Assert.That(result.Token, Is.Not.Null);
}
```

#### 3. 端到端测试 (10%)
- 关键业务流程测试
- 用户界面自动化测试

```javascript
// Cypress E2E 测试
describe('权限管理', () => {
  it('管理员可以创建新角色', () => {
    cy.login('admin', 'password');
    cy.visit('/roles');
    cy.get('[data-cy=create-role]').click();
    cy.get('[data-cy=role-name]').type('测试角色');
    cy.get('[data-cy=save-role]').click();
    cy.contains('角色创建成功');
  });
});
```

### 性能测试

#### 负载测试配置
```yaml
# k6 负载测试脚本
scenarios:
  auth_load_test:
    executor: ramping-vus
    stages:
      - duration: 2m
        target: 100
      - duration: 5m
        target: 1000
      - duration: 2m
        target: 0
    thresholds:
      http_req_duration: ['p(95)<100']
      http_req_failed: ['rate<0.01']
```

## 部署和运维

### 容器化部署

#### Docker配置
```dockerfile
# API服务 Dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["AuthSystem.API/AuthSystem.API.csproj", "AuthSystem.API/"]
RUN dotnet restore "AuthSystem.API/AuthSystem.API.csproj"
COPY . .
WORKDIR "/src/AuthSystem.API"
RUN dotnet build "AuthSystem.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "AuthSystem.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AuthSystem.API.dll"]
```

#### Docker Compose配置
```yaml
version: '3.8'
services:
  auth-api:
    build: ./backend
    ports:
      - "5000:80"
    environment:
      - ConnectionStrings__DefaultConnection=Host=db;Database=AuthSystem;Username=postgres;Password=YourPassword123!
      - ConnectionStrings__ReadOnlyConnection=Host=db-read;Database=AuthSystem;Username=postgres;Password=YourPassword123!
      - Redis__ConnectionString=redis:6379
    depends_on:
      - db
      - db-read
      - redis
      
  auth-web:
    build: ./frontend
    ports:
      - "8080:80"
    environment:
      - VUE_APP_API_URL=http://localhost:5000
      
  db:
    image: postgres:15-alpine
    environment:
      - POSTGRES_DB=AuthSystem
      - POSTGRES_USER=postgres
      - POSTGRES_PASSWORD=YourPassword123!
    volumes:
      - pgdata:/var/lib/postgresql/data
      - ./scripts/init.sql:/docker-entrypoint-initdb.d/init.sql
    ports:
      - "5432:5432"
      
  db-read:
    image: postgres:15-alpine
    environment:
      - POSTGRES_DB=AuthSystem
      - POSTGRES_USER=postgres
      - POSTGRES_PASSWORD=YourPassword123!
    volumes:
      - pgdata-read:/var/lib/postgresql/data
    ports:
      - "5433:5432"
      
  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    volumes:
      - redisdata:/data
    command: redis-server --appendonly yes

volumes:
  pgdata:
  pgdata-read:
  redisdata:
```

### 监控和日志

#### 结构化日志配置
```csharp
public static class LoggingExtensions
{
    public static IServiceCollection AddStructuredLogging(this IServiceCollection services)
    {
        services.AddSerilog((context, configuration) =>
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithEnvironmentName()
                .WriteTo.Console(new JsonFormatter())
                .WriteTo.Elasticsearch(new ElasticsearchSinkOptions(new Uri("http://elasticsearch:9200"))
                {
                    IndexFormat = "authsystem-logs-{0:yyyy.MM.dd}",
                    AutoRegisterTemplate = true
                });
        });
        
        return services;
    }
}
```

#### 健康检查配置
```csharp
services.AddHealthChecks()
    .AddSqlServer(connectionString, name: "database")
    .AddRedis(redisConnectionString, name: "cache")
    .AddUrlGroup(new Uri("http://external-service/health"), name: "external-service");
```

这个设计文档涵盖了系统的完整架构，包括DDD领域划分、高并发处理策略、模块化实现方案、安全机制设计、测试策略和部署方案。

### 数据级权限控制详细设计

#### 行级权限 (Row Level Security)
```csharp
public class RowLevelPermissionService
{
    public async Task<Expression<Func<T, bool>>> BuildRowFilterAsync<T>(Guid userId, string resourceTable)
    {
        var permissions = await GetUserDataPermissionsAsync(userId, resourceTable);
        var parameter = Expression.Parameter(typeof(T), "entity");
        Expression combinedExpression = Expression.Constant(false);
        
        foreach (var permission in permissions)
        {
            var filterExpression = BuildFilterExpression<T>(parameter, permission.FilterConditions);
            combinedExpression = Expression.OrElse(combinedExpression, filterExpression);
        }
        
        return Expression.Lambda<Func<T, bool>>(combinedExpression, parameter);
    }
    
    private Expression BuildFilterExpression<T>(ParameterExpression parameter, JsonDocument filterConditions)
    {
        // 支持复杂的过滤条件：
        // 1. 部门层级过滤：用户只能看到自己部门及子部门的数据
        // 2. 数据所有者过滤：用户只能看到自己创建的数据
        // 3. 时间范围过滤：用户只能看到特定时间范围内的数据
        // 4. 状态过滤：用户只能看到特定状态的数据
        // 5. 地理位置过滤：用户只能看到特定区域的数据
        return BuildComplexFilter<T>(parameter, filterConditions);
    }
}
```

#### 列级权限 (Column Level Security)
```csharp
public class ColumnLevelPermissionService
{
    public async Task<T> ApplyColumnMasksAsync<T>(T entity, Guid userId, string resourceTable)
    {
        var columnPermissions = await GetUserColumnPermissionsAsync(userId, resourceTable);
        var entityType = typeof(T);
        
        foreach (var columnPermission in columnPermissions)
        {
            var property = entityType.GetProperty(columnPermission.ColumnName);
            if (property != null)
            {
                var maskedValue = ApplyMask(property.GetValue(entity), columnPermission);
                property.SetValue(entity, maskedValue);
            }
        }
        
        return entity;
    }
    
    private object ApplyMask(object originalValue, ColumnLevelRule rule)
    {
        return rule.MaskType switch
        {
            "HIDE" => null,
            "PARTIAL" => MaskPartialValue(originalValue, rule.MaskPattern),
            "HASH" => HashValue(originalValue),
            "ENCRYPT" => EncryptValue(originalValue),
            "TOKENIZE" => TokenizeValue(originalValue),
            _ => originalValue
        };
    }
}
```

#### PostgreSQL 行级安全策略
```sql
-- 启用行级安全
ALTER TABLE users ENABLE ROW LEVEL SECURITY;

-- 创建策略：用户只能看到自己部门的数据
CREATE POLICY user_department_policy ON users
    FOR ALL TO application_role
    USING (department_id IN (
        SELECT department_id 
        FROM user_departments 
        WHERE user_id = current_setting('app.current_user_id')::uuid
        AND (is_manager = true OR department_id = users.department_id)
    ));

-- 创建策略：数据所有者可以看到自己的数据
CREATE POLICY user_owner_policy ON sensitive_data
    FOR ALL TO application_role
    USING (created_by = current_setting('app.current_user_id')::uuid);

-- 创建函数：检查用户是否有数据访问权限
CREATE OR REPLACE FUNCTION check_data_permission(
    user_id uuid,
    resource_table text,
    entity_id uuid
) RETURNS boolean AS $$
DECLARE
    has_permission boolean := false;
BEGIN
    -- 检查用户的数据权限规则
    SELECT EXISTS(
        SELECT 1 FROM data_permissions dp
        JOIN row_level_rules rlr ON dp.id = rlr.data_permission_id
        WHERE dp.user_id = user_id 
        AND dp.resource_table = resource_table
        AND dp.is_active = true
        AND evaluate_rule(rlr, entity_id)
    ) INTO has_permission;
    
    RETURN has_permission;
END;
$$ LANGUAGE plpgsql;
```

### PostgreSQL 特有功能集成

#### JSONB 支持复杂权限规则
```csharp
public class PostgreSQLDataPermissionRepository
{
    public async Task<IEnumerable<DataPermission>> GetEffectivePermissionsAsync(Guid userId, string resourceTable)
    {
        var sql = @"
            SELECT dp.*, 
                   dp.filter_conditions,
                   dp.column_masks
            FROM data_permissions dp
            WHERE (dp.user_id = @userId OR dp.role_id IN (
                SELECT role_id FROM user_roles WHERE user_id = @userId
            ))
            AND dp.resource_table = @resourceTable
            AND dp.is_active = true
            ORDER BY dp.priority DESC";
            
        return await _context.DataPermissions
            .FromSqlRaw(sql, new { userId, resourceTable })
            .ToListAsync();
    }
    
    public async Task<IQueryable<T>> ApplyRowLevelSecurityAsync<T>(IQueryable<T> query, Guid userId, string resourceTable)
    {
        // 使用 PostgreSQL 的 JSONB 查询功能
        var filterSql = @"
            SELECT filter_conditions 
            FROM data_permissions 
            WHERE user_id = @userId 
            AND resource_table = @resourceTable
            AND is_active = true";
            
        // 动态构建 LINQ 表达式
        return query.Where(BuildDynamicFilter<T>(filterSql, userId, resourceTable));
    }
}
```

#### 全文搜索集成权限控制
```csharp
public class PermissionAwareSearchService
{
    public async Task<SearchResult<T>> SearchWithPermissionsAsync<T>(
        string searchTerm, 
        Guid userId, 
        string resourceTable,
        int page = 1, 
        int pageSize = 20)
    {
        var baseQuery = _context.Set<T>()
            .Where(await _dataPermissionService.GetRowLevelFilterAsync<T>(userId, resourceTable));
            
        // 使用 PostgreSQL 全文搜索
        var searchQuery = baseQuery
            .Where(entity => EF.Functions.ToTsVector("english", 
                EF.Property<string>(entity, "SearchableContent"))
                .Matches(EF.Functions.ToTsQuery("english", searchTerm)));
                
        var totalCount = await searchQuery.CountAsync();
        var results = await searchQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
            
        // 应用列级权限
        var maskedResults = new List<T>();
        foreach (var result in results)
        {
            maskedResults.Add(await _columnPermissionService.ApplyColumnMasksAsync(result, userId, resourceTable));
        }
        
        return new SearchResult<T>
        {
            Items = maskedResults,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
```

### 技术栈更新

- **后端**: .NET Core 8.0 + Entity Framework Core + Npgsql + Redis + PostgreSQL 15+
- **前端**: Vue.js 3 + Pinia + Vue Router + Element Plus + TypeScript
- **基础设施**: Docker + Kubernetes + Elasticsearch + Prometheus + Grafana
- **测试**: xUnit + Moq + Cypress + k6 + Testcontainers
- **数据库**: PostgreSQL 15+ (支持行级安全、JSONB、全文搜索、分区表)

### 关键设计决策更新

- 采用 PostgreSQL 的行级安全 (RLS) 在数据库层面强制权限控制
- 使用 JSONB 存储复杂的权限规则配置，支持灵活的查询和索引
- 实施多级权限控制：功能权限 + 数据权限 + 字段权限
- 支持动态权限规则，可以基于用户属性、时间、地理位置等条件
- 使用 PostgreSQL 的分区表优化大数据量下的权限查询性能
- 集成 PostgreSQL 全文搜索，在搜索结果中自动应用权限过滤