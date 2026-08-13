using EduAgent.Common;
using EduAgent.Common.Utils;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace EduAgent.PacEngine;

public class ProxyHijackManager : IDisposable
{
    private readonly ILogger? _logger;
    private readonly PacGenerator _pacGenerator;
    private readonly PacServer _pacServer;

    public ProxyHijackManager(ILogger? logger = null)
    {
        _logger = logger;
        _pacGenerator = new PacGenerator();
        _pacServer = new PacServer(_pacGenerator, Constants.PacServicePort, logger);
    }

    public void Initialize()
    {
        _logger?.LogInformation("Initializing PAC proxy hijack...");

        // 1. 禁用 DoH
        DisableDoH();

        // 2. 启动 PAC 服务
        _pacServer.Start();

        // 3. 设置系统代理为 PAC
        SetSystemProxyToPac();

        // 4. 锁死注册表
        LockProxyRegistry();

        _logger?.LogInformation("PAC proxy hijack initialized successfully");
    }

    private void DisableDoH()
    {
        try
        {
            // Chrome DoH 策略
            using var chromeKey = Registry.LocalMachine.CreateSubKey(Constants.DoHChromePath);
            chromeKey?.SetValue("DnsOverHttpsMode", "off", RegistryValueKind.String);
            chromeKey?.SetValue("BuiltInDnsClientEnabled", 0, RegistryValueKind.DWord);

            // Edge DoH 策略
            using var edgeKey = Registry.LocalMachine.CreateSubKey(Constants.DoHEdgePath);
            edgeKey?.SetValue("DnsOverHttpsMode", "off", RegistryValueKind.String);
            edgeKey?.SetValue("BuiltInDnsClientEnabled", 0, RegistryValueKind.DWord);

            _logger?.LogInformation("DoH disabled for Chrome/Edge");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to disable DoH");
        }
    }

    private void SetSystemProxyToPac()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(Constants.InternetSettingsPath, true);
            if (key == null) return;

            // 设置 PAC URL
            key.SetValue("AutoConfigURL", $"http://127.0.0.1:{Constants.PacServicePort}/proxy.pac", RegistryValueKind.String);

            // 禁用静态代理
            key.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
            key.DeleteValue("ProxyServer", false);
            key.DeleteValue("ProxyOverride", false);

            // 通知系统代理设置已更改
            NativeMethods.InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0);
            NativeMethods.InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0);

            _logger?.LogInformation("System proxy set to PAC");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to set system proxy");
        }
    }

    private void LockProxyRegistry()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(Constants.InternetSettingsPath, true);
            if (key != null)
            {
                SecurityHelper.LockRegistryKey(key);
                _logger?.LogInformation("Proxy registry locked");
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to lock registry");
        }
    }

    public void UpdateBlacklist(List<string> domains, string redirectTarget = "PROXY 127.0.0.1:49999")
    {
        _pacGenerator.UpdateBlacklist(domains, redirectTarget);
        _logger?.LogInformation("Blacklist updated: {Count} domains", domains.Count);
    }

    public void AddBlockedDomain(string domain)
    {
        _pacGenerator.AddDomain(domain);
        _logger?.LogInformation("Domain added to blacklist: {Domain}", domain);
    }

    public void RemoveBlockedDomain(string domain)
    {
        _pacGenerator.RemoveDomain(domain);
        _logger?.LogInformation("Domain removed from blacklist: {Domain}", domain);
    }

    public List<string> GetBlockedDomains() => _pacGenerator.GetBlockedDomains();

    public void Restore()
    {
        try
        {
            _pacServer.Stop();

            using var key = Registry.CurrentUser.OpenSubKey(Constants.InternetSettingsPath, true);
            if (key != null)
            {
                key.DeleteValue("AutoConfigURL", false);
                key.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
            }

            NativeMethods.InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0);
            NativeMethods.InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0);

            _logger?.LogInformation("Proxy settings restored");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to restore proxy");
        }
    }

    public void Dispose()
    {
        _pacServer.Dispose();
    }
}

internal static class NativeMethods
{
    [System.Runtime.InteropServices.DllImport("wininet.dll")]
    internal static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);
}
