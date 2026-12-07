using System.Globalization;
using Dapper;
using ProjectManagement.Application.Services;
using ProjectManagement.Contracts.Projects;

namespace ProjectManagement.Server.Infrastructure.MySql;

/// <summary>Compiles only fixed field/operator allowlists; values are always Dapper parameters.</summary>
internal static class ListFilterSql
{
    public static void Append(List<string> conditions, DynamicParameters parameters, IReadOnlyList<ListFilterCondition>? filters, string logic, ListFilterEntity entity)
    {
        ListFilterValidator.Validate(filters, logic, entity);
        if (filters is null || filters.Count == 0) return;
        var pieces = new List<string>();
        for (var i = 0; i < filters.Count; i++)
        {
            var filter = filters[i];
            var expression = Expression(filter.Field, entity);
            var type = ListFilterValidator.GetType(filter.Field, entity);
            var name = $"filter{i}";
            if (filter.Operator is "IsEmpty" or "IsNotEmpty")
            {
                var empty = type == "text" ? $"({expression} IS NULL OR {expression} = '')" : $"{expression} IS NULL";
                pieces.Add(filter.Operator == "IsEmpty" ? empty : $"NOT {empty}");
                continue;
            }
            var op = filter.Operator switch
            {
                "Equals" => "=", "NotEquals" => "<>", "GreaterThan" or "After" => ">", "LessThan" or "Before" => "<",
                "Contains" or "DoesNotContain" or "StartsWith" => "LIKE", "Between" => "BETWEEN", _ => throw new ArgumentException("Unsupported filter operator.")
            };
            object value = type switch
            {
                "number" => decimal.Parse(filter.Value, CultureInfo.InvariantCulture),
                "date" => DateOnly.ParseExact(filter.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                "lookup" when filter.Field != "CurrencyCode" => int.Parse(filter.Value, CultureInfo.InvariantCulture),
                _ => filter.Value
            };
            if (filter.Operator is "Contains" or "DoesNotContain") value = $"%{EscapeLike((string)value)}%";
            else if (filter.Operator == "StartsWith") value = $"{EscapeLike((string)value)}%";
            parameters.Add(name, value);
            if (filter.Operator == "Between")
            {
                var second = $"filter{i}b";
                object secondValue = type switch
                {
                    "number" => decimal.Parse(filter.SecondValue!, CultureInfo.InvariantCulture),
                    "date" => DateOnly.ParseExact(filter.SecondValue!, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    _ => throw new ArgumentException("Between is only supported for numeric/date values.")
                };
                parameters.Add(second, secondValue);
                pieces.Add($"({expression} BETWEEN @{name} AND @{second})");
            }
            else
            {
                var comparison = $"{expression} {op} @{name}";
                pieces.Add(filter.Operator == "DoesNotContain" ? $"NOT ({comparison})" : $"({comparison})");
            }
        }
        conditions.Add($"({string.Join(logic == ListFilterLogic.Or ? " OR " : " AND ", pieces)})");
    }

    private static string Expression(string field, ListFilterEntity entity) => (entity, field) switch
    {
        (ListFilterEntity.Project, "ProjectName") => "p.project_name",
        (ListFilterEntity.Project, "Description") => "p.notes",
        (ListFilterEntity.Project, "ProjectLocation") => "p.location",
        (ListFilterEntity.Project, "CurrencyCode") => "p.currency_code",
        (ListFilterEntity.Project, "ProjectManager") => "p.employee_id",
        (ListFilterEntity.Project, "Category") => "p.category_id",
        (ListFilterEntity.Project, "StartDate") => "p.begin_date",
        (ListFilterEntity.Project, "EndDate") => "p.end_date",
        (ListFilterEntity.Project, "EstimatedBudget") => "p.budget",
        (ListFilterEntity.Project, "EstimatedEffortBudget") => "p.budget_in_days",
        (ListFilterEntity.Project, "Priority") => "p.priority",
        (ListFilterEntity.Project, "Status") => "p.status",
        (ListFilterEntity.Project, "Progress") => "p.percentage_of_completion",
        (ListFilterEntity.Project, "ProjectId") => "p.project_id",
        (ListFilterEntity.Task, "TaskName") => "t.title",
        (ListFilterEntity.Task, "Description") => "t.description",
        (ListFilterEntity.Task, "AssignedEmployee") => "t.assigned_to",
        (ListFilterEntity.Task, "BeginDate") => "t.start_date",
        (ListFilterEntity.Task, "EndDate") => "t.due_date",
        (ListFilterEntity.Task, "Cost") => "t.cost",
        (ListFilterEntity.Task, "CostInDays") => "t.cost_in_days",
        (ListFilterEntity.Task, "Priority") => "t.priority",
        (ListFilterEntity.Task, "Status") => "t.status",
        (ListFilterEntity.Task, "CompletionPercentage") => "t.percentage_of_completion",
        (ListFilterEntity.Task, "TaskId") => "t.task_id",
        _ => throw new ArgumentException("Unsupported filter field.")
    };

    private static string EscapeLike(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
}
