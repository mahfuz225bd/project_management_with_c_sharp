using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Domain;

namespace Application.UnitTests;

public sealed class ListFilterValidatorTests
{
    [Fact]
    public void AcceptsMultipleAndOrCompatibleTypedConditions()
    {
        var filters = new[]
        {
            new ListFilterCondition("ProjectName", "Contains", "Tower"),
            new ListFilterCondition("EstimatedBudget", "Between", "1000", "5000"),
            new ListFilterCondition("StartDate", "After", "2026-01-01"),
            new ListFilterCondition("Category", "Equals", "12")
        };
        ListFilterValidator.Validate(filters, "OR", ListFilterEntity.Project);
    }

    [Theory]
    [InlineData("ProjectName", "GreaterThan", "abc")]
    [InlineData("EstimatedBudget", "Contains", "abc")]
    [InlineData("StartDate", "Equals", "01/02/2026")]
    [InlineData("not_a_column", "Equals", "1")]
    public void RejectsInvalidFieldsOperatorsAndTypedValues(string field, string operation, string value)
    {
        var filters = new[] { new ListFilterCondition(field, operation, value) };
        Assert.Throws<DomainValidationException>(() => ListFilterValidator.Validate(filters, "AND", ListFilterEntity.Project));
    }

    [Fact]
    public void RejectsUnknownLogicAndMissingBetweenValue()
    {
        Assert.Throws<DomainValidationException>(() => ListFilterValidator.Validate([], "XOR", ListFilterEntity.Task));
        Assert.Throws<DomainValidationException>(() => ListFilterValidator.Validate([new("Cost", "Between", "1")], "AND", ListFilterEntity.Task));
    }
}
