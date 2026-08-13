// EduAgent 管理面板 - 主窗体
// 作者: Kiseki

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace EduAgent.ManagementPanel;

public class MainForm : Form
{
    private readonly ApiService _api;
    private Panel sidebarPanel;
    private Panel contentPanel;
    private Panel headerPanel;
    private Label lblTitle;
    private Label lblStatus;
    private int selectedIndex = 0;
    private Button[] navButtons;
    private System.Windows.Forms.Timer refreshTimer;

    // 颜色主题
    private static readonly Color PrimaryColor = Color.FromArgb(24, 144, 255);
    private static readonly Color SuccessColor = Color.FromArgb(82, 196, 26);
    private static readonly Color WarningColor = Color.FromArgb(250, 173, 20);
    private static readonly Color ErrorColor = Color.FromArgb(255, 77, 79);
    private static readonly Color BgColor = Color.FromArgb(240, 242, 255);
    private static readonly Color SidebarColor = Color.FromArgb(0, 21, 41);
    private static readonly Color CardColor = Color.White;

    public MainForm()
    {
        _api = new ApiService();
        InitializeComponent();
        SetupRefreshTimer();
        _ = InitializeAsync();
    }

    private void InitializeComponent()
    {
        // 窗体设置
        this.Text = "EduAgent 终端管控系统";
        this.Size = new Size(1280, 800);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = BgColor;
        this.Font = new Font("Microsoft YaHei UI", 9F);
        this.MinimumSize = new Size(1024, 600);

        // 侧边栏
        sidebarPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 220,
            BackColor = SidebarColor
        };
        this.Controls.Add(sidebarPanel);

        // 侧边栏标题
        var sidebarTitle = new Label
        {
            Text = "🎓 EduAgent",
            Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
            ForeColor = Color.White,
            Location = new Point(20, 20),
            Size = new Size(180, 40),
            TextAlign = ContentAlignment.MiddleLeft
        };
        sidebarPanel.Controls.Add(sidebarTitle);

        var sidebarSubTitle = new Label
        {
            Text = "终端管控系统",
            Font = new Font("Microsoft YaHei UI", 10F),
            ForeColor = Color.FromArgb(150, 150, 150),
            Location = new Point(20, 55),
            Size = new Size(180, 25)
        };
        sidebarPanel.Controls.Add(sidebarSubTitle);

        // 导航按钮
        string[] navTexts = { "📊 仪表盘", "💻 终端管理", "🚫 黑名单", "📋 命令日志", "🔍 网络发现", "ℹ️ 关于" };
        navButtons = new Button[navTexts.Length];

        for (int i = 0; i < navTexts.Length; i++)
        {
            int index = i;
            navButtons[i] = new Button
            {
                Text = navTexts[i],
                Size = new Size(200, 45),
                Location = new Point(10, 100 + i * 50),
                FlatStyle = FlatStyle.Flat,
                BackColor = i == 0 ? PrimaryColor : Color.Transparent,
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 11F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(20, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            navButtons[i].FlatAppearance.BorderSize = 0;
            navButtons[i].FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 50, 70);
            navButtons[i].Click += (s, e) => SelectPage(index);
            sidebarPanel.Controls.Add(navButtons[i]);
        }

        // 版本信息
        var versionLabel = new Label
        {
            Text = "v1.0.0 | 作者: Kiseki",
            ForeColor = Color.FromArgb(100, 100, 100),
            Location = new Point(20, this.ClientSize.Height - 40),
            Size = new Size(180, 25),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
        sidebarPanel.Controls.Add(versionLabel);

        // 内容区域
        contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = BgColor,
            Padding = new Padding(20)
        };
        this.Controls.Add(contentPanel);

        // 初始显示仪表盘
        ShowDashboard();
    }

    private void SetupRefreshTimer()
    {
        refreshTimer = new System.Windows.Forms.Timer();
        refreshTimer.Interval = 30000; // 30秒刷新
        refreshTimer.Tick += async (s, e) =>
        {
            await _api.CheckConnectionAsync();
            await _api.FetchDevicesAsync();
            await _api.FetchBlacklistAsync();
            await _api.FetchCommandLogsAsync();
            UpdateStatusBar();
        };
        refreshTimer.Start();
    }

    private async System.Threading.Tasks.Task InitializeAsync()
    {
        await _api.CheckConnectionAsync();
        await _api.FetchDevicesAsync();
        await _api.FetchBlacklistAsync();
        await _api.FetchCommandLogsAsync();
        UpdateStatusBar();
        ShowDashboard();
    }

    private void UpdateStatusBar()
    {
        if (lblStatus != null)
        {
            lblStatus.Text = _api.IsConnected ? "● 已连接" : "○ 未连接";
            lblStatus.ForeColor = _api.IsConnected ? SuccessColor : ErrorColor;
        }
    }

    private void SelectPage(int index)
    {
        selectedIndex = index;
        for (int i = 0; i < navButtons.Length; i++)
        {
            navButtons[i].BackColor = i == index ? PrimaryColor : Color.Transparent;
        }

        contentPanel.Controls.Clear();
        switch (index)
        {
            case 0: ShowDashboard(); break;
            case 1: ShowDevices(); break;
            case 2: ShowBlacklist(); break;
            case 3: ShowCommandLogs(); break;
            case 4: ShowNetworkDiscovery(); break;
            case 5: ShowAbout(); break;
        }
    }

    private void ShowDashboard()
    {
        var onlineCount = _api.Devices.Count(d => d.IsOnline);
        var totalCount = _api.Devices.Count;
        var ruleCount = _api.BlacklistRules.Count(r => r.IsActive);
        var cmdCount = _api.CommandLogs.Count;

        // 统计卡片
        var cardsPanel = new Panel
        {
            Location = new Point(0, 0),
            Size = new Size(contentPanel.Width - 40, 120),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        contentPanel.Controls.Add(cardsPanel);

        CreateStatCard(cardsPanel, 0, "在线终端", onlineCount.ToString(), SuccessColor);
        CreateStatCard(cardsPanel, 1, "总终端数", totalCount.ToString(), PrimaryColor);
        CreateStatCard(cardsPanel, 2, "活跃规则", ruleCount.ToString(), WarningColor);
        CreateStatCard(cardsPanel, 3, "今日命令", cmdCount.ToString(), ErrorColor);

        // 在线设备列表
        var deviceGroupBox = new GroupBox
        {
            Text = "在线设备",
            Location = new Point(0, 140),
            Size = new Size((contentPanel.Width - 60) / 2, 400),
            Anchor = AnchorStyles.Top | AnchorStyles.Left,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
        };
        contentPanel.Controls.Add(deviceGroupBox);

        var deviceList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        deviceList.Columns.Add("主机名", 120);
        deviceList.Columns.Add("IP 地址", 120);
        deviceList.Columns.Add("MAC 地址", 150);
        deviceList.Columns.Add("状态", 60);
        deviceGroupBox.Controls.Add(deviceList);

        foreach (var device in _api.Devices.Where(d => d.IsOnline))
        {
            var item = new ListViewItem(device.Hostname);
            item.SubItems.Add(device.LastIp);
            item.SubItems.Add(device.MacAddress);
            item.SubItems.Add("在线");
            item.ForeColor = SuccessColor;
            deviceList.Items.Add(item);
        }

        if (deviceList.Items.Count == 0)
        {
            deviceList.Items.Add(new ListViewItem("暂无在线设备") { ForeColor = Color.Gray });
        }

        // 最近命令
        var cmdGroupBox = new GroupBox
        {
            Text = "最近命令",
            Location = new Point((contentPanel.Width - 40) / 2 + 20, 140),
            Size = new Size((contentPanel.Width - 60) / 2, 400),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
        };
        contentPanel.Controls.Add(cmdGroupBox);

        var cmdList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        cmdList.Columns.Add("类型", 100);
        cmdList.Columns.Add("目标", 150);
        cmdList.Columns.Add("状态", 80);
        cmdList.Columns.Add("时间", 130);
        cmdGroupBox.Controls.Add(cmdList);

        foreach (var log in _api.CommandLogs.Take(10))
        {
            var item = new ListViewItem(log.CommandType);
            item.SubItems.Add(log.MacAddress);
            item.SubItems.Add(log.Status);
            item.SubItems.Add(log.CreatedAt);
            item.ForeColor = log.IsSuccess ? SuccessColor : log.IsFailed ? ErrorColor : WarningColor;
            cmdList.Items.Add(item);
        }

        if (cmdList.Items.Count == 0)
        {
            cmdList.Items.Add(new ListViewItem("暂无命令记录") { ForeColor = Color.Gray });
        }
    }

    private void CreateStatCard(Panel parent, int index, string title, string value, Color color)
    {
        int cardWidth = (parent.Width - 60) / 4;
        var card = new Panel
        {
            Location = new Point(index * (cardWidth + 20), 0),
            Size = new Size(cardWidth, 100),
            BackColor = CardColor
        };
        card.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(color);
            e.Graphics.FillRectangle(brush, 0, 0, 4, card.Height);
        };
        parent.Controls.Add(card);

        var lblTitle = new Label
        {
            Text = title,
            ForeColor = Color.Gray,
            Location = new Point(15, 15),
            Size = new Size(cardWidth - 30, 20),
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        card.Controls.Add(lblTitle);

        var lblValue = new Label
        {
            Text = value,
            ForeColor = color,
            Location = new Point(15, 45),
            Size = new Size(cardWidth - 30, 40),
            Font = new Font("Microsoft YaHei UI", 24F, FontStyle.Bold)
        };
        card.Controls.Add(lblValue);
    }

    private void ShowDevices()
    {
        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = CardColor,
            Padding = new Padding(10)
        };
        contentPanel.Controls.Add(toolbar);

        var btnRefresh = new Button
        {
            Text = "刷新",
            Size = new Size(80, 35),
            Location = new Point(10, 7),
            FlatStyle = FlatStyle.Flat,
            BackColor = PrimaryColor,
            ForeColor = Color.White
        };
        btnRefresh.FlatAppearance.BorderSize = 0;
        btnRefresh.Click += async (s, e) =>
        {
            await _api.FetchDevicesAsync();
            await _api.FetchDiscoveredDevicesAsync();
            SelectPage(1);
        };
        toolbar.Controls.Add(btnRefresh);

        var btnLockAll = new Button
        {
            Text = "全部锁屏",
            Size = new Size(100, 35),
            Location = new Point(100, 7),
            FlatStyle = FlatStyle.Flat,
            BackColor = ErrorColor,
            ForeColor = Color.White
        };
        btnLockAll.FlatAppearance.BorderSize = 0;
        btnLockAll.Click += async (s, e) =>
        {
            if (MessageBox.Show("确定要锁定所有终端吗？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                await _api.BroadcastLockScreenAsync();
                MessageBox.Show("锁屏命令已发送", "完成");
            }
        };
        toolbar.Controls.Add(btnLockAll);

        var listView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        listView.Columns.Add("MAC 地址", 160);
        listView.Columns.Add("IP 地址", 120);
        listView.Columns.Add("主机名", 150);
        listView.Columns.Add("系统", 150);
        listView.Columns.Add("状态", 80);
        listView.Columns.Add("最后同步", 150);
        contentPanel.Controls.Add(listView);

        foreach (var device in _api.Devices)
        {
            var item = new ListViewItem(device.MacAddress);
            item.SubItems.Add(device.LastIp);
            item.SubItems.Add(device.Hostname);
            item.SubItems.Add(device.OsVersion);
            item.SubItems.Add(device.IsOnline ? "在线" : "离线");
            item.SubItems.Add(device.LastSyncAt);
            item.ForeColor = device.IsOnline ? SuccessColor : Color.Gray;
            listView.Items.Add(item);
        }

        // 右键菜单
        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add("锁屏", null, async (s, e) =>
        {
            if (listView.SelectedItems.Count > 0)
            {
                var mac = listView.SelectedItems[0].Text;
                await _api.LockScreenAsync(mac);
                MessageBox.Show("锁屏命令已发送", "完成");
            }
        });
        contextMenu.Items.Add("发送命令...", null, (s, e) =>
        {
            if (listView.SelectedItems.Count > 0)
            {
                var mac = listView.SelectedItems[0].Text;
                ShowSendCommandDialog(mac);
            }
        });
        listView.ContextMenuStrip = contextMenu;
    }

    private void ShowSendCommandDialog(string macAddress)
    {
        var form = new Form
        {
            Text = $"发送命令到 {macAddress}",
            Size = new Size(400, 200),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };

        var lblType = new Label { Text = "命令类型:", Location = new Point(20, 20), Size = new Size(80, 25) };
        form.Controls.Add(lblType);

        var cmbType = new ComboBox
        {
            Location = new Point(110, 20),
            Size = new Size(250, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbType.Items.AddRange(new[] { "UPDATE_BLACKLIST", "KILL_PROCESS", "EXECUTE_CMD", "LOCK_SCREEN", "GET_STATUS" });
        cmbType.SelectedIndex = 0;
        form.Controls.Add(cmbType);

        var lblPayload = new Label { Text = "参数:", Location = new Point(20, 60), Size = new Size(80, 25) };
        form.Controls.Add(lblPayload);

        var txtPayload = new TextBox { Location = new Point(110, 60), Size = new Size(250, 25) };
        form.Controls.Add(txtPayload);

        var btnSend = new Button
        {
            Text = "发送",
            Location = new Point(200, 110),
            Size = new Size(80, 35),
            BackColor = PrimaryColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnSend.FlatAppearance.BorderSize = 0;
        btnSend.Click += async (s, e) =>
        {
            var success = await _api.SendCommandAsync(macAddress, cmbType.SelectedItem.ToString()!, txtPayload.Text);
            MessageBox.Show(success ? "命令已发送" : "发送失败", success ? "成功" : "失败");
            if (success) form.Close();
        };
        form.Controls.Add(btnSend);

        form.ShowDialog(this);
    }

    private void ShowBlacklist()
    {
        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = CardColor,
            Padding = new Padding(10)
        };
        contentPanel.Controls.Add(toolbar);

        var txtDomain = new TextBox
        {
            Location = new Point(10, 12),
            Size = new Size(250, 25),
            PlaceholderText = "输入域名关键词..."
        };
        toolbar.Controls.Add(txtDomain);

        var btnAdd = new Button
        {
            Text = "添加规则",
            Size = new Size(100, 30),
            Location = new Point(270, 10),
            FlatStyle = FlatStyle.Flat,
            BackColor = SuccessColor,
            ForeColor = Color.White
        };
        btnAdd.FlatAppearance.BorderSize = 0;
        btnAdd.Click += async (s, e) =>
        {
            if (!string.IsNullOrWhiteSpace(txtDomain.Text))
            {
                var success = await _api.AddBlacklistRuleAsync(txtDomain.Text);
                if (success)
                {
                    txtDomain.Clear();
                    await _api.FetchBlacklistAsync();
                    SelectPage(2);
                }
                else
                {
                    MessageBox.Show("添加失败", "错误");
                }
            }
        };
        toolbar.Controls.Add(btnAdd);

        var listView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        listView.Columns.Add("规则ID", 80);
        listView.Columns.Add("域名关键词", 250);
        listView.Columns.Add("范围", 100);
        listView.Columns.Add("状态", 80);
        listView.Columns.Add("创建时间", 150);
        contentPanel.Controls.Add(listView);

        foreach (var rule in _api.BlacklistRules)
        {
            var item = new ListViewItem(rule.RuleId.ToString());
            item.SubItems.Add(rule.DomainKeyword);
            item.SubItems.Add(rule.TargetScope);
            item.SubItems.Add(rule.IsActive ? "启用" : "禁用");
            item.ForeColor = rule.IsActive ? ErrorColor : Color.Gray;
            listView.Items.Add(item);
        }

        // 右键删除
        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add("删除规则", null, async (s, e) =>
        {
            if (listView.SelectedItems.Count > 0)
            {
                var ruleId = int.Parse(listView.SelectedItems[0].Text);
                if (MessageBox.Show("确定要删除这条规则吗？", "确认", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    await _api.DeleteBlacklistRuleAsync(ruleId);
                    await _api.FetchBlacklistAsync();
                    SelectPage(2);
                }
            }
        });
        listView.ContextMenuStrip = contextMenu;
    }

    private void ShowCommandLogs()
    {
        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = CardColor,
            Padding = new Padding(10)
        };
        contentPanel.Controls.Add(toolbar);

        var btnRefresh = new Button
        {
            Text = "刷新",
            Size = new Size(80, 35),
            Location = new Point(10, 7),
            FlatStyle = FlatStyle.Flat,
            BackColor = PrimaryColor,
            ForeColor = Color.White
        };
        btnRefresh.FlatAppearance.BorderSize = 0;
        btnRefresh.Click += async (s, e) =>
        {
            await _api.FetchCommandLogsAsync();
            SelectPage(3);
        };
        toolbar.Controls.Add(btnRefresh);

        var listView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        listView.Columns.Add("ID", 60);
        listView.Columns.Add("MAC 地址", 160);
        listView.Columns.Add("命令类型", 150);
        listView.Columns.Add("参数", 200);
        listView.Columns.Add("状态", 80);
        listView.Columns.Add("时间", 150);
        contentPanel.Controls.Add(listView);

        foreach (var log in _api.CommandLogs)
        {
            var item = new ListViewItem(log.LogId.ToString());
            item.SubItems.Add(log.MacAddress);
            item.SubItems.Add(log.CommandType);
            item.SubItems.Add(log.Payload);
            item.SubItems.Add(log.Status);
            item.SubItems.Add(log.CreatedAt);
            item.ForeColor = log.IsSuccess ? SuccessColor : log.IsFailed ? ErrorColor : WarningColor;
            listView.Items.Add(item);
        }
    }

    private void ShowNetworkDiscovery()
    {
        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = CardColor,
            Padding = new Padding(10)
        };
        contentPanel.Controls.Add(toolbar);

        var btnScan = new Button
        {
            Text = "扫描网络",
            Size = new Size(100, 35),
            Location = new Point(10, 7),
            FlatStyle = FlatStyle.Flat,
            BackColor = PrimaryColor,
            ForeColor = Color.White
        };
        btnScan.FlatAppearance.BorderSize = 0;
        btnScan.Click += async (s, e) =>
        {
            btnScan.Text = "扫描中...";
            btnScan.Enabled = false;
            await _api.FetchDiscoveredDevicesAsync();
            btnScan.Text = "扫描网络";
            btnScan.Enabled = true;
            SelectPage(4);
        };
        toolbar.Controls.Add(btnScan);

        var listView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        listView.Columns.Add("IP 地址", 130);
        listView.Columns.Add("MAC 地址", 160);
        listView.Columns.Add("主机名", 180);
        listView.Columns.Add("EduAgent 客户端", 120);
        listView.Columns.Add("发现时间", 150);
        contentPanel.Controls.Add(listView);

        foreach (var device in _api.DiscoveredDevices)
        {
            var item = new ListViewItem(device.IpAddress);
            item.SubItems.Add(device.MacAddress);
            item.SubItems.Add(device.Hostname);
            item.SubItems.Add(device.IsEduAgentClient ? "是" : "否");
            item.SubItems.Add(device.DiscoveredAt);
            item.ForeColor = device.IsEduAgentClient ? SuccessColor : Color.Black;
            listView.Items.Add(item);
        }
    }

    private void ShowAbout()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = BgColor,
            AutoScroll = true
        };
        contentPanel.Controls.Add(panel);

        int y = 20;

        // 标题
        var lblAppTitle = new Label
        {
            Text = "🎓 EduAgent 终端管控系统",
            Font = new Font("Microsoft YaHei UI", 20F, FontStyle.Bold),
            ForeColor = PrimaryColor,
            Location = new Point(30, y),
            Size = new Size(500, 45)
        };
        panel.Controls.Add(lblAppTitle);
        y += 60;

        var lblVersion = new Label
        {
            Text = "版本: 1.0.0",
            Font = new Font("Microsoft YaHei UI", 12F),
            ForeColor = Color.Gray,
            Location = new Point(30, y),
            Size = new Size(300, 25)
        };
        panel.Controls.Add(lblVersion);
        y += 40;

        // 作者信息
        var lblAuthorTitle = new Label
        {
            Text = "作者",
            Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 51, 51),
            Location = new Point(30, y),
            Size = new Size(200, 30)
        };
        panel.Controls.Add(lblAuthorTitle);
        y += 35;

        var lblAuthor = new Label
        {
            Text = "Kiseki",
            Font = new Font("Microsoft YaHei UI", 11F),
            ForeColor = Color.FromArgb(51, 51, 51),
            Location = new Point(50, y),
            Size = new Size(300, 25)
        };
        panel.Controls.Add(lblAuthor);
        y += 25;

        var lblGithub = new Label
        {
            Text = "GitHub: https://github.com/KisekiSamurai/EduAgent",
            Font = new Font("Microsoft YaHei UI", 10F),
            ForeColor = PrimaryColor,
            Location = new Point(50, y),
            Size = new Size(500, 25),
            Cursor = Cursors.Hand
        };
        lblGithub.Click += (s, e) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = "https://github.com/KisekiSamurai/EduAgent",
            UseShellExecute = true
        });
        panel.Controls.Add(lblGithub);
        y += 40;

        // 开源软件
        var lblOssTitle = new Label
        {
            Text = "开源软件许可",
            Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 51, 51),
            Location = new Point(30, y),
            Size = new Size(200, 30)
        };
        panel.Controls.Add(lblOssTitle);
        y += 40;

        var ossList = new ListView
        {
            Location = new Point(30, y),
            Size = new Size(panel.Width - 80, 300),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            View = View.Details,
            FullRowSelect = true,
            Font = new Font("Microsoft YaHei UI", 9F)
        };
        ossList.Columns.Add("库名称", 200);
        ossList.Columns.Add("版本", 100);
        ossList.Columns.Add("许可证", 150);
        ossList.Columns.Add("用途", 250);
        panel.Controls.Add(ossList);

        var ossData = new[]
        {
            new[] { ".NET Runtime", "8.0", "MIT", "运行时框架" },
            new[] { "Dapper", "2.1.35", "Apache-2.0", "ORM 数据库映射" },
            new[] { "Microsoft.Data.Sqlite", "8.0.11", "MIT", "嵌入式数据库" },
            new[] { "Swashbuckle", "6.8.1", "MIT", "Swagger API 文档" },
            new[] { "StackExchange.Redis", "2.8.16", "MIT", "Redis 客户端 (备用)" },
            new[] { "MySqlConnector", "2.4.0", "MIT", "MySQL 客户端 (备用)" },
            new[] { "Microsoft.Extensions.Hosting", "8.0.1", "MIT", "托管扩展框架" },
        };

        foreach (var row in ossData)
        {
            var item = new ListViewItem(row);
            ossList.Items.Add(item);
        }
        y += 320;

        // 版权
        var lblCopyright = new Label
        {
            Text = "Copyright © 2026 Kiseki. All rights reserved.",
            Font = new Font("Microsoft YaHei UI", 10F),
            ForeColor = Color.Gray,
            Location = new Point(30, y),
            Size = new Size(500, 25)
        };
        panel.Controls.Add(lblCopyright);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (selectedIndex == 0 && contentPanel.Controls.Count > 0)
        {
            SelectPage(0);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _api?.Dispose();
        refreshTimer?.Stop();
        base.OnFormClosing(e);
    }
}
