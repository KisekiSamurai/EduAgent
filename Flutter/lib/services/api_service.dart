// EduAgent API 服务
// 作者: Kiseki

import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:http/http.dart' as http;
import '../models/device.dart';
import '../models/blacklist.dart';
import '../models/command_log.dart';

class ApiService extends ChangeNotifier {
  String _baseUrl = 'http://localhost:5000';
  bool _isConnected = false;
  List<Device> _devices = [];
  List<BlacklistRule> _blacklistRules = [];
  List<CommandLog> _commandLogs = [];

  // Getters
  bool get isConnected => _isConnected;
  List<Device> get devices => _devices;
  List<BlacklistRule> get blacklistRules => _blacklistRules;
  List<CommandLog> get commandLogs => _commandLogs;
  int get onlineCount => _devices.where((d) => d.isOnline).length;

  void setBaseUrl(String url) {
    _baseUrl = url;
    notifyListeners();
  }

  Future<bool> checkConnection() async {
    try {
      final response = await http.get(
        Uri.parse('$_baseUrl/health'),
      ).timeout(const Duration(seconds: 5));

      _isConnected = response.statusCode == 200;
      notifyListeners();
      return _isConnected;
    } catch (e) {
      _isConnected = false;
      notifyListeners();
      return false;
    }
  }

  Future<void> fetchDevices() async {
    try {
      final response = await http.get(
        Uri.parse('$_baseUrl/api/devices'),
      );

      if (response.statusCode == 200) {
        final List<dynamic> data = json.decode(response.body);
        _devices = data.map((json) => Device.fromJson(json)).toList();
        notifyListeners();
      }
    } catch (e) {
      debugPrint('获取设备失败: $e');
    }
  }

  Future<DeviceStatus?> getDeviceStatus(String macAddress) async {
    try {
      final response = await http.get(
        Uri.parse('$_baseUrl/api/devices/$macAddress/status'),
      );

      if (response.statusCode == 200) {
        return DeviceStatus.fromJson(json.decode(response.body));
      }
    } catch (e) {
      debugPrint('获取设备状态失败: $e');
    }
    return null;
  }

  Future<void> fetchBlacklist() async {
    try {
      final response = await http.get(
        Uri.parse('$_baseUrl/api/blacklist'),
      );

      if (response.statusCode == 200) {
        final List<dynamic> data = json.decode(response.body);
        _blacklistRules = data.map((json) => BlacklistRule.fromJson(json)).toList();
        notifyListeners();
      }
    } catch (e) {
      debugPrint('获取黑名单失败: $e');
    }
  }

  Future<bool> addBlacklistRule(String domain, String scope) async {
    try {
      final response = await http.post(
        Uri.parse('$_baseUrl/api/blacklist'),
        headers: {'Content-Type': 'application/json'},
        body: json.encode({
          'domainKeyword': domain,
          'targetScope': scope,
          'status': 1,
        }),
      );

      if (response.statusCode == 201) {
        await fetchBlacklist();
        return true;
      }
    } catch (e) {
      debugPrint('添加黑名单规则失败: $e');
    }
    return false;
  }

  Future<bool> deleteBlacklistRule(int ruleId) async {
    try {
      final response = await http.delete(
        Uri.parse('$_baseUrl/api/blacklist/$ruleId'),
      );

      if (response.statusCode == 200) {
        await fetchBlacklist();
        return true;
      }
    } catch (e) {
      debugPrint('删除黑名单规则失败: $e');
    }
    return false;
  }

  Future<void> fetchCommandLogs({String? macAddress, int limit = 100}) async {
    try {
      final queryParams = {
        'limit': limit.toString(),
      };
      if (macAddress != null) {
        queryParams['macAddress'] = macAddress;
      }

      final uri = Uri.parse('$_baseUrl/api/commands/logs').replace(
        queryParameters: queryParams,
      );

      final response = await http.get(uri);

      if (response.statusCode == 200) {
        final List<dynamic> data = json.decode(response.body);
        _commandLogs = data.map((json) => CommandLog.fromJson(json)).toList();
        notifyListeners();
      }
    } catch (e) {
      debugPrint('获取命令日志失败: $e');
    }
  }

  Future<bool> sendCommand(String macAddress, String type, dynamic payload) async {
    try {
      final response = await http.post(
        Uri.parse('$_baseUrl/api/commands/send'),
        headers: {'Content-Type': 'application/json'},
        body: json.encode({
          'targetMac': macAddress,
          'type': type,
          'payload': payload,
        }),
      );

      if (response.statusCode == 200) {
        await fetchCommandLogs();
        return true;
      }
    } catch (e) {
      debugPrint('发送命令失败: $e');
    }
    return false;
  }

  Future<bool> broadcastCommand(String type, dynamic payload) async {
    try {
      final response = await http.post(
        Uri.parse('$_baseUrl/api/commands/broadcast'),
        headers: {'Content-Type': 'application/json'},
        body: json.encode({
          'type': type,
          'payload': payload,
        }),
      );

      if (response.statusCode == 200) {
        await fetchCommandLogs();
        return true;
      }
    } catch (e) {
      debugPrint('广播命令失败: $e');
    }
    return false;
  }

  Future<bool> lockScreen(String macAddress) async {
    return sendCommand(macAddress, 'LOCK_SCREEN', null);
  }

  Future<bool> killProcess(String macAddress, String processName) async {
    return sendCommand(macAddress, 'KILL_PROCESS', processName);
  }

  Future<bool> updateBlacklist(List<String> domains) async {
    return broadcastCommand('UPDATE_BLACKLIST', {
      'domains': domains,
      'redirectUrl': 'http://127.0.0.1:49999/blocked',
    });
  }
}
