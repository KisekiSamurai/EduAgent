// EduAgent 设备控制器
// 作者: Kiseki

using Microsoft.AspNetCore.Mvc;

namespace EduAgent.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DevicesController : ControllerBase
{
    private readonly DeviceRepository _repository;
    private readonly RedisService _redis;
    private readonly NetworkDiscovery _discovery;

    public DevicesController(DeviceRepository repository, RedisService redis, NetworkDiscovery discovery)
    {
        _repository = repository;
        _redis = redis;
        _discovery = discovery;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var devices = await _repository.GetAllDevicesAsync();
        return Ok(devices);
    }

    [HttpGet("online")]
    public async Task<IActionResult> GetOnline()
    {
        var devices = await _repository.GetOnlineDevicesAsync();
        return Ok(devices);
    }

    [HttpGet("discovered")]
    public IActionResult GetDiscovered()
    {
        var devices = _discovery.GetDiscoveredDevices();
        return Ok(devices);
    }

    [HttpGet("{macAddress}/status")]
    public async Task<IActionResult> GetStatus(string macAddress)
    {
        var status = await _redis.GetAgentStatusAsync(macAddress);
        if (status == null) return NotFound();
        return Ok(System.Text.Json.JsonSerializer.Deserialize<object>(status));
    }
}
