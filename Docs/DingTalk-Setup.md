# 钉钉 OA 审批配置指南

**作者**: Kiseki

## 概述

EduAgent 支持通过钉钉 OA 审批流程实现临时解锁功能。用户可以在客户端申请解锁，管理员在钉钉中审批，审批通过后自动解除网络限制。

## 配置步骤

### 1. 创建钉钉企业应用

1. 登录 [钉钉开放平台](https://open.dingtalk.com/)
2. 进入"应用开发" -> "企业内部应用"
3. 创建新应用，记录以下信息：
   - AppKey
   - AppSecret
   - AgentId

### 2. 配置应用权限

在应用权限页面，添加以下权限：

- `qyapi_get_department` - 获取部门信息
- `qyapi_get_member` - 获取成员信息
- `qyapi_processinstance` - 审批实例读写权限

### 3. 创建审批模板

1. 进入钉钉管理后台 -> 审批
2. 创建新的审批模板，名称：**EduAgent 临时解锁申请**
3. 添加表单控件：

| 控件类型 | 标题 | 标识 | 必填 |
|---------|------|------|------|
| 单行输入框 | MAC地址 | mac_address | 是 |
| 单行输入框 | IP地址 | ip_address | 是 |
| 多行输入框 | 申请原因 | reason | 是 |
| 日期时间 | 申请时间 | request_time | 是 |

4. 设置审批流程：
   - 审批人：指定管理员
   - 抄送人：可选

5. 记录审批模板的 **ProcessCode**

### 4. 配置回调地址

在钉钉开放平台配置回调地址：

```
http://your-server-ip:5001/api/dingtalk/callback
```

回调事件：`bpms_instance_change`（审批实例状态变更）

### 5. 修改服务端配置

编辑 `Server/ServerB/appsettings.json`：

```json
{
  "DingTalk": {
    "AppKey": "你的AppKey",
    "AppSecret": "你的AppSecret",
    "AgentId": "你的AgentId",
    "ProcessCode": "PROC-XXXXX",
    "CallbackUrl": "http://your-server:5001/api/dingtalk/callback"
  }
}
```

## 审批流程

```
┌─────────────┐     ┌─────────────┐     ┌─────────────┐
│   用户申请   │ ──► │  钉钉审批   │ ──► │  自动解锁   │
│  (客户端UI)  │     │  (管理员)   │     │  (10分钟)   │
└─────────────┘     └─────────────┘     └─────────────┘
       │                   │                   │
       ▼                   ▼                   ▼
  提交申请            审批通过/拒绝        解除/恢复限制
```

## API 接口

### 发起解锁申请

```http
POST /api/dingtalk/request-unlock
Content-Type: application/json

{
  "macAddress": "AABBCCDDEEFF",
  "ipAddress": "192.168.1.100",
  "reason": "需要访问学习资源",
  "userId": "user123"
}
```

**响应**:
```json
{
  "success": true,
  "message": "解锁申请已提交，请在钉钉中查看审批进度",
  "processInstanceId": "xxx-xxx-xxx"
}
```

### 查询审批状态

```http
GET /api/dingtalk/approval-status/{processInstanceId}
```

**响应**:
```json
{
  "success": true,
  "status": "COMPLETED"  // COMPLETED, RUNNING, TERMINATED
}
```

### 手动解锁（管理员）

```http
POST /api/dingtalk/manual-unlock
Content-Type: application/json

{
  "macAddress": "AABBCCDDEEFF",
  "durationMinutes": 30,
  "userId": "admin"
}
```

### 钉钉回调

```http
POST /api/dingtalk/callback
Content-Type: application/json

{
  "EventType": "bpms_instance_change",
  "ProcessInstanceId": "xxx-xxx-xxx",
  "ProcessInstanceStatus": "COMPLETED"
}
```

## 客户端使用

### 申请临时解锁

1. 双击系统托盘中的 EduAgent 图标
2. 点击"申请临时解锁 (需审批)"按钮
3. 在弹窗中确认申请
4. 打开钉钉查看审批进度
5. 审批通过后，10分钟内解除网络限制

### 紧急脱控

1. 点击"紧急脱控 (本地)"按钮
2. 二次确认后，立即停止 EduAgent 服务
3. 清除代理设置，恢复网络

**注意**: 紧急脱控会被记录并通知管理员

## 注意事项

1. **审批有效期**: 默认 10 分钟，可在服务端配置
2. **并发限制**: 同一设备同时只能有一个审批在进行中
3. **日志记录**: 所有解锁申请和审批结果都会记录
4. **安全提醒**: 紧急脱控仅限紧急情况使用，会被记录

## 故障排查

### 无法提交申请

1. 检查服务端是否运行
2. 检查网络连接
3. 查看服务端日志

### 审批后未生效

1. 检查钉钉回调是否配置正确
2. 查看服务端日志
3. 手动刷新客户端状态

### 钉钉审批创建失败

1. 检查 AppKey/AppSecret 是否正确
2. 检查应用权限是否完整
3. 检查审批模板 ProcessCode 是否正确
