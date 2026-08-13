// EduAgent 管理面板 - Windows 原生
// 作者: Kiseki

using System;
using System.Windows.Forms;

namespace EduAgent.ManagementPanel;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.Run(new MainForm());
    }
}
