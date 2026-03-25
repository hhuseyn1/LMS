using LMS.Domain.Models;
using LMS.Domain.Models.Requests;

namespace LMS.Application.Interfaces;

public interface IGroupScheduleService
{
    Task<GroupScheduleRuleModel[]> GetRulesForGroupAsync(Guid groupId);
    Task<GroupScheduleRuleModel> GetRuleByIdAsync(Guid groupId, Guid ruleId);
    Task CreateRuleAsync(Guid groupId, CreateGroupScheduleRuleRequest request);
    Task UpdateRuleAsync(Guid groupId, Guid ruleId, UpdateGroupScheduleRuleRequest request);
    Task ChangeRuleFromDateForwardAsync(Guid groupId, Guid ruleId, ChangeRuleFromDateForwardRequest request);
    Task DeleteRuleAsync(Guid groupId, Guid ruleId);
}
