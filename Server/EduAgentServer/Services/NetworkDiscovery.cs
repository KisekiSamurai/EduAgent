// EduAgent 网络发现服务
// 作者: Kiseki
// 自动发现同一网段内的客户端

using System.Collections.Concurrent;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace EduAgent.Server;

public class DiscoveredDevice
{
    public string MacAddress { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string Hostname { get; set; } = string.Empty;
    public bool IsEduAgentClient { get; set; }
    public DateTime DiscoveredAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSeen { get; set; } = DateTime.UtcNow;
}

public class NetworkDiscovery : IDisposable
{
    private readonly ILogger<NetworkDiscovery> _logger;
    private readonly ConcurrentDictionary<string, DiscoveredDevice> _devices = new();
    private CancellationTokenSource? _cts;
    private Task? _discoveryTask;

    // EduAgent 客户端特征端口
    private const int EduAgentPort = 49999;

    public NetworkDiscovery(ILogger<NetworkDiscovery> logger)
    {
        _logger = logger;
    }

    public void StartDiscovery()
    {
        _cts = new CancellationTokenSource();
        _discoveryTask = Task.Run(() => DiscoveryLoop(_cts.Token));
        _logger.LogInformation("Network discovery started");
    }

    private async Task DiscoveryLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ScanNetworkAsync(ct);
                await Task.Delay(TimeSpan.FromMinutes(5), ct); // 每5分钟扫描一次
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Discovery error");
                await Task.Delay(TimeSpan.FromSeconds(30), ct);
            }
        }
    }

    private async Task ScanNetworkAsync(CancellationToken ct)
    {
        var localIP = GetLocalIPAddress();
        if (localIP == null) return;

        var subnet = GetSubnet(localIP);
        _logger.LogInformation("Scanning subnet: {Subnet}", subnet);

        var tasks = new List<Task>();
        var semaphore = new SemaphoreSlim(50); // 并发限制

        for (int i = 1; i < 255; i++)
        {
            var ip = $"{subnet}.{i}";
            tasks.Add(Task.Run(async () =>
            {
                await semaphore.WaitAsync(ct);
                try
                {
                    await ProbeDeviceAsync(ip, ct);
                }
                finally
                {
                    semaphore.Release();
                }
            }, ct));
        }

        await Task.WhenAll(tasks);
        _logger.LogInformation("Scan complete. Found {Count} devices", _devices.Count);
    }

    private async Task ProbeDeviceAsync(string ip, CancellationToken ct)
    {
        try
        {
            // Ping 检测
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(ip, 1000);
            if (reply.Status != IPStatus.Success) return;

            // 获取 MAC 地址
            var mac = await GetMacAddressAsync(ip);
            if (mac == null) return;

            // 检测是否为 EduAgent 客户端
            var isEduAgent = await CheckEduAgentPortAsync(ip);

            // 获取主机名
            var hostname = "";
            try
            {
                var entry = await Dns.GetHostEntryAsync(ip);
                hostname = entry.HostName;
            }
            catch { }

            var device = new DiscoveredDevice
            {
                MacAddress = mac,
                IpAddress = ip,
                Hostname = hostname,
                IsEduAgentClient = isEduAgent,
                LastSeen = DateTime.UtcNow
            };

            _devices.AddOrUpdate(mac, device, (key, existing) =>
            {
                device.DiscoveredAt = existing.DiscoveredAt;
                return device;
            });
        }
        catch { }
    }

    private async Task<bool> CheckEduAgentPortAsync(string ip)
    {
        try
        {
            using var client = new TcpClient();
            var result = client.BeginConnect(ip, EduAgentPort, null, null);
            var connected = result.AsyncWaitHandle.WaitOne(1000);
            client.EndConnect(result);
            return connected;
        }
        catch { return false; }
    }

    private async Task<string?> GetMacAddressAsync(string ip)
    {
        try
        {
            // 通过 ARP 表获取 MAC 地址
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "arp",
                Arguments = $"-a {ip}",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(psi);
            var output = await process!.StandardOutput.ReadToEndAsync();
            process.WaitForExit();

            var lines = output.Split('\n');
            foreach (var line in lines)
            {
                if (line.Contains(ip))
                {
                    var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var part in parts)
                    {
                        if (System.Text.RegularExpressions.Regex.IsMatch(part, @"^([0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}$"))
                        {
                            return part.ToUpper().Replace("-", ":");
                        }
                    }
                }
            }
        }
        catch { }
        return null;
    }

    private string? GetLocalIPAddress()
    {
        try
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.IP);
            socket.Connect("8.8.8.8", 80);
            var endPoint = socket.LocalEndPoint as IPEndPoint;
            return endPoint?.Address.ToString();
        }
        catch { return null; }
    }

    private string GetSubnet(string ip)
    {
        var parts = ip.Split('.');
        return $"{parts[0]}.{parts[1]}.{parts[2]}";
    }

    public List<DiscoveredDevice> GetDiscoveredDevices()
    {
        return _devices.Values.ToList();
    }

    public DiscoveredDevice? GetDevice(string macAddress)
    {
        _devices.TryGetValue(macAddress, out var device);
        return device;
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _discoveryTask?.Wait(3000);
        _cts?.Dispose();
    }
}
