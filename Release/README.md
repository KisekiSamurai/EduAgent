# EduAgent 终端管控系统 - 发布说明

**版本**: 1.0.0  
**作者**: Kiseki  
**日期**: 2026-08-13

---

## 📦 发布内容

### 模块 A - 通信守护进程 (ModuleA)

- **文件**: `ModuleA.zip`
- **功能**: Windows 服务，负责与服务端通信、看门狗守护、PAC 代理管理
- **权限**: 需要 SYSTEM 权限运行
- **安装**: 使用 `install-client.bat` 安装

### 模块 B - 执行引擎 (ModuleB)

- **文件**: `ModuleB.zip`
- **功能**: 业务执行引擎，处理具体命令、进程管理
- **权限**: 需要管理员权限
- **安装**: 由 ModuleA 自动拉起

### PAC 引擎 (PacEngine)

- **文件**: 集成在 ModuleA 中
- **功能**: PAC 代理劫持、DoH 封杀、域名拦截
- **端口**: 49999 (本地)

### Flutter GUI - 管理面板

- **文件**: `Flutter/`
- **功能**: 图形化管理界面
- **运行**: 直接运行 `eduagent_gui.exe`

---

## 🔐 数字签名

所有可执行文件使用 Kiseki 自签名证书进行签名。

**证书信息**:
- 主题: CN=EduAgent Code Signing, O=Kiseki, C=CN
- 算法: SHA256
- 有效期: 10 年

**安装证书**:
1. 双击 `EduAgent-Kiseki.cer`
2. 选择"安装证书"
3. 选择"本地计算机"
4. 选择"将所有证书放入下列存储" -> "受信任的根证书颁发机构"

---

## 🚀 快速部署

### 1. 服务端部署

```bash
# 初始化数据库
mysql -u root -p < Database/schema.sql

# 启动 Server A (WebSocket 网关)
cd ServerA
dotnet run

# 启动 Server B (管理后台)
cd ServerB
dotnet run
```

### 2. 客户端部署

```bash
# 以管理员权限运行
install-client.bat
```

### 3. 启动 GUI

```bash
# 运行管理面板
Flutter\eduagent_gui.exe
```

---

## 📋 系统要求

### 服务端

- Windows Server 2016+ / Linux
- .NET 8.0 Runtime
- MySQL 8.0+
- Redis 6.0+

### 客户端

- Windows 10/11
- .NET 8.0 Runtime (自包含版本无需安装)
- 管理员权限

### Flutter GUI

- Windows 10/11
- 无需额外依赖

---

## ⚙️ 配置说明

### Server A (appsettings.json)

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:63790,password=eduagent2024"
  },
  "Urls": "http://0.0.0.0:5000"
}
```

### Server B (appsettings.json)

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:63790,password=eduagent2024",
    "MySql": "server=localhost;database=eduagent;user=root;password=eduagent2024"
  },
  "Urls": "http://0.0.0.0:5001"
}
```

---

## 📞 技术支持

如有问题，请联系作者: Kiseki

---

## 📄 许可证

版权所有 © 2026 Kiseki

保留所有权利。
