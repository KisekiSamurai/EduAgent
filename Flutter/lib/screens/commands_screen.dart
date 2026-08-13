// EduAgent 命令日志屏幕
// 作者: Kiseki

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/api_service.dart';
import '../utils/theme.dart';

class CommandsScreen extends StatefulWidget {
  const CommandsScreen({super.key});

  @override
  State<CommandsScreen> createState() => _CommandsScreenState();
}

class _CommandsScreenState extends State<CommandsScreen> {
  String _filterStatus = 'all';

  @override
  Widget build(BuildContext context) {
    final api = context.watch<ApiService>();
    var logs = api.commandLogs;

    // 应用筛选
    if (_filterStatus == 'pending') {
      logs = logs.where((l) => l.isPending).toList();
    } else if (_filterStatus == 'success') {
      logs = logs.where((l) => l.isSuccess).toList();
    } else if (_filterStatus == 'failed') {
      logs = logs.where((l) => l.isFailed).toList();
    }

    return Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // 标题栏
          Row(
            children: [
              const Text(
                '命令日志',
                style: TextStyle(
                  fontSize: 24,
                  fontWeight: FontWeight.bold,
                ),
              ),
              const Spacer(),
              // 筛选按钮
              SegmentedButton<String>(
                segments: const [
                  ButtonSegment(value: 'all', label: Text('全部')),
                  ButtonSegment(value: 'pending', label: Text('执行中')),
                  ButtonSegment(value: 'success', label: Text('成功')),
                  ButtonSegment(value: 'failed', label: Text('失败')),
                ],
                selected: {_filterStatus},
                onSelectionChanged: (Set<String> selected) {
                  setState(() {
                    _filterStatus = selected.first;
                  });
                },
              ),
              const SizedBox(width: 16),
              IconButton(
                icon: const Icon(Icons.refresh),
                onPressed: () => api.fetchCommandLogs(),
                tooltip: '刷新',
              ),
            ],
          ),
          const SizedBox(height: 16),

          // 统计信息
          Row(
            children: [
              _buildChip('全部: ${api.commandLogs.length}', AppTheme.primaryColor),
              const SizedBox(width: 8),
              _buildChip(
                '执行中: ${api.commandLogs.where((l) => l.isPending).length}',
                AppTheme.warningColor,
              ),
              const SizedBox(width: 8),
              _buildChip(
                '成功: ${api.commandLogs.where((l) => l.isSuccess).length}',
                AppTheme.secondaryColor,
              ),
              const SizedBox(width: 8),
              _buildChip(
                '失败: ${api.commandLogs.where((l) => l.isFailed).length}',
                AppTheme.errorColor,
              ),
            ],
          ),
          const SizedBox(height: 16),

          // 命令列表
          Expanded(
            child: Card(
              child: logs.isEmpty
                  ? const Center(
                      child: Column(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          Icon(Icons.terminal, size: 64, color: AppTheme.textHint),
                          SizedBox(height: 16),
                          Text(
                            '暂无命令记录',
                            style: TextStyle(color: AppTheme.textHint),
                          ),
                        ],
                      ),
                    )
                  : ListView.separated(
                      itemCount: logs.length,
                      separatorBuilder: (context, index) => const Divider(height: 1),
                      itemBuilder: (context, index) {
                        final log = logs[index];
                        return ExpansionTile(
                          leading: _buildStatusIcon(log.status),
                          title: Row(
                            children: [
                              Container(
                                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                                decoration: BoxDecoration(
                                  color: _getTypeColor(log.commandType).withOpacity(0.1),
                                  borderRadius: BorderRadius.circular(4),
                                ),
                                child: Text(
                                  log.commandType,
                                  style: TextStyle(
                                    fontSize: 12,
                                    color: _getTypeColor(log.commandType),
                                    fontWeight: FontWeight.w500,
                                  ),
                                ),
                              ),
                              const SizedBox(width: 12),
                              Expanded(
                                child: Text(
                                  log.macAddress,
                                  style: const TextStyle(
                                    fontFamily: 'monospace',
                                    fontSize: 13,
                                  ),
                                ),
                              ),
                            ],
                          ),
                          subtitle: Text(
                            _formatDateTime(log.createdAt),
                            style: const TextStyle(fontSize: 11, color: AppTheme.textHint),
                          ),
                          trailing: Container(
                            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                            decoration: BoxDecoration(
                              color: _getStatusColor(log.status).withOpacity(0.1),
                              borderRadius: BorderRadius.circular(12),
                            ),
                            child: Text(
                              _getStatusText(log.status),
                              style: TextStyle(
                                fontSize: 12,
                                color: _getStatusColor(log.status),
                                fontWeight: FontWeight.w500,
                              ),
                            ),
                          ),
                          children: [
                            Padding(
                              padding: const EdgeInsets.all(16),
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const Text(
                                    '命令内容:',
                                    style: TextStyle(
                                      fontWeight: FontWeight.w500,
                                      color: AppTheme.textSecondary,
                                    ),
                                  ),
                                  const SizedBox(height: 8),
                                  Container(
                                    width: double.infinity,
                                    padding: const EdgeInsets.all(12),
                                    decoration: BoxDecoration(
                                      color: Colors.grey[100],
                                      borderRadius: BorderRadius.circular(8),
                                    ),
                                    child: SelectableText(
                                      log.payload,
                                      style: const TextStyle(
                                        fontFamily: 'monospace',
                                        fontSize: 12,
                                      ),
                                    ),
                                  ),
                                  if (log.response != null) ...[
                                    const SizedBox(height: 16),
                                    const Text(
                                      '执行结果:',
                                      style: TextStyle(
                                        fontWeight: FontWeight.w500,
                                        color: AppTheme.textSecondary,
                                      ),
                                    ),
                                    const SizedBox(height: 8),
                                    Container(
                                      width: double.infinity,
                                      padding: const EdgeInsets.all(12),
                                      decoration: BoxDecoration(
                                        color: log.isSuccess
                                            ? AppTheme.secondaryColor.withOpacity(0.05)
                                            : AppTheme.errorColor.withOpacity(0.05),
                                        borderRadius: BorderRadius.circular(8),
                                        border: Border.all(
                                          color: log.isSuccess
                                              ? AppTheme.secondaryColor.withOpacity(0.2)
                                              : AppTheme.errorColor.withOpacity(0.2),
                                        ),
                                      ),
                                      child: SelectableText(
                                        log.response!,
                                        style: const TextStyle(
                                          fontFamily: 'monospace',
                                          fontSize: 12,
                                        ),
                                      ),
                                    ),
                                  ],
                                  if (log.executedAt != null) ...[
                                    const SizedBox(height: 12),
                                    Text(
                                      '执行时间: ${_formatDateTime(log.executedAt!)}',
                                      style: const TextStyle(
                                        fontSize: 12,
                                        color: AppTheme.textHint,
                                      ),
                                    ),
                                  ],
                                ],
                              ),
                            ),
                          ],
                        );
                      },
                    ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildChip(String label, Color color) {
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

  Widget _buildStatusIcon(String status) {
    switch (status) {
      case 'SUCCESS':
        return const CircleAvatar(
          backgroundColor: AppTheme.secondaryColor,
          radius: 16,
          child: Icon(Icons.check, color: Colors.white, size: 18),
        );
      case 'FAILED':
        return const CircleAvatar(
          backgroundColor: AppTheme.errorColor,
          radius: 16,
          child: Icon(Icons.close, color: Colors.white, size: 18),
        );
      default:
        return const CircleAvatar(
          backgroundColor: AppTheme.warningColor,
          radius: 16,
          child: Icon(Icons.hourglass_empty, color: Colors.white, size: 18),
        );
    }
  }

  Color _getStatusColor(String status) {
    switch (status) {
      case 'SUCCESS':
        return AppTheme.secondaryColor;
      case 'FAILED':
        return AppTheme.errorColor;
      default:
        return AppTheme.warningColor;
    }
  }

  String _getStatusText(String status) {
    switch (status) {
      case 'SUCCESS':
        return '成功';
      case 'FAILED':
        return '失败';
      default:
        return '执行中';
    }
  }

  Color _getTypeColor(String type) {
    switch (type) {
      case 'LOCK_SCREEN':
        return AppTheme.warningColor;
      case 'KILL_PROCESS':
        return AppTheme.errorColor;
      case 'UPDATE_BLACKLIST':
        return AppTheme.primaryColor;
      default:
        return AppTheme.textSecondary;
    }
  }

  String _formatDateTime(DateTime dt) {
    return '${dt.year}-${dt.month.toString().padLeft(2, '0')}-${dt.day.toString().padLeft(2, '0')} '
           '${dt.hour.toString().padLeft(2, '0')}:${dt.minute.toString().padLeft(2, '0')}:${dt.second.toString().padLeft(2, '0')}';
  }
}
