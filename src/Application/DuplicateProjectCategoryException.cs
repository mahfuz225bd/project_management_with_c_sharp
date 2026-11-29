namespace ProjectManagement.Application;

/// <summary>Indicates a Project category name conflicts with an existing category.</summary>
public sealed class DuplicateProjectCategoryException : Exception
{
    public DuplicateProjectCategoryException() : base("A Project category with that name already exists.") { }
}
