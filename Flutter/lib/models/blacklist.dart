// EduAgent 黑名单模型
// 作者: Kiseki

class BlacklistRule {
  final int ruleId;
  final String domainKeyword;
  final String targetScope;
  final int status;
  final DateTime createdAt;
  final DateTime? updatedAt;

  BlacklistRule({
    required this.ruleId,
    required this.domainKeyword,
    this.targetScope = 'GLOBAL',
    this.status = 1,
    required this.createdAt,
    this.updatedAt,
  });

  factory BlacklistRule.fromJson(Map<String, dynamic> json) {
    return BlacklistRule(
      ruleId: json['ruleId'] ?? 0,
      domainKeyword: json['domainKeyword'] ?? '',
      targetScope: json['targetScope'] ?? 'GLOBAL',
      status: json['status'] ?? 1,
      createdAt: DateTime.parse(json['createdAt'] ?? DateTime.now().toIso8601String()),
      updatedAt: json['updatedAt'] != null ? DateTime.parse(json['updatedAt']) : null,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'ruleId': ruleId,
      'domainKeyword': domainKeyword,
      'targetScope': targetScope,
      'status': status,
    };
  }

  bool get isActive => status == 1;
}
