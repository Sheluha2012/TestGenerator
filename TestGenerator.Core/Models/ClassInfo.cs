namespace TestsGenerator.Core.Models;

public class ClassInfo
{
    public required string ClassName { get; init; }
    public required string Namespace { get; init; }
    public required IReadOnlyList<MethodInfo> PublicMethods { get; init; }
    public required IReadOnlyList<ConstructorDependency> CtorDependencies { get; init; }
}