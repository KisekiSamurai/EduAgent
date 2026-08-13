using EduAgent.Shared.Models;
using EduAgent.Shared.Repositories;
using EduAgent.Shared.Services;
using Microsoft.AspNetCore.Mvc;

namespace ServerB.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DevicesController : ControllerBase
{
    private readonly DeviceRepository _repository;
    private readonly RedisService _redis;

    public DevicesController(DeviceRepository repository, RedisService redis)
    {
        _repository = repository;
        _redis = redis;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var devices = await _repository.GetAllDevicesAsync();
        return Ok(devices);
    }

    [HttpGet("{macAddress}")]
    public async Task<IActionResult> Get(string macAddress)
    {
        var device = await _repository.GetDeviceAsync(macAddress);
        if (device == null) return NotFound();
        return Ok(device);
    }

    [HttpGet("online")]
    public async Task<IActionResult> GetOnline()
    {
        var devices = await _repository.GetOnlineDevicesAsync();
        return Ok(devices);
    }

    [HttpGet("{macAddress}/status")]
    public async Task<IActionResult> GetStatus(string macAddress)
    {
        var status = await _redis.GetAgentStatusAsync(macAddress);
        if (status == null) return NotFound(new { Message = "Agent offline" });
        return Ok(System.Text.Json.JsonSerializer.Deserialize<object>(status));
    }

    [HttpPut("{macAddress}")]
    public async Task<IActionResult> Update(string macAddress, [FromBody] Device device)
    {
        device.MacAddress = macAddress;
        device.LastSyncAt = DateTime.UtcNow;
        await _repository.UpsertDeviceAsync(device);
        return Ok(device);
    }
}
