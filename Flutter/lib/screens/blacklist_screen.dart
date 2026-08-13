// EduAgent 黑名单管理屏幕
// 作者: Kiseki

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/api_service.dart';
import '../utils/theme.dart';

class BlacklistScreen extends StatefulWidget {
  const BlacklistScreen({super.key});

  @override
  State<BlacklistScreen> createState() => _BlacklistScreenState();
}

class _BlacklistScreenState extends State<BlacklistScreen> {
  final _domainController = TextEditingController();
  String _selectedScope = 'GLOBAL';

  @override
  void dispose() {
    _domainController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final api = context.watch<ApiService>();
    final rules = api.blacklistRules;

    return Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // 标题栏
          Row(
            children: [
              const Text(
                '黑名单管理',
                style: TextStyle(
                  fontSize: 24,
                  fontWeight: FontWeight.bold,
                ),
              ),
              const Spacer()],
          ),
          const SizedBox(height: 16),

          // 添加规则表单
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Row(
                children: [
                  Expanded(
                    flex: 3,
                    child: TextField(
                      controller: _domainController,
                      decoration: const InputDecoration(
                        labelText: '域名关键词',
                        hintText: '例如: bilibili.com',
                        prefixIcon: Icon(Icons.language),
                      ),
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    flex: 1,
                    child: DropdownButtonFormField<String>(
                      value: _selectedScope,
                      decoration: const InputDecoration(
                        labelText: '作用域',
                      ),
                      items: const [
                        DropdownMenuItem(value: 'GLOBAL', child: Text('全局')),
                        DropdownMenuItem(value: 'CLASSROOM', child: Text('教室')),
                      ],
                      onChanged: (value) {
                        setState(() {
                          _selectedScope = value ?? 'GLOBAL';
                        });
                      },
                    ),
                  ),
                  const SizedBox(width: 16),
                  ElevatedButton.icon(
                    icon: const Icon(Icons.add),
                    label: const Text('添加规则'),
                    onPressed: _addRule,
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),

          // 规则统计
          Row(
            children: [
              _buildStatChip('总规则: ${rules.length}', AppTheme.primaryColor),
              const SizedBox(width: 8),
              _buildStatChip('已启用: ${rules.where((r) => r.isActive).length}', AppTheme.secondaryColor),
              const SizedBox(width: 8),
              _buildStatChip('已暂停: ${rules.where((r) => !r.isActive).length}', AppTheme.warningColor),
            ],
          ),
          const SizedBox(height: 16),

          // 规则列表
          Expanded(
            child: Card(
              child: rules.isEmpty
                  ? const Center(
                      child: Column(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          Icon(Icons.block, size: 64, color: AppTheme.textHint),
                          SizedBox(height: 16),
                          Text(
                            '暂无黑名单规则',
                            style: TextStyle(color: AppTheme.textHint),
                          ),
                        ],
                      ),
                    )
                  : ListView.separated(
                      itemCount: rules.length,
                      separatorBuilder: (context, index) => const Divider(height: 1),
                      itemBuilder: (context, index) {
                        final rule = rules[index];
                        return ListTile(
                          leading: Container(
                            width: 48,
                            height: 48,
                            decoration: BoxDecoration(
                              color: rule.isActive
                                  ? AppTheme.errorColor.withOpacity(0.1)
                                  : AppTheme.textHint.withOpacity(0.1),
                              borderRadius: BorderRadius.circular(8),
                            ),
                            child: Icon(
                              Icons.block,
                              color: rule.isActive ? AppTheme.errorColor : AppTheme.textHint,
                            ),
                          ),
                          title: Text(
                            rule.domainKeyword,
                            style: const TextStyle(
                              fontWeight: FontWeight.w500,
                              fontFamily: 'monospace',
                            ),
                          ),
                          subtitle: Row(
                            children: [
                              Container(
                                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                                decoration: BoxDecoration(
                                  color: rule.targetScope == 'GLOBAL'
                                      ? AppTheme.primaryColor.withOpacity(0.1)
                                      : AppTheme.warningColor.withOpacity(0.1),
                                  borderRadius: BorderRadius.circular(4),
                                ),
                                child: Text(
                                  rule.targetScope,
                                  style: TextStyle(
                                    fontSize: 11,
                                    color: rule.targetScope == 'GLOBAL'
                                        ? AppTheme.primaryColor
                                        : AppTheme.warningColor,
                                  ),
                                ),
                              ),
                              const SizedBox(width: 8),
                              Text(
                                'ID: ${rule.ruleId}',
                                style: const TextStyle(fontSize: 11, color: AppTheme.textHint),
                              ),
                            ],
                          ),
                          trailing: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              Switch(
                                value: rule.isActive,
                                onChanged: (value) => _toggleRule(rule.ruleId, value),
                                activeColor: AppTheme.secondaryColor,
                              ),
                              IconButton(
                                icon: const Icon(Icons.delete, color: AppTheme.errorColor),
                                onPressed: () => _deleteRule(rule.ruleId, rule.domainKeyword),
                                tooltip: '删除',
                              ),
                            ],
                          ),
                        );
                      },
                    ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildStatChip(String label, Color color) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
      decoration: BoxDecoration(
        color: color.withOpacity(0.1),
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: color.withOpacity(0.3)),
      ),
      child: Text(
        label,
        style: TextStyle(color: color, fontWeight: FontWeight.w500, fontSize: 13),
      ),
    );
  }

  Future<void> _addRule() async {
    final domain = _domainController.text.trim();
    if (domain.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('请输入域名关键词'),
          backgroundColor: AppTheme.warningColor,
        ),
      );
      return;
    }

    final api = context.read<ApiService>();
    final success = await api.addBlacklistRule(domain, _selectedScope);

    if (mounted) {
      if (success) {
        _domainController.clear();
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('规则添加成功'),
            backgroundColor: AppTheme.secondaryColor,
          ),
        );
      } else {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('添加失败，请重试'),
            backgroundColor: AppTheme.errorColor,
          ),
        );
      }
    }
  }

  Future<void> _toggleRule(int ruleId, bool enabled) async {
    // TODO: 实现规则启停
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(enabled ? '规则已启用' : '规则已暂停'),
      ),
    );
  }

  Future<void> _deleteRule(int ruleId, String domain) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('确认删除'),
        content: Text('确定要删除规则 "$domain" 吗？'),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: const Text('取消'),
          ),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: AppTheme.errorColor),
            onPressed: () => Navigator.pop(context, true),
            child: const Text('删除'),
          ),
        ],
      ),
    );

    if (confirmed == true) {
      final api = context.read<ApiService>();
      final success = await api.deleteBlacklistRule(ruleId);

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(success ? '删除成功' : '删除失败'),
            backgroundColor: success ? AppTheme.secondaryColor : AppTheme.errorColor,
          ),
        );
      }
    }
  }
}
