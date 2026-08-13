-- EduAgent 终端管控系统数据库结构
-- 支持 MySQL 8.0+

CREATE DATABASE IF NOT EXISTS eduagent
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE eduagent;

-- 终端资产表
CREATE TABLE IF NOT EXISTS devices (
    mac_address VARCHAR(17) PRIMARY KEY COMMENT '物理网卡唯一标识 (AA:BB:CC:DD:EE:FF)',
    location_code VARCHAR(50) NOT NULL DEFAULT '' COMMENT '物理位置编码 (如 S1-C04)',
    last_ip VARCHAR(45) NOT NULL DEFAULT '' COMMENT '最后上报的内网IP',
    hostname VARCHAR(100) NOT NULL DEFAULT '' COMMENT '主机名',
    os_version VARCHAR(200) NOT NULL DEFAULT '' COMMENT '操作系统版本',
    is_online TINYINT(1) NOT NULL DEFAULT 0 COMMENT '是否在线',
    last_sync_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '最后一次同步时间',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '首次注册时间',
    INDEX idx_location (location_code),
    INDEX idx_online (is_online),
    INDEX idx_last_sync (last_sync_at)
) ENGINE=InnoDB COMMENT='终端设备资产表';

-- 黑名单策略表
CREATE TABLE IF NOT EXISTS blacklists (
    rule_id INT AUTO_INCREMENT PRIMARY KEY COMMENT '规则ID',
    domain_keyword VARCHAR(255) NOT NULL COMMENT '封禁域名特征 (如 bilibili.com)',
    target_scope VARCHAR(100) NOT NULL DEFAULT 'GLOBAL' COMMENT '作用域 (GLOBAL 或 教室代码)',
    status TINYINT NOT NULL DEFAULT 1 COMMENT '状态 (1=生效, 0=暂停)',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '创建时间',
    updated_at DATETIME NULL COMMENT '最后更新时间',
    INDEX idx_status (status),
    INDEX idx_scope (target_scope),
    UNIQUE KEY uk_domain_scope (domain_keyword, target_scope)
) ENGINE=InnoDB COMMENT='黑名单策略表';

-- 指令执行日志表
CREATE TABLE IF NOT EXISTS command_logs (
    log_id BIGINT AUTO_INCREMENT PRIMARY KEY COMMENT '日志ID',
    mac_address VARCHAR(17) NOT NULL COMMENT '执行设备的MAC地址',
    command_type VARCHAR(50) NOT NULL COMMENT '命令类型',
    payload JSON NOT NULL COMMENT '下发的具体指令内容',
    status VARCHAR(20) NOT NULL DEFAULT 'PENDING' COMMENT '状态 (PENDING/SUCCESS/FAILED)',
    response JSON NULL COMMENT '执行响应结果',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT '创建时间',
    executed_at DATETIME NULL COMMENT '执行完成时间',
    INDEX idx_mac (mac_address),
    INDEX idx_status (status),
    INDEX idx_created (created_at),
    FOREIGN KEY (mac_address) REFERENCES devices(mac_address) ON DELETE CASCADE
) ENGINE=InnoDB COMMENT='指令执行日志表';

-- 终端分组表 (可选)
CREATE TABLE IF NOT EXISTS device_groups (
    group_id INT AUTO_INCREMENT PRIMARY KEY COMMENT '分组ID',
    group_name VARCHAR(100) NOT NULL COMMENT '分组名称',
    description VARCHAR(500) DEFAULT '' COMMENT '分组描述',
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY uk_name (group_name)
) ENGINE=InnoDB COMMENT='终端分组表';

-- 终端分组关联表 (可选)
CREATE TABLE IF NOT EXISTS device_group_members (
    mac_address VARCHAR(17) NOT NULL,
    group_id INT NOT NULL,
    PRIMARY KEY (mac_address, group_id),
    FOREIGN KEY (mac_address) REFERENCES devices(mac_address) ON DELETE CASCADE,
    FOREIGN KEY (group_id) REFERENCES device_groups(group_id) ON DELETE CASCADE
) ENGINE=InnoDB COMMENT='终端分组关联表';

-- 系统配置表 (可选)
CREATE TABLE IF NOT EXISTS system_config (
    config_key VARCHAR(100) PRIMARY KEY COMMENT '配置键',
    config_value TEXT NOT NULL COMMENT '配置值',
    description VARCHAR(500) DEFAULT '' COMMENT '配置说明',
    updated_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB COMMENT='系统配置表';

-- 插入默认配置
INSERT INTO system_config (config_key, config_value, description) VALUES
    ('redirect_url', 'http://127.0.0.1:49999/blocked', '拦截后重定向的URL'),
    ('heartbeat_interval', '30', '心跳间隔(秒)'),
    ('status_ttl', '60', '状态过期时间(秒)')
ON DUPLICATE KEY UPDATE config_value = VALUES(config_value);
