// EduAgent 主屏幕
// 作者: Kiseki

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/api_service.dart';
import '../utils/theme.dart';
import 'devices_screen.dart';
import 'blacklist_screen.dart';
import 'commands_screen.dart';
import 'settings_screen.dart';

class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key});

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  int _selectedIndex = 0;
  bool _isLoading = true;

  @override
  void initState() {
    super.initState();
    _initialize();
  }

  Future<void> _initialize() async {
    final api = context.read<ApiService>();
    await api.checkConnection();
    await api.fetchDevices();
    await api.fetchBlacklist();
    await api.fetchCommandLogs();

    setState(() {
      _isLoading = false;
    });

    // 定时刷新
    _startAutoRefresh();
  }

  void _startAutoRefresh() {
    Future.delayed(const Duration(seconds: 30), () {
      if (mounted) {
        final api = context.read<ApiService>();
        api.fetchDevices();
        api.fetchBlacklist();
        _startAutoRefresh();
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    final api = context.watch<ApiService>();

    return Scaffold(
      appBar: AppBar(
        title: Row(
          children: [
            const Icon(Icons.school, size: 28),
            const SizedBox(width: 12),
            const Text(
              'EduAgent 终端管控系统',
              style: TextStyle(fontSize: 20, fontWeight: FontWeight.w600),
            ),
            const SizedBox(width: 12),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
              decoration: BoxDecoration(
                color: api.isConnected ? AppTheme.secondaryColor : AppTheme.errorColor,
                borderRadius: BorderRadius.circular(12),
              ),
              child: Text(
                api.isConnected ? '已连接' : '未连接',
                style: const TextStyle(fontSize: 12, color: Colors.white),
              ),
            ),
          ],
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: () {
              api.fetchDevices();
              api.fetchBlacklist();
              api.fetchCommandLogs();
            },
            tooltip: '刷新',
          ),
          IconButton(
            icon: const Icon(Icons.settings),
            onPressed: () {
              Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const SettingsScreen()),
              );
            },
            tooltip: '设置',
          ),
          const SizedBox(width: 16),
        ],
      ),
      body: _isLoading
          ? const Center(child: CircularProgressIndicator())
          : Row(
              children: [
                // 侧边导航栏
                NavigationRail(
                  selectedIndex: _selectedIndex,
                  onDestinationSelected: (index) {
                    setState(() {
                      _selectedIndex = index;
                    });
                  },
                  labelType: NavigationRailLabelType.all,
                  destinations: const [
                    NavigationRailDestination(
                      icon: Icon(Icons.dashboard_outlined),
                      selectedIcon: Icon(Icons.dashboard),
                      label: Text('仪表盘'),
                    ),
                    NavigationRailDestination(
                      icon: Icon(Icons.computer_outlined),
                      selectedIcon: Icon(Icons.computer),
                      label: Text('终端管理'),
                    ),
                    NavigationRailDestination(
                      icon: Icon(Icons.block_outlined),
                      selectedIcon: Icon(Icons.block),
                      label: Text('黑名单'),
                    ),
                    NavigationRailDestination(
                      icon: Icon(Icons.terminal_outlined),
                      selectedIcon: Icon(Icons.terminal),
                      label: Text('命令日志'),
                    ),
                  ],
                ),
                // 分隔线
                const VerticalDivider(thickness: 1, width: 1),
                // 内容区域
                Expanded(
                  child: _buildContent(),
                ),
              ],
            ),
    );
  }

  Widget _buildContent() {
    switch (_selectedIndex) {
      case 0:
        return _buildDashboard();
      case 1:
        return const DevicesScreen();
      case 2:
        return const BlacklistScreen();
      case 3:
        return const CommandsScreen();
      default:
        return _buildDashboard();
    }
  }

  Widget _buildDashboard() {
    final api = context.watch<ApiService>();
    final onlineCount = api.devices.where((d) => d.isOnline).length;
    final totalCount = api.devices.length;
    final ruleCount = api.blacklistRules.where((r) => r.isActive).length;
    final recentCommands = api.commandLogs.take(5).toList();

    return SingleChildScrollView(
      padding: const EdgeInsets.all(24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // 统计卡片
          Row(
            children: [
              _buildStatCard(
                '在线终端',
                '$onlineCount',
                Icons.computer,
                AppTheme.secondaryColor,
              ),
              const SizedBox(width: 16),
              _buildStatCard(
                '总终端数',
                '$totalCount',
                Icons.devices,
                AppTheme.primaryColor,
              ),
              const SizedBox(width: 16),
              _buildStatCard(
                '活跃规则',
                '$ruleCount',
                Icons.block,
                AppTheme.warningColor,
              ),
              const SizedBox(width: 16),
              _buildStatCard(
                '今日命令',
                '${api.commandLogs.length}',
                Icons.terminal,
                AppTheme.errorColor,
              ),
            ],
          ),
          const SizedBox(height: 24),

          // 最近活动
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              // 在线设备列表
              Expanded(
                flex: 2,
                child: Card(
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text(
                          '在线设备',
                          style: TextStyle(
                            fontSize: 16,
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                        const SizedBox(height: 16),
                        if (onlineCount == 0)
                          const Center(
                            child: Padding(
                              padding: EdgeInsets.all(32),
                              child: Text(
                                '暂无在线设备',
                                style: TextStyle(color: AppTheme.textHint),
                              ),
                            ),
                          )
                        else
                          ...api.devices
                              .where((d) => d.isOnline)
                              .take(5)
                              .map((device) => ListTile(
                                    leading: const CircleAvatar(
                                      backgroundColor: AppTheme.secondaryColor,
                                      child: Icon(Icons.computer, color: Colors.white, size: 20),
                                    ),
                                    title: Text(device.hostname.isNotEmpty ? device.hostname : device.macAddress),
                                    subtitle: Text(device.lastIp),
                                    trailing: IconButton(
                                      icon: const Icon(Icons.lock, color: AppTheme.warningColor),
                                      onPressed: () => _lockDevice(device.macAddress),
                                      tooltip: '锁屏',
                                    ),
                                  )),
                      ],
                    ),
                  ),
                ),
              ),
              const SizedBox(width: 16),
              // 最近命令
              Expanded(
                flex: 3,
                child: Card(
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const Text(
                          '最近命令',
                          style: TextStyle(
                            fontSize: 16,
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                        const SizedBox(height: 16),
                        if (recentCommands.isEmpty)
                          const Center(
                            child: Padding(
                              padding: EdgeInsets.all(32),
                              child: Text(
                                '暂无命令记录',
                                style: TextStyle(color: AppTheme.textHint),
                              ),
                            ),
                          )
                        else
                          ...recentCommands.map((log) => ListTile(
                                leading: Icon(
                                  log.isSuccess
                                      ? Icons.check_circle
                                      : log.isFailed
                                          ? Icons.error
                                          : Icons.hourglass_empty,
                                  color: log.isSuccess
                                      ? AppTheme.secondaryColor
                                      : log.isFailed
                                          ? AppTheme.errorColor
                                          : AppTheme.warningColor,
                                ),
                                title: Text(log.commandType),
                                subtitle: Text(
                                  log.macAddress,
                                  style: const TextStyle(fontSize: 12),
                                ),
                                trailing: Text(
                                  _formatTime(log.createdAt),
                                  style: const TextStyle(
                                    fontSize: 12,
                                    color: AppTheme.textHint,
                                  ),
                                ),
                              )),
                      ],
                    ),
                  ),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }

  Widget _buildStatCard(String title, String value, IconData icon, Color color) {
    return Expanded(
      child: Card(
        child: Padding(
          padding: const EdgeInsets.all(20),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Text(
                    title,
                    style: const TextStyle(
                      fontSize: 14,
                      color: AppTheme.textSecondary,
                    ),
                  ),
                  Icon(icon, color: color, size: 24),
                ],
              ),
              const SizedBox(height: 8),
              Text(
                value,
                style: TextStyle(
                  fontSize: 32,
                  fontWeight: FontWeight.bold,
                  color: color,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Future<void> _lockDevice(String macAddress) async {
    final api = context.read<ApiService>();
    final success = await api.lockScreen(macAddress);

    if (mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(success ? '锁屏命令已发送' : '发送失败'),
          backgroundColor: success ? AppTheme.secondaryColor : AppTheme.errorColor,
        ),
      );
    }
  }

  String _formatTime(DateTime time) {
    return '${time.hour.toString().padLeft(2, '0')}:${time.minute.toString().padLeft(2, '0')}';
  }
}
