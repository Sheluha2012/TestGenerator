namespace TestsGenerator.Core.Models;

public class MethodInfo
{
    public required string Name { get; init; }
    public required string ReturnTypeName { get; init; }
    public required IReadOnlyList<ParameterInfo> Parameters { get; init; }
}