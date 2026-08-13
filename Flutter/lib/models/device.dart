// EduAgent 设备模型
// 作者: Kiseki

class Device {
  final String macAddress;
  final String locationCode;
  final String lastIp;
  final String hostname;
  final String osVersion;
  final bool isOnline;
  final DateTime lastSyncAt;
  final DateTime createdAt;

  Device({
    required this.macAddress,
    this.locationCode = '',
    this.lastIp = '',
    this.hostname = '',
    this.osVersion = '',
    this.isOnline = false,
    required this.lastSyncAt,
    required this.createdAt,
  });

  factory Device.fromJson(Map<String, dynamic> json) {
    return Device(
      macAddress: json['macAddress'] ?? '',
      locationCode: json['locationCode'] ?? '',
      lastIp: json['lastIp'] ?? '',
      hostname: json['hostname'] ?? '',
      osVersion: json['osVersion'] ?? '',
      isOnline: json['isOnline'] ?? false,
      lastSyncAt: DateTime.parse(json['lastSyncAt'] ?? DateTime.now().toIso8601String()),
      createdAt: DateTime.parse(json['createdAt'] ?? DateTime.now().toIso8601String()),
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'macAddress': macAddress,
      'locationCode': locationCode,
      'lastIp': lastIp,
      'hostname': hostname,
      'osVersion': osVersion,
      'isOnline': isOnline,
      'lastSyncAt': lastSyncAt.toIso8601String(),
      'createdAt': createdAt.toIso8601String(),
    };
  }
}

class DeviceStatus {
  final String macAddress;
  final String ipAddress;
  final String hostname;
  final String osVersion;
  final int memoryUsageMb;
  final double cpuUsage;
  final DateTime lastSeen;

  DeviceStatus({
    required this.macAddress,
    required this.ipAddress,
    required this.hostname,
    required this.osVersion,
    required this.memoryUsageMb,
    required this.cpuUsage,
    required this.lastSeen,
  });

  factory DeviceStatus.fromJson(Map<String, dynamic> json) {
    return DeviceStatus(
      macAddress: json['macAddress'] ?? '',
      ipAddress: json['ipAddress'] ?? '',
      hostname: json['hostname'] ?? '',
      osVersion: json['osVersion'] ?? '',
      memoryUsageMb: json['memoryUsageMb'] ?? 0,
      cpuUsage: (json['cpuUsage'] ?? 0).toDouble(),
      lastSeen: DateTime.parse(json['lastSeen'] ?? DateTime.now().toIso8601String()),
    );
  }
}
