using System.Diagnostics;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace EduAgent.Common.Utils;

public static class SystemInfo
{
    public static string GetMacAddress()
    {
        try
        {
            var nic = NetworkInterface.GetAllNetworkInterfaces()
                .FirstOrDefault(n => n.OperationalStatus == OperationalStatus.Up &&
                                    n.NetworkInterfaceType != NetworkInterfaceType.Loopback);
            return nic?.GetPhysicalAddress().ToString() ?? "UNKNOWN";
        }
        catch
        {
            return "UNKNOWN";
        }
    }

    public static string GetIpAddress()
    {
        try
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.IP);
            socket.Connect("8.8.8.8", 80);
            var endPoint = socket.LocalEndPoint as IPEndPoint;
            return endPoint?.Address.ToString() ?? "127.0.0.1";
        }
        catch
        {
            return "127.0.0.1";
        }
    }

    public static string GetHostname() => Environment.MachineName;

    public static string GetOsVersion()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Caption FROM Win32_OperatingSystem");
            foreach (var obj in searcher.Get())
            {
                return obj["Caption"]?.ToString() ?? Environment.OSVersion.ToString();
            }
        }
        catch { }
        return Environment.OSVersion.ToString();
    }

    public static long GetMemoryUsageMb()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem");
            foreach (var obj in searcher.Get())
            {
                var total = Convert.ToInt64(obj["TotalVisibleMemorySize"]) / 1024;
                var free = Convert.ToInt64(obj["FreePhysicalMemory"]) / 1024;
                return total - free;
            }
        }
        catch { }
        return 0;
    }

    public static double GetCpuUsage()
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var startTime = process.TotalProcessorTime;
            var startCpu = process.UserProcessorTime;
            Thread.Sleep(500);
            var endTime = process.TotalProcessorTime;
            var endCpu = process.UserProcessorTime;
            var cpuUsedMs = (endCpu - startCpu).TotalMilliseconds;
            var totalMs = (endTime - startTime).TotalMilliseconds;
            if (totalMs > 0)
                return Math.Round((cpuUsedMs / totalMs) * 100 / Environment.ProcessorCount, 2);
        }
        catch { }
        return 0;
    }

    public static List<string> GetRunningProcesses()
    {
        try
        {
            return Process.GetProcesses()
                .Select(p => p.ProcessName)
                .Distinct()
                .OrderBy(n => n)
                .ToList();
        }
        catch
        {
            return new List<string>();
        }
    }
}
