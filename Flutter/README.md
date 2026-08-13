# EduAgent Flutter GUI

EduAgent 终端管控系统的 Flutter 桌面管理面板。

## 作者

**Kiseki**

## 功能特性

- 📊 仪表盘 - 实时查看终端状态统计
- 💻 终端管理 - 查看和管理所有终端设备
- 🚫 黑名单管理 - 添加、删除、启停黑名单规则
- 📝 命令日志 - 查看命令执行历史和结果
- ⚙️ 设置 - 服务器连接配置

## 开发环境

- Flutter SDK >= 3.0.0
- Dart SDK >= 3.0.0
- Windows 10/11

## 依赖包

- `provider` - 状态管理
- `http` - HTTP 请求
- `web_socket_channel` - WebSocket 通信
- `window_manager` - 窗口管理
- `fl_chart` - 图表展示

## 快速开始

### 1. 安装依赖

```bash
flutter pub get
```

### 2. 运行调试

```bash
flutter run -d windows
```

### 3. 构建发布

```bash
flutter build windows --release
```

构建输出位于 `build/windows/x64/runner/Release/`

## 项目结构

```
lib/
├── main.dart              # 应用入口
├── models/                # 数据模型
│   ├── device.dart        # 设备模型
│   ├── blacklist.dart     # 黑名单模型
│   └── command_log.dart   # 命令日志模型
├── screens/               # 页面
│   ├── home_screen.dart   # 主屏幕
│   ├── devices_screen.dart # 设备管理
│   ├── blacklist_screen.dart # 黑名单管理
│   ├── commands_screen.dart # 命令日志
│   └── settings_screen.dart # 设置
├── services/              # 服务
│   └── api_service.dart   # API 服务
└── utils/                 # 工具
    ├── theme.dart         # 主题配置
    └── constants.dart     # 常量定义
```

## 配置

默认服务器地址: `http://localhost:5000`

可在设置页面修改服务器地址。

## 截图

![仪表盘](screenshots/dashboard.png)
![终端管理](screenshots/devices.png)
![黑名单管理](screenshots/blacklist.png)
