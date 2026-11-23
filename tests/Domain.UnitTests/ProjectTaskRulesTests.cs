using ProjectManagement.Domain;

namespace Domain.UnitTests;

public sealed class ProjectTaskRulesTests
{
    [Fact]
    public void WeightedCompletionUsesPositiveUnarchivedTaskEffort()
    {
        var completion = ProjectTaskRules.CalculateProjectCompletion(new (decimal? CostInDays, decimal CompletionPercentage, bool IsArchived)[]
        {
            (10m, 100m, false),
            (5m, 50m, false),
            (5m, 0m, false),
            (3m, 100m, true),
            (0m, 100m, false)
        });

        Assert.Equal(62.50m, completion);
    }

    [Fact]
    public void WeightedCompletionReturnsZeroWithoutPositiveEffort()
    {
        var completion = ProjectTaskRules.CalculateProjectCompletion(new (decimal? CostInDays, decimal CompletionPercentage, bool IsArchived)[] { (0m, 100m, false), (null, 100m, false) });

        Assert.Equal(0m, completion);
    }

    [Fact]
    public void PriorityAndNegativeCostsAreRejected()
    {
        Assert.Throws<DomainValidationException>(() => ProjectTaskRules.ValidatePriority(4));
        Assert.Throws<DomainValidationException>(() => ProjectTaskRules.ValidateNonNegative(-0.01m, "Task cost"));
    }
}
