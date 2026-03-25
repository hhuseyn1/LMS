using LMS.Application.Interfaces;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LMS.Api.Controllers;

[ApiController]
[Route("Api/V1.0/Groups/{groupId}/Rules")]
[Authorize(Roles = "Admin,Manager")]
public class GroupScheduleRulesController(IGroupScheduleService groupScheduleService) : ControllerBase
{
    private readonly IGroupScheduleService _groupScheduleService = groupScheduleService;

    [HttpGet]
    public async Task<GroupScheduleRuleModel[]> GetRules(Guid groupId)
    {
        return await _groupScheduleService.GetRulesForGroupAsync(groupId);
    }

    [HttpGet("{ruleId}")]
    public async Task<GroupScheduleRuleModel> GetRule(Guid groupId, Guid ruleId)
    {
        return await _groupScheduleService.GetRuleByIdAsync(groupId, ruleId);
    }

    [HttpPost]
    public async Task CreateRule(Guid groupId, [FromBody] CreateGroupScheduleRuleRequest request)
    {
        await _groupScheduleService.CreateRuleAsync(groupId, request);
    }

    [HttpPut("{ruleId}")]
    public async Task UpdateRule(Guid groupId, Guid ruleId, [FromBody] UpdateGroupScheduleRuleRequest request)
    {
        await _groupScheduleService.UpdateRuleAsync(groupId, ruleId, request);
    }

    [HttpPost("{ruleId}:Change")]
    public async Task ChangeFromDateForward(Guid groupId, Guid ruleId, [FromBody] ChangeRuleFromDateForwardRequest request)
    {
        await _groupScheduleService.ChangeRuleFromDateForwardAsync(groupId, ruleId, request);
    }

    [HttpDelete("{ruleId}")]
    public async Task DeleteRule(Guid groupId, Guid ruleId)
    {
        await _groupScheduleService.DeleteRuleAsync(groupId, ruleId);
    }
}