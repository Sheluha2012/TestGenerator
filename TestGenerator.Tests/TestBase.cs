using NUnit.Framework;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace TestsGenerator.Tests;

public abstract class TestBase
{
    protected static void AssertCompiles(string sourceCode, IEnumerable<string>? extraSources = null)
    {
        var trees = new List<SyntaxTree> { CSharpSyntaxTree.ParseText(sourceCode) };

        if (extraSources != null)
            trees.AddRange(extraSources.Select(s => CSharpSyntaxTree.ParseText(s)));

        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            trees,
            GetReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var diagnostics = compilation
            .GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToList();

        Assert.That(diagnostics, Is.Empty,
            "Compilation errors:\n" + string.Join("\n", diagnostics.Select(d => d.ToString())));
    }

    private static IEnumerable<MetadataReference> GetReferences()
    {
        var assemblyPath = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

        return
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
            MetadataReference.CreateFromFile(Path.Combine(assemblyPath, "System.Runtime.dll")),
            MetadataReference.CreateFromFile(typeof(NUnit.Framework.TestAttribute).Assembly.Location),
        ];
    }
}