namespace ProjectManagement.Domain;

/// <summary>Invariant checks and deterministic progress calculations shared by the API use cases.</summary>
public static class ProjectTaskRules
{
    public static void ValidatePriority(int priority)
    {
        if (priority is < 1 or > 3)
            throw new DomainValidationException("Priority must be 1 (Low), 2 (Medium), or 3 (High).");
    }

    public static void ValidateDateRange(DateOnly? beginDate, DateOnly? endDate, string subject)
    {
        if (beginDate.HasValue && endDate.HasValue && endDate < beginDate)
            throw new DomainValidationException($"{subject} end date cannot precede its begin date.");
    }

    public static void ValidateNonNegative(decimal? value, string subject)
    {
        if (value < 0)
            throw new DomainValidationException($"{subject} cannot be negative.");
    }

    public static decimal CalculateProjectCompletion(IEnumerable<(decimal? CostInDays, decimal CompletionPercentage, bool IsArchived)> tasks)
    {
        decimal totalWeight = 0;
        decimal weightedCompletion = 0;

        foreach (var (costInDays, completionPercentage, isArchived) in tasks)
        {
            if (isArchived || !costInDays.HasValue || costInDays <= 0)
                continue;

            totalWeight += costInDays.Value;
            weightedCompletion += completionPercentage * costInDays.Value;
        }

        return totalWeight == 0 ? 0 : decimal.Round(weightedCompletion / totalWeight, 2, MidpointRounding.AwayFromZero);
    }
}
