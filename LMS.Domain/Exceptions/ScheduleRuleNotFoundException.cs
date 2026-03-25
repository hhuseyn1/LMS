namespace LMS.Domain.Exceptions;

public class ScheduleRuleNotFoundException : Exception
{
    public ScheduleRuleNotFoundException(Guid ruleId, Guid groupId) 
        : base($"Schedule rule '{ruleId}' not found for Group '{groupId}'") { }
}