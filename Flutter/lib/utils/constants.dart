// EduAgent 常量定义
// 作者: Kiseki

class AppConstants {
  // 应用信息
  static const String appName = 'EduAgent 终端管控系统';
  static const String appVersion = '1.0.0';
  static const String appAuthor = 'Kiseki';

  // API 默认配置
  static const String defaultServerUrl = 'http://localhost:5001';
  static const int apiTimeoutSeconds = 10;

  // 刷新间隔
  static const int autoRefreshSeconds = 30;

  // 命令类型
  static const String cmdUpdateBlacklist = 'UPDATE_BLACKLIST';
  static const String cmdKillProcess = 'KILL_PROCESS';
  static const String cmdLockScreen = 'LOCK_SCREEN';
  static const String cmdGetStatus = 'GET_STATUS';
  static const String cmdExecuteCommand = 'EXECUTE_CMD';
}
