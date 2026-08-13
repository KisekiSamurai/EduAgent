// EduAgent 设备管理屏幕
// 作者: Kiseki

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/api_service.dart';
import '../models/device.dart';
import '../utils/theme.dart';

class DevicesScreen extends StatefulWidget {
  const DevicesScreen({super.key});

  @override
  State<DevicesScreen> createState() => _DevicesScreenState();
}

class _DevicesScreenState extends State<DevicesScreen> {
  String _searchQuery = '';
  String _filterStatus = 'all'; // all, online, offline

  @override
  Widget build(BuildContext context) {
    final api = context.watch<ApiService>();
    var devices = api.devices;

    // 应用筛选
    if (_filterStatus == 'online') {
      devices = devices.where((d) => d.isOnline).toList();
    } else if (_filterStatus == 'offline') {
      devices = devices.where((d) => !d.isOnline).toList();
    }

    // 应用搜索
    if (_searchQuery.isNotEmpty) {
      devices = devices.where((d) =>
        d.macAddress.toLowerCase().contains(_searchQuery.toLowerCase()) ||
        d.hostname.toLowerCase().contains(_searchQuery.toLowerCase()) ||
        d.lastIp.contains(_searchQuery)
      ).toList();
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
                '终端管理',
                style: TextStyle(
                  fontSize: 24,
                  fontWeight: FontWeight.bold,
                ),
              ),
              const Spacer(),
              // 搜索框
              SizedBox(
                width: 300,
                child: TextField(
                  decoration: InputDecoration(
                    hintText: '搜索 MAC/主机名/IP...',
                    prefixIcon: const Icon(Icons.search),
                    border: OutlineInputBorder(
                      borderRadius: BorderRadius.circular(8),
                    ),
                    contentPadding: const EdgeInsets.symmetric(vertical: 8),
                  ),
                  onChanged: (value) {
                    setState(() {
                      _searchQuery = value;
                    });
                  },
                ),
              ),
              const SizedBox(width: 16),
              // 筛选按钮
              SegmentedButton<String>(
                segments: const [
                  ButtonSegment(value: 'all', label: Text('全部')),
                  ButtonSegment(value: 'online', label: Text('在线')),
                  ButtonSegment(value: 'offline', label: Text('离线')),
                ],
                selected: {_filterStatus},
                onSelectionChanged: (Set<String> selected) {
                  setState(() {
                    _filterStatus = selected.first;
                  });
                },
              ),
              const SizedBox(width: 16),
              // 刷新按钮
              IconButton(
                icon: const Icon(Icons.refresh),
                onPressed: () => api.fetchDevices(),
                tooltip: '刷新',
              ),
            ],
          ),
          const SizedBox(height: 16),

          // 统计信息
          Row(
            children: [
              _buildChip('全部: ${api.devices.length}', AppTheme.primaryColor),
              const SizedBox(width: 8),
              _buildChip('在线: ${api.devices.where((d) => d.isOnline).length}', AppTheme.secondaryColor),
              const SizedBox(width: 8),
              _buildChip('离线: ${api.devices.where((d) => !d.isOnline).length}', AppTheme.errorColor),
            ],
          ),
          const SizedBox(height: 16),

          // 设备表格
          Expanded(
            child: Card(
              child: devices.isEmpty
                  ? const Center(
                      child: Text(
                        '暂无设备数据',
                        style: TextStyle(color: AppTheme.textHint),
                      ),
                    )
                  : SingleChildScrollView(
                      child: DataTable(
                        columns: const [
                          DataColumn(label: Text('MAC地址')),
                          DataColumn(label: Text('主机名')),
                          DataColumn(label: Text('IP地址')),
                          DataColumn(label: Text('位置')),
                          DataColumn(label: Text('系统')),
                          DataColumn(label: Text('状态')),
                          DataColumn(label: Text('最后同步')),
                          DataColumn(label: Text('操作')),
                        ],
                        rows: devices.map((device) => DataRow(
                          cells: [
                            DataCell(
                              SelectableText(
                                device.macAddress,
                                style: const TextStyle(fontFamily: 'monospace', fontSize: 12),
                              ),
                            ),
                            DataCell(Text(device.hostname.isNotEmpty ? device.hostname : '-')),
                            DataCell(Text(device.lastIp.isNotEmpty ? device.lastIp : '-')),
                            DataCell(Text(device.locationCode.isNotEmpty ? device.locationCode : '-')),
                            DataCell(
                              SizedBox(
                                width: 150,
                                child: Text(
                                  device.osVersion,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(fontSize: 12),
                                ),
                              ),
                            ),
                            DataCell(
                              Container(
                                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                                decoration: BoxDecoration(
                                  color: device.isOnline
                                      ? AppTheme.secondaryColor.withOpacity(0.1)
                                      : AppTheme.errorColor.withOpacity(0.1),
                                  borderRadius: BorderRadius.circular(12),
                                ),
                                child: Row(
                                  mainAxisSize: MainAxisSize.min,
                                  children: [
                                    Container(
                                      width: 8,
                                      height: 8,
                                      decoration: BoxDecoration(
                                        color: device.isOnline
                                            ? AppTheme.secondaryColor
                                            : AppTheme.errorColor,
                                        shape: BoxShape.circle,
                                      ),
                                    ),
                                    const SizedBox(width: 6),
                                    Text(
                                      device.isOnline ? '在线' : '离线',
                                      style: TextStyle(
                                        color: device.isOnline
                                            ? AppTheme.secondaryColor
                                            : AppTheme.errorColor,
                                        fontWeight: FontWeight.w500,
                                      ),
                                    ),
                                  ],
                                ),
                              ),
                            ),
                            DataCell(
                              Text(
                                _formatDateTime(device.lastSyncAt),
                                style: const TextStyle(fontSize: 12),
                              ),
                            ),
                            DataCell(
                              Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  IconButton(
                                    icon: const Icon(Icons.lock, size: 20),
                                    onPressed: device.isOnline
                                        ? () => _lockDevice(device.macAddress)
                                        : null,
                                    tooltip: '锁屏',
                                    color: AppTheme.warningColor,
                                  ),
                                  IconButton(
                                    icon: const Icon(Icons.info_outline, size: 20),
                                    onPressed: () => _showDeviceDetails(device),
                                    tooltip: '详情',
                                  ),
                                ],
                              ),
                            ),
                          ],
                        )).toList(),
                      ),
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
        style: TextStyle(color: color, fontWeight: FontWeight.w500),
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

  void _showDeviceDetails(Device device) {
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: Text('设备详情 - ${device.hostname}'),
        content: SizedBox(
          width: 400,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              _buildDetailRow('MAC地址', device.macAddress),
              _buildDetailRow('主机名', device.hostname),
              _buildDetailRow('IP地址', device.lastIp),
              _buildDetailRow('位置', device.locationCode),
              _buildDetailRow('操作系统', device.osVersion),
              _buildDetailRow('状态', device.isOnline ? '在线' : '离线'),
              _buildDetailRow('最后同步', _formatDateTime(device.lastSyncAt)),
              _buildDetailRow('注册时间', _formatDateTime(device.createdAt)),
            ],
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context),
            child: const Text('关闭'),
          ),
          if (device.isOnline)
            ElevatedButton.icon(
              icon: const Icon(Icons.lock, size: 18),
              label: const Text('锁屏'),
              onPressed: () {
                Navigator.pop(context);
                _lockDevice(device.macAddress);
              },
            ),
        ],
      ),
    );
  }

  Widget _buildDetailRow(String label, String value) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 100,
            child: Text(
              label,
              style: const TextStyle(
                fontWeight: FontWeight.w500,
                color: AppTheme.textSecondary,
              ),
            ),
          ),
          Expanded(
            child: SelectableText(value.isNotEmpty ? value : '-'),
          ),
        ],
      ),
    );
  }

  String _formatDateTime(DateTime dt) {
    return '${dt.year}-${dt.month.toString().padLeft(2, '0')}-${dt.day.toString().padLeft(2, '0')} '
           '${dt.hour.toString().padLeft(2, '0')}:${dt.minute.toString().padLeft(2, '0')}';
  }
}
