using EduAgent.Shared.Models;
using EduAgent.Shared.Repositories;
using EduAgent.Shared.Services;
using Microsoft.AspNetCore.Mvc;

namespace ServerB.Controllers;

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

    [HttpGet("active")]
    public async Task<IActionResult> GetActive([FromQuery] string scope = "GLOBAL")
    {
        var rules = await _repository.GetActiveBlacklistRulesAsync(scope);
        return Ok(rules);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BlacklistRule rule)
    {
        rule.CreatedAt = DateTime.UtcNow;
        await _repository.AddBlacklistRuleAsync(rule);

        // 广播更新到所有终端
        var activeRules = await _repository.GetActiveBlacklistRulesAsync();
        await _redis.PublishCommandAsync(new AgentCommandMessage
        {
            Type = "UPDATE_BLACKLIST",
            TargetMac = "ALL",
            Payload = new BlacklistPayload
            {
                Domains = activeRules.Select(r => r.DomainKeyword).ToList(),
                RedirectUrl = "http://127.0.0.1:49999/blocked"
            }
        });

        return CreatedAtAction(nameof(GetAll), rule);
    }

    [HttpPut("{ruleId}")]
    public async Task<IActionResult> Update(int ruleId, [FromBody] BlacklistRule rule)
    {
        rule.RuleId = ruleId;
        rule.UpdatedAt = DateTime.UtcNow;
        await _repository.UpdateBlacklistRuleAsync(rule);

        // 广播更新
        var activeRules = await _repository.GetActiveBlacklistRulesAsync();
        await _redis.PublishCommandAsync(new AgentCommandMessage
        {
            Type = "UPDATE_BLACKLIST",
            TargetMac = "ALL",
            Payload = new BlacklistPayload
            {
                Domains = activeRules.Select(r => r.DomainKeyword).ToList(),
                RedirectUrl = "http://127.0.0.1:49999/blocked"
            }
        });

        return Ok(rule);
    }

    [HttpDelete("{ruleId}")]
    public async Task<IActionResult> Delete(int ruleId)
    {
        await _repository.DeleteBlacklistRuleAsync(ruleId);

        // 广播更新
        var activeRules = await _repository.GetActiveBlacklistRulesAsync();
        await _redis.PublishCommandAsync(new AgentCommandMessage
        {
            Type = "UPDATE_BLACKLIST",
            TargetMac = "ALL",
            Payload = new BlacklistPayload
            {
                Domains = activeRules.Select(r => r.DomainKeyword).ToList(),
                RedirectUrl = "http://127.0.0.1:49999/blocked"
            }
        });

        return NoContent();
    }
}
