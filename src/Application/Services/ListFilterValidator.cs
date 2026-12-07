using System.Globalization;
using ProjectManagement.Contracts.Projects;
using ProjectManagement.Domain;

namespace ProjectManagement.Application.Services;

public enum ListFilterEntity { Project, Task }

/// <summary>Rejects unknown fields/operators and malformed values before repository execution.</summary>
public static class ListFilterValidator
{
    private static readonly string[] TextOps = ["Equals", "NotEquals", "Contains", "StartsWith", "DoesNotContain", "IsEmpty", "IsNotEmpty"];
    private static readonly string[] NumericOps = ["Equals", "NotEquals", "GreaterThan", "LessThan", "Between", "IsEmpty", "IsNotEmpty"];
    private static readonly string[] DateOps = ["Equals", "Before", "After", "Between", "IsEmpty", "IsNotEmpty"];
    private static readonly string[] LookupOps = ["Equals", "NotEquals", "IsEmpty", "IsNotEmpty"];

    public static void Validate(IReadOnlyList<ListFilterCondition>? filters, string logic, ListFilterEntity entity)
    {
        if (logic is not (ListFilterLogic.And or ListFilterLogic.Or))
            throw new DomainValidationException("Filter logic must be AND or OR.");
        if (filters is null) return;
        if (filters.Count > 12) throw new DomainValidationException("A maximum of 12 filter conditions is allowed.");
        foreach (var filter in filters)
        {
            var type = GetType(filter.Field, entity);
            var ops = type switch { "text" => TextOps, "number" => NumericOps, "date" => DateOps, _ => LookupOps };
            if (!ops.Contains(filter.Operator, StringComparer.Ordinal))
                throw new DomainValidationException($"Operator '{filter.Operator}' is not valid for field '{filter.Field}'.");
            if (filter.Operator is "IsEmpty" or "IsNotEmpty") continue;
            if (string.IsNullOrWhiteSpace(filter.Value)) throw new DomainValidationException($"A value is required for '{filter.Field}'.");
            if (type == "number" && (!decimal.TryParse(filter.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out _) || (filter.Operator == "Between" && !decimal.TryParse(filter.SecondValue, NumberStyles.Number, CultureInfo.InvariantCulture, out _))))
                throw new DomainValidationException($"A valid numeric value is required for '{filter.Field}'.");
            if (type == "date" && (!DateOnly.TryParseExact(filter.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) || (filter.Operator == "Between" && !DateOnly.TryParseExact(filter.SecondValue, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))))
                throw new DomainValidationException($"A valid date in yyyy-MM-dd format is required for '{filter.Field}'.");
            if (type == "lookup" && filter.Field is not "CurrencyCode" && (!int.TryParse(filter.Value, NumberStyles.None, CultureInfo.InvariantCulture, out _) || (filter.Operator == "NotEquals" && filter.Value.Length > 12)))
                throw new DomainValidationException($"A valid lookup ID is required for '{filter.Field}'.");
        }
    }

    public static string GetType(string field, ListFilterEntity entity) => (entity, field) switch
    {
        (ListFilterEntity.Project, "ProjectName" or "Description" or "ProjectLocation" or "CurrencyCode") => "text",
        (ListFilterEntity.Project, "ProjectManager" or "Category" or "Priority" or "Status") => "lookup",
        (ListFilterEntity.Project, "StartDate" or "EndDate") => "date",
        (ListFilterEntity.Project, "ProjectId" or "EstimatedBudget" or "EstimatedEffortBudget" or "Progress") => "number",
        (ListFilterEntity.Task, "TaskName" or "Description") => "text",
        (ListFilterEntity.Task, "AssignedEmployee" or "Priority" or "Status") => "lookup",
        (ListFilterEntity.Task, "BeginDate" or "EndDate") => "date",
        (ListFilterEntity.Task, "TaskId" or "Cost" or "CostInDays" or "CompletionPercentage") => "number",
        _ => throw new DomainValidationException($"Filter field '{field}' is not supported.")
    };
}
