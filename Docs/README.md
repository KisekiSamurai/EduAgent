# EduAgent 终端管控系统

## 概述

EduAgent 是一套专为教学机房和企业内网设计的终端管控系统。采用 Ring 3 极限提权 + PAC 代理劫持架构，实现零网络冲突、零误杀的终端管理。

## 架构

```
┌─────────────────────────────────────────────────────────────┐
│                    EduAgentServer (统一服务端)                 │
│           WebSocket网关 + Web管理后台 + 网络发现               │
│                    http://0.0.0.0:5000                       │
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

### 服务端 (EduAgentServer)

- 统一服务端，单文件自包含，零外部依赖
- 内嵌 SQLite 数据库，自动初始化
- 内嵌内存缓存（替代 Redis）
- WebSocket 网关，维护终端连接
- Web 管理后台，提供 REST API 和 Web 界面
- 网络自动发现，扫描同网段客户端

### 客户端

- **ModuleA**: Windows 服务，负责通信、看门狗、PAC 代理管理
- **ModuleB**: 执行引擎，处理具体命令、进程管理
- **ClientUI**: WinForms 状态监控，紧急脱控

## 快速开始

### 1. 启动服务端

```bash
# 直接运行，无需安装任何依赖
EduAgentServer.exe

# 访问管理界面
http://localhost:5000
```

### 2. 部署客户端

```bash
# 运行安装程序
EduAgentSetup.exe

# 或手动注册服务 (管理员权限)
sc create EduAgentService binPath="C:\path\to\ModuleA.exe" start=auto
sc failure EduAgentService reset=0 actions=restart/1000/restart/1000/restart/1000
sc start EduAgentService
```

## API 接口

### 设备管理

- `GET /api/devices` - 获取所有设备
- `GET /api/devices/online` - 获取在线设备
- `GET /api/devices/discovered` - 获取已发现设备
- `GET /api/devices/{mac}/status` - 获取设备状态

### 黑名单管理

- `GET /api/blacklist` - 获取所有规则
- `POST /api/blacklist` - 添加规则
- `DELETE /api/blacklist/{id}` - 删除规则

### 命令下发

- `POST /api/commands/send` - 发送命令到指定设备
- `POST /api/commands/broadcast` - 广播命令到所有设备
- `POST /api/commands/kill-process` - 终止进程
- `POST /api/commands/lock-screen` - 锁屏

### 钉钉集成

- `POST /api/dingtalk/request-unlock` - 申请解锁审批

## 部署建议

1. **母盘封装**: 在还原卡环境下，先解冻母机，安装客户端，再封装克隆
2. **权限配置**: 确保客户端以 SYSTEM 权限运行
3. **防火墙**: 开放 5000 端口
4. **密码安全**: 首次运行设置紧急脱控密码

## 注意事项

- 客户端需要管理员权限安装
- PAC 代理仅影响 WinINet 应用（Chrome、Edge、IE）
- 部分应用可能使用独立代理设置，不受 PAC 控制
- 建议配合还原卡使用，确保系统纯净

## 作者

**Kiseki**

## 版权

Copyright © 2026 Kiseki. All rights reserved.
