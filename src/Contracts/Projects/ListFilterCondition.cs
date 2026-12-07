namespace ProjectManagement.Contracts.Projects;

/// <summary>A single allowlisted Project or Task list filter. Values use invariant text representation.</summary>
public sealed record ListFilterCondition(string Field, string Operator, string Value, string? SecondValue = null);

/// <summary>List filter conditions are combined uniformly to make precedence explicit.</summary>
public static class ListFilterLogic
{
    public const string And = "AND";
    public const string Or = "OR";
}
