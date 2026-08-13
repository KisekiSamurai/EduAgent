// EduAgent 命令日志模型
// 作者: Kiseki

class CommandLog {
  final int logId;
  final String macAddress;
  final String commandType;
  final String payload;
  final String status;
  final String? response;
  final DateTime createdAt;
  final DateTime? executedAt;

  CommandLog({
    required this.logId,
    required this.macAddress,
    required this.commandType,
    required this.payload,
    this.status = 'PENDING',
    this.response,
    required this.createdAt,
    this.executedAt,
  });

  factory CommandLog.fromJson(Map<String, dynamic> json) {
    return CommandLog(
      logId: json['logId'] ?? 0,
      macAddress: json['macAddress'] ?? '',
      commandType: json['commandType'] ?? '',
      payload: json['payload'] ?? '',
      status: json['status'] ?? 'PENDING',
      response: json['response'],
      createdAt: DateTime.parse(json['createdAt'] ?? DateTime.now().toIso8601String()),
      executedAt: json['executedAt'] != null ? DateTime.parse(json['executedAt']) : null,
    );
  }

  bool get isPending => status == 'PENDING';
  bool get isSuccess => status == 'SUCCESS';
  bool get isFailed => status == 'FAILED';
}
