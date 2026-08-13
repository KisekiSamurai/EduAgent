// EduAgent 客户端 UI
// 作者: Kiseki
// 功能: 显示服务状态、脱控申请、关于界面

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.ServiceProcess;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace EduAgent.ClientUI
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    // 密码管理器
    public static class PasswordManager
    {
        private const string RegistryPath = @"SOFTWARE\EduAgent";
        private const string PasswordKey = "EscapePassword";
        private const string DefaultPassword = "EduAgent2024";

        public static bool IsPasswordSet()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(RegistryPath);
                return key?.GetValue(PasswordKey) != null;
            }
            catch { return false; }
        }

        public static void SetPassword(string password)
        {
            try
            {
                using var key = Registry.LocalMachine.CreateSubKey(RegistryPath);
                var hashed = HashPassword(password);
                key?.SetValue(PasswordKey, hashed);
            }
            catch { }
        }

        public static bool VerifyPassword(string password)
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(RegistryPath);
                var stored = key?.GetValue(PasswordKey)?.ToString();

                // 如果没有设置密码，使用默认密码
                if (string.IsNullOrEmpty(stored))
                {
                    return password == DefaultPassword;
                }

                return HashPassword(password) == stored;
            }
            catch { return false; }
        }

        public static void SetPasswordFromServer(string hashedPassword)
        {
            try
            {
                using var key = Registry.LocalMachine.CreateSubKey(RegistryPath);
                key?.SetValue(PasswordKey, hashedPassword);
            }
            catch { }
        }

        private static string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password + "EduAgentSalt2024"));
            return Convert.ToBase64String(bytes);
        }
    }

    public class MainForm : Form
    {
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private System.Windows.Forms.Timer refreshTimer;
        private (Label nameLabel, Label statusLabel) lblModuleA;
        private (Label nameLabel, Label statusLabel) lblModuleB;
        private (Label nameLabel, Label statusLabel) lblPacEngine;
        private (Label nameLabel, Label statusLabel) lblServerConnection;
        private Label lblMacAddress;
        private Label lblIpAddress;
        private Button btnRequestUnlock;
        private Button btnEmergencyUnlock;
        private Button btnAbout;
        private Panel statusPanel;
        private Panel infoPanel;

        public MainForm()
        {
            InitializeComponent();
            SetupTrayIcon();
            StartRefreshTimer();
            RefreshStatus();

            // 首次运行检查
            if (!PasswordManager.IsPasswordSet())
            {
                ShowFirstRunDialog();
            }
        }

        private void InitializeComponent()
        {
            // 窗体设置
            this.Text = "EduAgent 终端状态";
            this.Size = new Size(420, 580);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(240, 242, 245);
            this.Font = new Font("Microsoft YaHei UI", 9F);

            // 标题
            var titleLabel = new Label
            {
                Text = "🎓 EduAgent 终端状态",
                Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 21, 41),
                Location = new Point(20, 15),
                Size = new Size(380, 35),
                TextAlign = ContentAlignment.MiddleLeft
            };
            this.Controls.Add(titleLabel);

            // 服务状态面板
            statusPanel = new Panel
            {
                Location = new Point(20, 60),
                Size = new Size(370, 180),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None
            };
            this.Controls.Add(statusPanel);

            statusPanel.Paint += (s, e) => {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var path = GetRoundRect(0, 0, statusPanel.Width - 1, statusPanel.Height - 1, 10))
                using (var pen = new Pen(Color.FromArgb(220, 220, 220)))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            };

            var statusTitle = new Label
            {
                Text = "服务状态",
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 51, 51),
                Location = new Point(15, 10),
                Size = new Size(340, 30)
            };
            statusPanel.Controls.Add(statusTitle);

            lblModuleA = CreateStatusRow("ModuleA (通信守护进程)", 45);
            statusPanel.Controls.Add(lblModuleA.Item1);
            statusPanel.Controls.Add(lblModuleA.Item2);

            lblModuleB = CreateStatusRow("ModuleB (执行引擎)", 80);
            statusPanel.Controls.Add(lblModuleB.Item1);
            statusPanel.Controls.Add(lblModuleB.Item2);

            lblPacEngine = CreateStatusRow("PAC Engine (代理劫持)", 115);
            statusPanel.Controls.Add(lblPacEngine.Item1);
            statusPanel.Controls.Add(lblPacEngine.Item2);

            lblServerConnection = CreateStatusRow("服务器连接", 150);
            statusPanel.Controls.Add(lblServerConnection.Item1);
            statusPanel.Controls.Add(lblServerConnection.Item2);

            // 信息面板
            infoPanel = new Panel
            {
                Location = new Point(20, 255),
                Size = new Size(370, 100),
                BackColor = Color.White,
                BorderStyle = BorderStyle.None
            };
            this.Controls.Add(infoPanel);

            infoPanel.Paint += (s, e) => {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var path = GetRoundRect(0, 0, infoPanel.Width - 1, infoPanel.Height - 1, 10))
                using (var pen = new Pen(Color.FromArgb(220, 220, 220)))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            };

            var infoTitle = new Label
            {
                Text = "终端信息",
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 51, 51),
                Location = new Point(15, 10),
                Size = new Size(340, 25)
            };
            infoPanel.Controls.Add(infoTitle);

            lblMacAddress = new Label
            {
                Text = "MAC: 获取中...",
                Font = new Font("Consolas", 9F),
                ForeColor = Color.FromArgb(102, 102, 102),
                Location = new Point(15, 40),
                Size = new Size(340, 25)
            };
            infoPanel.Controls.Add(lblMacAddress);

            lblIpAddress = new Label
            {
                Text = "IP: 获取中...",
                Font = new Font("Consolas", 9F),
                ForeColor = Color.FromArgb(102, 102, 102),
                Location = new Point(15, 65),
                Size = new Size(340, 25)
            };
            infoPanel.Controls.Add(lblIpAddress);

            // 脱控申请按钮
            btnRequestUnlock = new Button
            {
                Text = "📋 申请临时解锁 (需审批)",
                Location = new Point(20, 370),
                Size = new Size(370, 45),
                BackColor = Color.FromArgb(24, 144, 255),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnRequestUnlock.FlatAppearance.BorderSize = 0;
            btnRequestUnlock.Click += BtnRequestUnlock_Click;
            this.Controls.Add(btnRequestUnlock);

            // 紧急脱控按钮
            btnEmergencyUnlock = new Button
            {
                Text = "⚠️ 紧急脱控 (需要密码)",
                Location = new Point(20, 425),
                Size = new Size(370, 45),
                BackColor = Color.FromArgb(255, 77, 79),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnEmergencyUnlock.FlatAppearance.BorderSize = 0;
            btnEmergencyUnlock.Click += BtnEmergencyUnlock_Click;
            this.Controls.Add(btnEmergencyUnlock);

            // 关于按钮
            btnAbout = new Button
            {
                Text = "ℹ️ 关于",
                Location = new Point(20, 480),
                Size = new Size(370, 35),
                BackColor = Color.FromArgb(102, 102, 102),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 9F),
                Cursor = Cursors.Hand
            };
            btnAbout.FlatAppearance.BorderSize = 0;
            btnAbout.Click += BtnAbout_Click;
            this.Controls.Add(btnAbout);

            // 底部信息
            var footerLabel = new Label
            {
                Text = "作者: Kiseki | v1.0.0",
                ForeColor = Color.FromArgb(153, 153, 153),
                Location = new Point(20, 520),
                Size = new Size(370, 20),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(footerLabel);
        }

        private (Label, Label) CreateStatusRow(string name, int y)
        {
            var nameLabel = new Label
            {
                Text = name,
                Font = new Font("Microsoft YaHei UI", 9.5F),
                ForeColor = Color.FromArgb(51, 51, 51),
                Location = new Point(15, y),
                Size = new Size(250, 25)
            };

            var statusLabel = new Label
            {
                Text = "检测中...",
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(153, 153, 153),
                Location = new Point(270, y),
                Size = new Size(90, 25),
                TextAlign = ContentAlignment.MiddleRight
            };

            return (nameLabel, statusLabel);
        }

        private void SetupTrayIcon()
        {
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("显示主窗口", null, (s, e) => { this.Show(); this.WindowState = FormWindowState.Normal; });
            trayMenu.Items.Add("-");
            trayMenu.Items.Add("刷新状态", null, (s, e) => RefreshStatus());
            trayMenu.Items.Add("-");
            trayMenu.Items.Add("关于", null, (s, e) => ShowAboutDialog());
            trayMenu.Items.Add("-");
            trayMenu.Items.Add("退出", null, (s, e) => { trayIcon.Visible = false; Application.Exit(); });

            trayIcon = new NotifyIcon
            {
                Text = "EduAgent 终端状态",
                Icon = SystemIcons.Application,
                ContextMenuStrip = trayMenu,
                Visible = true
            };

            trayIcon.DoubleClick += (s, e) => { this.Show(); this.WindowState = FormWindowState.Normal; };
        }

        private void StartRefreshTimer()
        {
            refreshTimer = new System.Windows.Forms.Timer();
            refreshTimer.Interval = 5000;
            refreshTimer.Tick += (s, e) => RefreshStatus();
            refreshTimer.Start();
        }

        private void RefreshStatus()
        {
            try
            {
                bool moduleARunning = IsServiceRunning("EduAgentService");
                UpdateStatus(lblModuleA.Item2, moduleARunning);

                bool moduleBRunning = IsProcessRunning("ModuleB");
                UpdateStatus(lblModuleB.Item2, moduleBRunning);

                bool pacRunning = IsPortListening(49999);
                UpdateStatus(lblPacEngine.Item2, pacRunning);

                bool serverConnected = CheckServerConnection();
                UpdateStatus(lblServerConnection.Item2, serverConnected);

                lblMacAddress.Text = $"MAC: {GetMacAddress()}";
                lblIpAddress.Text = $"IP: {GetLocalIP()}";

                bool allGood = moduleARunning && moduleBRunning;
                trayIcon.Icon = allGood ? SystemIcons.Application : SystemIcons.Warning;
                trayIcon.Text = allGood ? "EduAgent - 正常运行" : "EduAgent - 异常";
            }
            catch { }
        }

        private void UpdateStatus(Label label, bool isRunning)
        {
            if (label.InvokeRequired)
            {
                label.Invoke(new Action(() => UpdateStatus(label, isRunning)));
                return;
            }

            if (isRunning)
            {
                label.Text = "● 运行中";
                label.ForeColor = Color.FromArgb(82, 196, 26);
            }
            else
            {
                label.Text = "○ 已停止";
                label.ForeColor = Color.FromArgb(255, 77, 79);
            }
        }

        private bool IsServiceRunning(string serviceName)
        {
            try
            {
                using var sc = new ServiceController(serviceName);
                return sc.Status == ServiceControllerStatus.Running;
            }
            catch { return false; }
        }

        private bool IsProcessRunning(string processName)
        {
            return Process.GetProcessesByName(processName).Length > 0;
        }

        private bool IsPortListening(int port)
        {
            try
            {
                using var client = new System.Net.Sockets.TcpClient();
                var result = client.BeginConnect("127.0.0.1", port, null, null);
                bool success = result.AsyncWaitHandle.WaitOne(1000);
                client.EndConnect(result);
                return success;
            }
            catch { return false; }
        }

        private bool CheckServerConnection()
        {
            try
            {
                using var client = new System.Net.WebClient();
                using var stream = client.OpenRead("http://localhost:5001/health");
                return true;
            }
            catch { return false; }
        }

        private string GetMacAddress()
        {
            try
            {
                var nic = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
                foreach (var n in nic)
                {
                    if (n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up &&
                        n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback)
                    {
                        return n.GetPhysicalAddress().ToString();
                    }
                }
            }
            catch { }
            return "UNKNOWN";
        }

        private string GetLocalIP()
        {
            try
            {
                using var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Dgram, System.Net.Sockets.ProtocolType.IP);
                socket.Connect("8.8.8.8", 80);
                var endPoint = socket.LocalEndPoint as System.Net.IPEndPoint;
                return endPoint?.Address.ToString() ?? "127.0.0.1";
            }
            catch { return "127.0.0.1"; }
        }

        private void ShowFirstRunDialog()
        {
            var form = new Form
            {
                Text = "首次运行 - 设置紧急脱控密码",
                Size = new Size(400, 250),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White
            };

            var lblInfo = new Label
            {
                Text = "请设置紧急脱控密码：\n\n此密码用于紧急情况下停止 EduAgent 服务。\n请妥善保管，忘记密码请联系管理员。",
                Location = new Point(20, 20),
                Size = new Size(350, 80),
                Font = new Font("Microsoft YaHei UI", 9.5F)
            };
            form.Controls.Add(lblInfo);

            var lblPassword = new Label
            {
                Text = "密码：",
                Location = new Point(20, 110),
                Size = new Size(60, 25),
                TextAlign = ContentAlignment.MiddleRight
            };
            form.Controls.Add(lblPassword);

            var txtPassword = new TextBox
            {
                Location = new Point(90, 110),
                Size = new Size(280, 25),
                PasswordChar = '●',
                Font = new Font("Microsoft YaHei UI", 10F)
            };
            form.Controls.Add(txtPassword);

            var lblConfirm = new Label
            {
                Text = "确认：",
                Location = new Point(20, 145),
                Size = new Size(60, 25),
                TextAlign = ContentAlignment.MiddleRight
            };
            form.Controls.Add(lblConfirm);

            var txtConfirm = new TextBox
            {
                Location = new Point(90, 145),
                Size = new Size(280, 25),
                PasswordChar = '●',
                Font = new Font("Microsoft YaHei UI", 10F)
            };
            form.Controls.Add(txtConfirm);

            var btnOK = new Button
            {
                Text = "确定",
                Location = new Point(200, 185),
                Size = new Size(80, 30),
                BackColor = Color.FromArgb(24, 144, 255),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOK.FlatAppearance.BorderSize = 0;
            btnOK.Click += (s, e) =>
            {
                if (txtPassword.Text.Length < 6)
                {
                    MessageBox.Show("密码长度不能少于6位", "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (txtPassword.Text != txtConfirm.Text)
                {
                    MessageBox.Show("两次输入的密码不一致", "错误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                PasswordManager.SetPassword(txtPassword.Text);
                MessageBox.Show("密码设置成功！\n请牢记此密码，忘记密码将无法执行紧急脱控。", "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                form.Close();
            };
            form.Controls.Add(btnOK);

            var btnCancel = new Button
            {
                Text = "跳过",
                Location = new Point(290, 185),
                Size = new Size(80, 30),
                FlatStyle = FlatStyle.Flat
            };
            btnCancel.Click += (s, e) =>
            {
                MessageBox.Show("已使用默认密码，请尽快修改。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                form.Close();
            };
            form.Controls.Add(btnCancel);

            form.ShowDialog(this);
        }

        private void BtnRequestUnlock_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "将通过钉钉 OA 发送临时解锁申请。\n\n审批通过后，本机将在 10 分钟内解除网络限制。\n\n是否继续？",
                "申请临时解锁",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                try
                {
                    string mac = GetMacAddress();
                    string ip = GetLocalIP();

                    using var client = new System.Net.WebClient();
                    client.Headers.Add("Content-Type", "application/json");

                    var json = $"{{\"macAddress\":\"{mac}\",\"ipAddress\":\"{ip}\",\"reason\":\"用户申请临时解锁\"}}";
                    var response = client.UploadString("http://localhost:5001/api/dingtalk/request-unlock", json);

                    MessageBox.Show(
                        "解锁申请已提交！\n\n请在钉钉 OA 中查看审批进度。\n审批通过后将自动生效。",
                        "申请已提交",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"申请提交失败: {ex.Message}\n\n请联系管理员。",
                        "提交失败",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void BtnEmergencyUnlock_Click(object sender, EventArgs e)
        {
            // 弹出密码验证对话框
            var password = ShowPasswordDialog("紧急脱控");
            if (password == null) return; // 用户取消

            if (!PasswordManager.VerifyPassword(password))
            {
                MessageBox.Show("密码错误！", "验证失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var result = MessageBox.Show(
                "⚠️ 紧急脱控将立即停止 EduAgent 服务。\n\n此操作会被记录并通知管理员。\n\n是否继续？",
                "确认紧急脱控",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    // 记录脱控事件
                    LogEmergencyEscape();

                    // 停止服务
                    ExecuteCommand("sc stop EduAgentService");
                    Thread.Sleep(1000);

                    // 删除服务
                    ExecuteCommand("sc delete EduAgentService");

                    // 清除代理设置
                    ExecuteCommand(@"reg delete ""HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings"" /v AutoConfigURL /f");
                    ExecuteCommand(@"reg delete ""HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings"" /v ProxyEnable /f");

                    NativeMethods.InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0);
                    NativeMethods.InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0);

                    MessageBox.Show(
                        "紧急脱控完成！\n\nEduAgent 服务已停止，代理设置已清除。\n请重启电脑以完全生效。",
                        "脱控完成",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    trayIcon.Visible = false;
                    Application.Exit();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"脱控失败: {ex.Message}\n\n请联系管理员。",
                        "脱控失败",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private string? ShowPasswordDialog(string title)
        {
            var form = new Form
            {
                Text = $"{title} - 密码验证",
                Size = new Size(350, 180),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White
            };

            var lblInfo = new Label
            {
                Text = "请输入紧急脱控密码：",
                Location = new Point(20, 20),
                Size = new Size(300, 25),
                Font = new Font("Microsoft YaHei UI", 10F)
            };
            form.Controls.Add(lblInfo);

            var txtPassword = new TextBox
            {
                Location = new Point(20, 50),
                Size = new Size(300, 25),
                PasswordChar = '●',
                Font = new Font("Microsoft YaHei UI", 10F)
            };
            form.Controls.Add(txtPassword);

            var btnOK = new Button
            {
                Text = "确定",
                Location = new Point(150, 100),
                Size = new Size(80, 30),
                BackColor = Color.FromArgb(24, 144, 255),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnOK.FlatAppearance.BorderSize = 0;
            btnOK.Click += (s, e) => { form.Tag = txtPassword.Text; form.Close(); };
            form.Controls.Add(btnOK);

            var btnCancel = new Button
            {
                Text = "取消",
                Location = new Point(240, 100),
                Size = new Size(80, 30),
                FlatStyle = FlatStyle.Flat
            };
            btnCancel.Click += (s, e) => { form.Close(); };
            form.Controls.Add(btnCancel);

            form.ShowDialog(this);
            return form.Tag?.ToString();
        }

        private void LogEmergencyEscape()
        {
            try
            {
                using var client = new System.Net.WebClient();
                client.Headers.Add("Content-Type", "application/json");

                var json = $"{{\"macAddress\":\"{GetMacAddress()}\",\"ipAddress\":\"{GetLocalIP()}\"}}";
                client.UploadString("http://localhost:5001/api/emergency/log", json);
            }
            catch { }
        }

        private void BtnAbout_Click(object sender, EventArgs e)
        {
            ShowAboutDialog();
        }

        private void ShowAboutDialog()
        {
            var form = new Form
            {
                Text = "关于 EduAgent",
                Size = new Size(500, 600),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White
            };

            // Logo 和标题
            var lblLogo = new Label
            {
                Text = "🎓",
                Font = new Font("Segoe UI Emoji", 48F),
                Location = new Point(200, 20),
                Size = new Size(100, 80),
                TextAlign = ContentAlignment.MiddleCenter
            };
            form.Controls.Add(lblLogo);

            var lblTitle = new Label
            {
                Text = "EduAgent 终端管控系统",
                Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 21, 41),
                Location = new Point(20, 100),
                Size = new Size(450, 35),
                TextAlign = ContentAlignment.MiddleCenter
            };
            form.Controls.Add(lblTitle);

            var lblVersion = new Label
            {
                Text = "版本 1.0.0",
                Font = new Font("Microsoft YaHei UI", 10F),
                ForeColor = Color.FromArgb(102, 102, 102),
                Location = new Point(20, 135),
                Size = new Size(450, 25),
                TextAlign = ContentAlignment.MiddleCenter
            };
            form.Controls.Add(lblVersion);

            // 分隔线
            var separator1 = new Label
            {
                BorderStyle = BorderStyle.Fixed3D,
                Location = new Point(20, 170),
                Size = new Size(450, 2)
            };
            form.Controls.Add(separator1);

            // 作者信息
            var lblAuthorTitle = new Label
            {
                Text = "作者",
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 51, 51),
                Location = new Point(20, 185),
                Size = new Size(450, 25)
            };
            form.Controls.Add(lblAuthorTitle);

            var lblAuthor = new Label
            {
                Text = "Kiseki",
                Font = new Font("Microsoft YaHei UI", 10F),
                ForeColor = Color.FromArgb(102, 102, 102),
                Location = new Point(40, 210),
                Size = new Size(430, 25)
            };
            form.Controls.Add(lblAuthor);

            // 项目说明
            var lblDescTitle = new Label
            {
                Text = "项目说明",
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 51, 51),
                Location = new Point(20, 245),
                Size = new Size(450, 25)
            };
            form.Controls.Add(lblDescTitle);

            var lblDesc = new Label
            {
                Text = "EduAgent 是一套专为教学机房和企业内网设计的终端管控系统。\n采用 Ring 3 极限提权 + PAC 代理劫持架构，实现零网络冲突、零误杀的终端管理。",
                Font = new Font("Microsoft YaHei UI", 9.5F),
                ForeColor = Color.FromArgb(102, 102, 102),
                Location = new Point(40, 270),
                Size = new Size(430, 50)
            };
            form.Controls.Add(lblDesc);

            // 分隔线
            var separator2 = new Label
            {
                BorderStyle = BorderStyle.Fixed3D,
                Location = new Point(20, 330),
                Size = new Size(450, 2)
            };
            form.Controls.Add(separator2);

            // 开源软件列表
            var lblOssTitle = new Label
            {
                Text = "使用的开源软件",
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 51, 51),
                Location = new Point(20, 345),
                Size = new Size(450, 25)
            };
            form.Controls.Add(lblOssTitle);

            var ossList = new[]
            {
                new { Name = ".NET 8.0", License = "MIT", Url = "https://github.com/dotnet/runtime" },
                new { Name = "ASP.NET Core", License = "MIT", Url = "https://github.com/dotnet/aspnetcore" },
                new { Name = "StackExchange.Redis", License = "MIT", Url = "https://github.com/StackExchange/StackExchange.Redis" },
                new { Name = "Dapper", License = "Apache-2.0", Url = "https://github.com/DapperLib/Dapper" },
                new { Name = "MySqlConnector", License = "MIT", Url = "https://github.com/mysql-net/MySqlConnector" },
                new { Name = "System.Text.Json", License = "MIT", Url = "https://github.com/dotnet/runtime" },
                new { Name = "Newtonsoft.Json", License = "MIT", Url = "https://github.com/JamesNK/Newtonsoft.Json" },
                new { Name = "Serilog", License = "Apache-2.0", Url = "https://github.com/serilog/serilog" },
                new { Name = "Swashbuckle", License = "MIT", Url = "https://github.com/domaindrivendev/Swashbuckle" },
            };

            var listView = new ListView
            {
                Location = new Point(20, 375),
                Size = new Size(450, 150),
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                Font = new Font("Microsoft YaHei UI", 9F)
            };
            listView.Columns.Add("软件名称", 180);
            listView.Columns.Add("许可证", 100);
            listView.Columns.Add("项目地址", 170);

            foreach (var oss in ossList)
            {
                var item = new ListViewItem(oss.Name);
                item.SubItems.Add(oss.License);
                item.SubItems.Add(oss.Url);
                listView.Items.Add(item);
            }
            form.Controls.Add(listView);

            // 版权信息
            var lblCopyright = new Label
            {
                Text = $"© 2026 Kiseki. All rights reserved.\n构建时间: {File.GetLastWriteTime(System.Reflection.Assembly.GetExecutingAssembly().Location):yyyy-MM-dd HH:mm:ss}",
                Font = new Font("Microsoft YaHei UI", 8.5F),
                ForeColor = Color.FromArgb(153, 153, 153),
                Location = new Point(20, 535),
                Size = new Size(450, 35),
                TextAlign = ContentAlignment.MiddleCenter
            };
            form.Controls.Add(lblCopyright);

            form.ShowDialog(this);
        }

        private void ExecuteCommand(string command)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c {command}",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                Verb = "runas"
            };

            using var process = Process.Start(psi);
            process?.WaitForExit(5000);
        }

        private System.Drawing.Drawing2D.GraphicsPath GetRoundRect(int x, int y, int w, int h, int r)
        {
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(x, y, r * 2, r * 2, 180, 90);
            path.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
            path.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
            path.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                trayIcon.ShowBalloonTip(1000, "EduAgent", "程序已最小化到系统托盘", ToolTipIcon.Info);
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                trayIcon?.Dispose();
                refreshTimer?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("wininet.dll")]
        internal static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);
    }
}
