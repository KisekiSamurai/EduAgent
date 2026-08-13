using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

namespace EduAgent.Common.Utils;

public static class SecurityHelper
{
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool SetKernelObjectSecurity(
        IntPtr Handle,
        int securityInformation,
        [In] byte[] pSecurityDescriptor);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetKernelObjectSecurity(
        IntPtr Handle,
        int securityInformation,
        [Out] byte[] pSecurityDescriptor,
        uint nLength,
        out uint lpnLengthNeeded);

    private const int DACL_SECURITY_INFORMATION = 0x00000004;
    private const int PROCESS_TERMINATE = 0x0001;

    /// <summary>
    /// 保护进程不被终止 - 通过 DACL 篡改
    /// </summary>
    public static bool ProtectProcessFromKill()
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var handle = process.Handle;

            // 获取当前安全描述符
            uint needed;
            GetKernelObjectSecurity(handle, DACL_SECURITY_INFORMATION, null, 0, out needed);
            var buffer = new byte[needed];
            if (!GetKernelObjectSecurity(handle, DACL_SECURITY_INFORMATION, buffer, needed, out needed))
                return false;

            // 解析并修改 DACL
            var security = new RawSecurityDescriptor(buffer, 0);
            var dacl = security.DiscretionaryAcl;

            // 添加拒绝 Everyone 终止进程的 ACE
            var everyoneSid = new System.Security.Principal.SecurityIdentifier(
                System.Security.Principal.WellKnownSidType.WorldSid, null);

            var ace = new CommonAce(
                AceFlags.None,
                AceQualifier.AccessDenied,
                PROCESS_TERMINATE,
                everyoneSid,
                false,
                null);
            dacl.InsertAce(dacl.Count, ace);

            // 序列化并设置新的安全描述符
            var newDesc = new byte[security.BinaryLength];
            security.GetBinaryForm(newDesc, 0);

            return SetKernelObjectSecurity(handle, DACL_SECURITY_INFORMATION, newDesc);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 锁死注册表项 - 防止被修改
    /// </summary>
    public static bool LockRegistryKey(RegistryKey key)
    {
        try
        {
            var security = key.GetAccessControl();
            var everyoneSid = new System.Security.Principal.SecurityIdentifier(
                System.Security.Principal.WellKnownSidType.WorldSid, null);

            security.AddAccessRule(new RegistryAccessRule(
                everyoneSid,
                RegistryRights.WriteKey,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Deny));

            key.SetAccessControl(security);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 修改服务 ACL - 防止被停止或禁用
    /// </summary>
    public static bool LockServiceAcl(string serviceName)
    {
        try
        {
            // 使用 sc.exe 设置服务 ACL
            var psi = new ProcessStartInfo
            {
                FileName = "sc.exe",
                Arguments = $"sdset {serviceName} D:(A;;CCLCSWRPWPDTLOCRRC;;;SY)(A;;CCDCLCSWRPWPDTLOCRSDRCWDWO;;;BA)(A;;CCLCSWLOCRRC;;;IU)(A;;CCLCSWLOCRRC;;;SU)",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            process?.WaitForExit(5000);
            return process?.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
