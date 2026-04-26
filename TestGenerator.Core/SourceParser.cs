using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using TestsGenerator.Core.Models;
using MethodInfo = TestsGenerator.Core.Models.MethodInfo;
using ParameterInfo = TestsGenerator.Core.Models.ParameterInfo;

namespace TestsGenerator.Core;

public static class SourceParser
{
    public static IReadOnlyList<ClassInfo> Parse(string sourceCode)
    {
        var tree = CSharpSyntaxTree.ParseText(sourceCode);
        var root = tree.GetCompilationUnitRoot();

        return root
            .DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .Where(c => IsPublic(c))
            .Select(ParseClass)
            .ToList();
    }

    private static ClassInfo ParseClass(ClassDeclarationSyntax classDecl)
    {
        var namespaceName = GetNamespace(classDecl);
        var className = classDecl.Identifier.Text;

        var publicMethods = classDecl.Members
            .OfType<MethodDeclarationSyntax>()
            .Where(m => IsPublic(m))
            .Select(m => new MethodInfo
            {
                Name = m.Identifier.Text,
                ReturnTypeName = m.ReturnType.ToString().Trim(),
                Parameters = m.ParameterList.Parameters
                    .Select(p => new ParameterInfo
                    {
                        Name = p.Identifier.Text,
                        TypeName = p.Type!.ToString().Trim()
                    })
                    .ToList()
            })
            .ToList();

        var ctorDependencies = ParseCtorDependencies(classDecl);

        return new ClassInfo
        {
            ClassName = className,
            Namespace = namespaceName,
            PublicMethods = publicMethods,
            CtorDependencies = ctorDependencies
        };
    }

    private static IReadOnlyList<ConstructorDependency> ParseCtorDependencies(
        ClassDeclarationSyntax classDecl)
    {
        var ctor = classDecl.Members
            .OfType<ConstructorDeclarationSyntax>()
            .Where(c => IsPublic(c))
            .OrderByDescending(c => c.ParameterList.Parameters.Count)
            .FirstOrDefault();

        if (ctor == null)
            return [];

        return ctor.ParameterList.Parameters
            .Where(p => IsInterface(p.Type!.ToString().Trim()))
            .Select(p =>
            {
                var typeName = p.Type!.ToString().Trim();
                var fieldName = "_" + char.ToLower(typeName[1]) + typeName[2..];
                return new ConstructorDependency
                {
                    TypeName = typeName,
                    FieldName = fieldName
                };
            })
            .ToList();
    }

    private static bool IsInterface(string typeName) =>
        typeName.Length > 1 && typeName[0] == 'I' && char.IsUpper(typeName[1]);

    private static bool IsPublic(MemberDeclarationSyntax member) =>
        member.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword));

    private static string GetNamespace(SyntaxNode node)
    {
        var namespaceSyntax = node.Ancestors()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();

        return namespaceSyntax?.Name.ToString() ?? "GeneratedTests";
    }
}