-- EduAgent 钉钉审批相关表结构
-- 作者: Kiseki

USE eduagent;

-- 解锁申请记录表
CREATE TABLE IF NOT EXISTS unlock_requests (
    request_id BIGINT AUTO_INCREMENT PRIMARY KEY COMMENT '申请ID',
    mac_address VARCHAR(17) NOT NULL COMMENT '设备MAC地址',
    ip_address VARCHAR(45) NOT NULL COMMENT '设备IP地址',
    reason VARCHAR(500) NOT NULL DEFAULT '' COMMENT '申请原因',
    user_id VARCHAR(100) NOT NULL COMMENT '申请人钉钉ID',
    process_instance_id VARCHAR(200) NULL COMMENT '钉钉审批实例ID',
    status VARCHAR(20) NOT NULL DEFAULT 'PENDING' COMMENT '状态 (PENDING/APPROVED/REJECTED/EXPIRED)',
    requested_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '申请时间',
    approved_at DATETIME NULL COMMENT '审批时间',
    expires_at DATETIME NULL COMMENT '解锁过期时间',
    approved_by VARCHAR(100) NULL COMMENT '审批人',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at DATETIME NULL ON UPDATE CURRENT_TIMESTAMP,
    INDEX idx_mac (mac_address),
    INDEX idx_status (status),
    INDEX idx_process (process_instance_id),
    FOREIGN KEY (mac_address) REFERENCES devices(mac_address) ON DELETE CASCADE
) ENGINE=InnoDB COMMENT='解锁申请记录表';

-- 解锁历史表
CREATE TABLE IF NOT EXISTS unlock_history (
    history_id BIGINT AUTO_INCREMENT PRIMARY KEY COMMENT '历史ID',
    request_id BIGINT NULL COMMENT '关联的申请ID',
    mac_address VARCHAR(17) NOT NULL COMMENT '设备MAC地址',
    unlock_type VARCHAR(20) NOT NULL COMMENT '解锁类型 (DINGTALK/MANUAL/EMERGENCY)',
    duration_minutes INT NOT NULL DEFAULT 10 COMMENT '解锁时长(分钟)',
    started_at DATETIME NOT NULL COMMENT '解锁开始时间',
    ended_at DATETIME NULL COMMENT '解锁结束时间',
    initiated_by VARCHAR(100) NOT NULL COMMENT '发起人',
    notes VARCHAR(500) NULL COMMENT '备注',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_mac (mac_address),
    INDEX idx_type (unlock_type),
    INDEX idx_started (started_at)
) ENGINE=InnoDB COMMENT='解锁历史表';

-- 紧急脱控记录表
CREATE TABLE IF NOT EXISTS emergency_escapes (
    escape_id BIGINT AUTO_INCREMENT PRIMARY KEY COMMENT '脱控ID',
    mac_address VARCHAR(17) NOT NULL COMMENT '设备MAC地址',
    ip_address VARCHAR(45) NOT NULL COMMENT '设备IP地址',
    escaped_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '脱控时间',
    reason VARCHAR(500) NULL COMMENT '原因',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_mac (mac_address),
    INDEX idx_time (escaped_at)
) ENGINE=InnoDB COMMENT='紧急脱控记录表';

-- 钉钉配置表 (可选，可从配置文件读取)
CREATE TABLE IF NOT EXISTS dingtalk_config (
    config_key VARCHAR(100) PRIMARY KEY COMMENT '配置键',
    config_value TEXT NOT NULL COMMENT '配置值',
    description VARCHAR(500) NULL COMMENT '说明',
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB COMMENT='钉钉配置表';

-- 插入默认配置
INSERT INTO dingtalk_config (config_key, config_value, description) VALUES
    ('unlock_duration_minutes', '10', '默认解锁时长(分钟)'),
    ('max_pending_requests', '1', '同一设备最大待审批请求数'),
    ('notify_admin_on_emergency', 'true', '紧急脱控时通知管理员')
ON DUPLICATE KEY UPDATE config_value = VALUES(config_value);
