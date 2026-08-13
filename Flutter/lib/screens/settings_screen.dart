// EduAgent 设置屏幕
// 作者: Kiseki

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/api_service.dart';
import '../utils/theme.dart';

class SettingsScreen extends StatefulWidget {
  const SettingsScreen({super.key});

  @override
  State<SettingsScreen> createState() => _SettingsScreenState();
}

class _SettingsScreenState extends State<SettingsScreen> {
  final _serverUrlController = TextEditingController();
  final _formKey = GlobalKey<FormState>();

  @override
  void initState() {
    super.initState();
    final api = context.read<ApiService>();
    _serverUrlController.text = 'http://localhost:5000';
  }

  @override
  void dispose() {
    _serverUrlController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('设置'),
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // 服务器连接设置
            Card(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text(
                      '服务器连接',
                      style: TextStyle(
                        fontSize: 18,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                    const SizedBox(height: 16),
                    Form(
                      key: _formKey,
                      child: Row(
                        children: [
                          Expanded(
                            child: TextFormField(
                              controller: _serverUrlController,
                              decoration: const InputDecoration(
                                labelText: '服务器地址',
                                hintText: 'http://192.168.1.100:5001',
                                prefixIcon: Icon(Icons.cloud),
                              ),
                              validator: (value) {
                                if (value == null || value.isEmpty) {
                                  return '请输入服务器地址';
                                }
                                if (!Uri.tryParse(value)!.isAbsolute) {
                                  return '请输入有效的URL';
                                }
                                return null;
                              },
                            ),
                          ),
                          const SizedBox(width: 16),
                          ElevatedButton.icon(
                            icon: const Icon(Icons.save),
                            label: const Text('保存'),
                            onPressed: _saveServerUrl,
                          ),
                          const SizedBox(width: 8),
                          OutlinedButton.icon(
                            icon: const Icon(Icons.wifi_find),
                            label: const Text('测试连接'),
                            onPressed: _testConnection,
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 24),

            // 关于信息
            Card(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text(
                      '关于',
                      style: TextStyle(
                        fontSize: 18,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                    const SizedBox(height: 16),
                    _buildInfoRow('软件名称', 'EduAgent 终端管控系统'),
                    _buildInfoRow('版本', '1.0.0'),
                    _buildInfoRow('作者', 'Kiseki'),
                    _buildInfoRow('构建时间', '2026-08-13'),
                    const SizedBox(height: 16),
                    const Divider(),
                    const SizedBox(height: 16),
                    const Text(
                      '系统说明',
                      style: TextStyle(
                        fontSize: 14,
                        fontWeight: FontWeight.w500,
                        color: AppTheme.textSecondary,
                      ),
                    ),
                    const SizedBox(height: 8),
                    const Text(
                      'EduAgent 是一套专为教学机房和企业内网设计的终端管控系统。\n'
                      '采用 Ring 3 极限提权 + PAC 代理劫持架构，实现零网络冲突、零误杀的终端管理。',
                      style: TextStyle(
                        fontSize: 13,
                        color: AppTheme.textSecondary,
                        height: 1.6,
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 24),

            // 模块状态
            Card(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text(
                      '模块状态',
                      style: TextStyle(
                        fontSize: 18,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                    const SizedBox(height: 16),
                    _buildModuleStatus('ModuleA (通信守护进程)', true),
                    _buildModuleStatus('ModuleB (执行引擎)', true),
                    _buildModuleStatus('PAC Engine (代理劫持)', true),
                    _buildModuleStatus('Server A (WebSocket网关)', true),
                    _buildModuleStatus('Server B (管理后台)', true),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildInfoRow(String label, String value) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 8),
      child: Row(
        children: [
          SizedBox(
            width: 100,
            child: Text(
              label,
              style: const TextStyle(
                color: AppTheme.textSecondary,
              ),
            ),
          ),
          Expanded(
            child: Text(
              value,
              style: const TextStyle(
                fontWeight: FontWeight.w500,
              ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildModuleStatus(String name, bool isRunning) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 8),
      child: Row(
        children: [
          Container(
            width: 12,
            height: 12,
            decoration: BoxDecoration(
              color: isRunning ? AppTheme.secondaryColor : AppTheme.errorColor,
              shape: BoxShape.circle,
            ),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Text(name),
          ),
          Text(
            isRunning ? '运行中' : '已停止',
            style: TextStyle(
              color: isRunning ? AppTheme.secondaryColor : AppTheme.errorColor,
              fontWeight: FontWeight.w500,
            ),
          ),
        ],
      ),
    );
  }

  void _saveServerUrl() {
    if (_formKey.currentState!.validate()) {
      final api = context.read<ApiService>();
      api.setBaseUrl(_serverUrlController.text.trim());

      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('服务器地址已保存'),
          backgroundColor: AppTheme.secondaryColor,
        ),
      );
    }
  }

  Future<void> _testConnection() async {
    final api = context.read<ApiService>();
    api.setBaseUrl(_serverUrlController.text.trim());

    final connected = await api.checkConnection();

    if (mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(connected ? '连接成功' : '连接失败'),
          backgroundColor: connected ? AppTheme.secondaryColor : AppTheme.errorColor,
        ),
      );
    }
  }
}
