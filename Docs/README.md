# EduAgent 终端管控系统

## 概述

EduAgent 是一套专为教学机房和企业内网设计的终端管控系统。采用 Ring 3 极限提权 + PAC 代理劫持架构，实现零网络冲突、零误杀的终端管理。

## 架构

```
┌─────────────────────────────────────────────────────────────┐
│                      Server B (管理面板)                      │
│                    http://0.0.0.0:5001                       │
└─────────────────────────┬───────────────────────────────────┘
                          │ Redis Pub/Sub
┌─────────────────────────┴───────────────────────────────────┐
│                      Server A (WebSocket网关)                 │
│                    ws://0.0.0.0:5000                          │
└─────────────────────────┬───────────────────────────────────┘
                          │ WebSocket
        ┌─────────────────┼─────────────────┐
        │                 │                 │
   ┌────┴────┐       ┌────┴────┐       ┌────┴────┐
   │ Client  │       │ Client  │       │ Client  │
   │ ModuleA │       │ ModuleA │       │ ModuleA │
   │ + B     │       │ + B     │       │ + B     │
   └─────────┘       └─────────┘       └─────────┘
```

## 组件说明

### 客户端

- **ModuleA**: Windows 服务，负责通信、看门狗、PAC 代理管理
- **ModuleB**: 执行引擎，处理具体命令、进程管理

### 服务端

- **ServerA**: WebSocket 网关，维护终端连接，转发指令
- **ServerB**: 管理后台，提供 REST API 和 Web 界面

## 快速开始

### 1. 数据库初始化

```bash
mysql -u root -p < Database/schema.sql
```

### 2. 配置 Redis

```bash
# redis.conf
bind 127.0.0.1
port 63790
requirepass eduagent2024
```

### 3. 启动服务端

```bash
# 启动 ServerA
cd Server/ServerA
dotnet run

# 启动 ServerB
cd Server/ServerB
dotnet run
```

### 4. 部署客户端

```bash
# 构建客户端
cd Client
dotnet publish -c Release -o publish

# 注册服务 (管理员权限)
sc create EduAgentService binPath="C:\path\to\ModuleA.exe" start=auto
sc failure EduAgentService reset=0 actions=restart/1000/restart/1000/restart/1000
sc start EduAgentService
```

## API 接口

### 设备管理

- `GET /api/devices` - 获取所有设备
- `GET /api/devices/online` - 获取在线设备
- `GET /api/devices/{mac}/status` - 获取设备状态

### 黑名单管理

- `GET /api/blacklist` - 获取所有规则
- `POST /api/blacklist` - 添加规则
- `PUT /api/blacklist/{id}` - 更新规则
- `DELETE /api/blacklist/{id}` - 删除规则

### 命令下发

- `POST /api/commands/send` - 发送命令到指定设备
- `POST /api/commands/broadcast` - 广播命令到所有设备
- `POST /api/commands/kill-process` - 终止进程
- `POST /api/commands/lock-screen` - 锁屏

## 配置说明

### ServerA appsettings.json

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:63790,password=eduagent2024"
  },
  "Urls": "http://0.0.0.0:5000"
}
```

### ServerB appsettings.json

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:63790,password=eduagent2024",
    "MySql": "server=localhost;database=eduagent;user=root;password=eduagent2024"
  },
  "Urls": "http://0.0.0.0:5001"
}
```

## 部署建议

1. **母盘封装**: 在还原卡环境下，先解冻母机，安装客户端，再封装克隆
2. **权限配置**: 确保客户端以 SYSTEM 权限运行
3. **防火墙**: 开放 5000 (ServerA) 和 5001 (ServerB) 端口
4. **Redis 安全**: 修改默认密码，绑定内网 IP

## 注意事项

- 客户端需要管理员权限安装
- PAC 代理仅影响 WinINet 应用（Chrome、Edge、IE）
- 部分应用可能使用独立代理设置，不受 PAC 控制
- 建议配合还原卡使用，确保系统纯净
