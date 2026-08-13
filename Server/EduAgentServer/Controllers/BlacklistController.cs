// EduAgent 黑名单控制器
// 作者: Kiseki

using Microsoft.AspNetCore.Mvc;

namespace EduAgent.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BlacklistController : ControllerBase
{
    private readonly DeviceRepository _repository;
    private readonly RedisService _redis;

    public BlacklistController(DeviceRepository repository, RedisService redis)
    {
        _repository = repository;
        _redis = redis;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var rules = await _repository.GetAllBlacklistRulesAsync();
        return Ok(rules);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BlacklistRule rule)
    {
        await _repository.AddBlacklistRuleAsync(rule);
        var activeRules = await _repository.GetActiveBlacklistRulesAsync();
        await _redis.PublishCommandAsync(new
        {
            Type = "UPDATE_BLACKLIST",
            TargetMac = "ALL",
            Payload = new { Domains = activeRules.Select(r => r.DomainKeyword).ToList() }
        });
        return CreatedAtAction(nameof(GetAll), rule);
    }

    [HttpDelete("{ruleId}")]
    public async Task<IActionResult> Delete(int ruleId)
    {
        await _repository.DeleteBlacklistRuleAsync(ruleId);
        var activeRules = await _repository.GetActiveBlacklistRulesAsync();
        await _redis.PublishCommandAsync(new
        {
            Type = "UPDATE_BLACKLIST",
            TargetMac = "ALL",
            Payload = new { Domains = activeRules.Select(r => r.DomainKeyword).ToList() }
        });
        return NoContent();
    }
}
