namespace LMS.Domain.Exceptions;

public class ScheduleRuleNotFoundException : NotFoundException
{
    public ScheduleRuleNotFoundException(Guid ruleId, Guid groupId)
        : base($"Schedule rule '{ruleId}' not found for Group '{groupId}'") { }
}
