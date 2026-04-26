using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using TestsGenerator.Core.Models;
using MethodInfo = TestsGenerator.Core.Models.MethodInfo;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace TestsGenerator.Core;

public static class TestClassGenerator
{
    public static string Generate(ClassInfo classInfo)
    {
        var usings = GenerateUsings(classInfo);
        var namespaceDecl = GenerateNamespace(classInfo);

        var compilationUnit = CompilationUnit()
            .WithUsings(List(usings))
            .WithMembers(SingletonList<MemberDeclarationSyntax>(namespaceDecl))
            .NormalizeWhitespace();

        return compilationUnit.ToFullString();
    }

    private static IEnumerable<UsingDirectiveSyntax> GenerateUsings(ClassInfo classInfo)
    {
        var namespaces = new List<string>
        {
            "System",
            "System.Collections.Generic",
            "System.Linq",
            "NUnit.Framework",
            classInfo.Namespace
        };

        if (classInfo.CtorDependencies.Count > 0)
            namespaces.Add("Moq");

        return namespaces
            .Distinct()
            .Select(ns => UsingDirective(ParseName(ns)));
    }

    private static NamespaceDeclarationSyntax GenerateNamespace(ClassInfo classInfo)
    {
        var classDecl = GenerateClass(classInfo);

        return NamespaceDeclaration(ParseName(classInfo.Namespace + ".Tests"))
            .WithMembers(SingletonList<MemberDeclarationSyntax>(classDecl));
    }

    private static ClassDeclarationSyntax GenerateClass(ClassInfo classInfo)
    {
        var members = new List<MemberDeclarationSyntax>();

        if (classInfo.CtorDependencies.Count > 0)
        {
            members.AddRange(GenerateFields(classInfo));
            members.Add(GenerateSetUp(classInfo));
        }

        members.AddRange(GenerateTestMethods(classInfo));

        return ClassDeclaration(classInfo.ClassName + "Tests")
            .WithAttributeLists(SingletonList(
                AttributeList(SingletonSeparatedList(
                    Attribute(IdentifierName("TestFixture"))))))
            .WithModifiers(TokenList(Token(SyntaxKind.PublicKeyword)))
            .WithMembers(List(members));
    }

    private static IEnumerable<MemberDeclarationSyntax> GenerateFields(ClassInfo classInfo)
    {
        // private MyClass _myClassUnderTest;
        var instanceField = FieldDeclaration(
                VariableDeclaration(ParseTypeName(classInfo.ClassName))
                    .WithVariables(SingletonSeparatedList(
                        VariableDeclarator(
                            "_" + char.ToLower(classInfo.ClassName[0]) + classInfo.ClassName[1..] + "UnderTest"))))
            .WithModifiers(TokenList(Token(SyntaxKind.PrivateKeyword)));

        yield return instanceField;

        // private Mock<IDependency> _dependency;
        foreach (var dep in classInfo.CtorDependencies)
        {
            var mockField = FieldDeclaration(
                    VariableDeclaration(
                            ParseTypeName($"Mock<{dep.TypeName}>"))
                        .WithVariables(SingletonSeparatedList(
                            VariableDeclarator(dep.FieldName))))
                .WithModifiers(TokenList(Token(SyntaxKind.PrivateKeyword)));

            yield return mockField;
        }
    }

    private static MemberDeclarationSyntax GenerateSetUp(ClassInfo classInfo)
    {
        var statements = new List<StatementSyntax>();

        // _dependency = new Mock<IDependency>();
        foreach (var dep in classInfo.CtorDependencies)
        {
            var mockInit = ExpressionStatement(
                AssignmentExpression(
                    SyntaxKind.SimpleAssignmentExpression,
                    IdentifierName(dep.FieldName),
                    ObjectCreationExpression(ParseTypeName($"Mock<{dep.TypeName}>"))
                        .WithArgumentList(ArgumentList())));

            statements.Add(mockInit);
        }

        // _myClassUnderTest = new MyClass(_dependency.Object, ...);
        var instanceFieldName =
            "_" + char.ToLower(classInfo.ClassName[0]) + classInfo.ClassName[1..] + "UnderTest";

        var ctorArgs = classInfo.CtorDependencies
            .Select(dep => Argument(
                MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    IdentifierName(dep.FieldName),
                    IdentifierName("Object"))))
            .ToArray();

        var instanceInit = ExpressionStatement(
            AssignmentExpression(
                SyntaxKind.SimpleAssignmentExpression,
                IdentifierName(instanceFieldName),
                ObjectCreationExpression(ParseTypeName(classInfo.ClassName))
                    .WithArgumentList(
                        ArgumentList(SeparatedList(ctorArgs)))));

        statements.Add(instanceInit);

        return MethodDeclaration(PredefinedType(Token(SyntaxKind.VoidKeyword)), "SetUp")
            .WithAttributeLists(SingletonList(
                AttributeList(SingletonSeparatedList(
                    Attribute(IdentifierName("SetUp"))))))
            .WithModifiers(TokenList(Token(SyntaxKind.PublicKeyword)))
            .WithBody(Block(statements));
    }

    private static IEnumerable<MemberDeclarationSyntax> GenerateTestMethods(ClassInfo classInfo)
    {
        var grouped = classInfo.PublicMethods
            .GroupBy(m => m.Name)
            .ToList();

        foreach (var group in grouped)
        {
            var methods = group.ToList();
            bool hasOverloads = methods.Count > 1;

            for (int i = 0; i < methods.Count; i++)
            {
                var method = methods[i];
                var testName = hasOverloads
                    ? $"{method.Name}{i + 1}Test"
                    : $"{method.Name}Test";

                yield return GenerateTestMethod(testName, method, classInfo);
            }
        }
    }

    private static MemberDeclarationSyntax GenerateTestMethod(
    string testName, MethodInfo method, ClassInfo classInfo)
    {
        var statements = new List<StatementSyntax>();
        var isVoid = method.ReturnTypeName == "void";

        var instanceFieldName = classInfo.CtorDependencies.Count > 0
            ? "_" + char.ToLower(classInfo.ClassName[0]) + classInfo.ClassName[1..] + "UnderTest"
            : null;

        if (instanceFieldName == null)
        {
            // var myClass = new MyClass();
            var localVarName = char.ToLower(classInfo.ClassName[0]) + classInfo.ClassName[1..];
            statements.Add(
                LocalDeclarationStatement(
                    VariableDeclaration(IdentifierName("var"))
                        .WithVariables(SingletonSeparatedList(
                            VariableDeclarator(localVarName)
                                .WithInitializer(EqualsValueClause(
                                    ObjectCreationExpression(ParseTypeName(classInfo.ClassName))
                                        .WithArgumentList(ArgumentList())))))));
            instanceFieldName = localVarName;
        }

        // Arrange
        foreach (var param in method.Parameters)
        {
            var defaultValue = GetDefaultValueExpression(param.TypeName);
            statements.Add(
                LocalDeclarationStatement(
                    VariableDeclaration(ParseTypeName(param.TypeName))
                        .WithVariables(SingletonSeparatedList(
                            VariableDeclarator(param.Name)
                                .WithInitializer(EqualsValueClause(defaultValue))))));
        }

        // Act
        var args = method.Parameters
            .Select(p => Argument(IdentifierName(p.Name)))
            .ToArray();

        ExpressionSyntax invocation = InvocationExpression(
            MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                IdentifierName(instanceFieldName),
                IdentifierName(method.Name)),
            ArgumentList(SeparatedList(args)));

        if (isVoid)
        {
            statements.Add(ExpressionStatement(invocation));
        }
        else
        {
            statements.Add(
                LocalDeclarationStatement(
                    VariableDeclaration(IdentifierName("var"))
                        .WithVariables(SingletonSeparatedList(
                            VariableDeclarator("actual")
                                .WithInitializer(EqualsValueClause(invocation))))));
        }

        // Assert
        if (!isVoid)
        {
            statements.Add(
                LocalDeclarationStatement(
                    VariableDeclaration(ParseTypeName(method.ReturnTypeName))
                        .WithVariables(SingletonSeparatedList(
                            VariableDeclarator("expected")
                                .WithInitializer(EqualsValueClause(
                                    LiteralExpression(SyntaxKind.DefaultLiteralExpression,
                                        Token(SyntaxKind.DefaultKeyword))))))));

            statements.Add(ExpressionStatement(
                InvocationExpression(
                    MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        IdentifierName("Assert"),
                        IdentifierName("That")),
                    ArgumentList(SeparatedList(new[]
                    {
                    Argument(IdentifierName("actual")),
                    Argument(InvocationExpression(
                        MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            IdentifierName("Is"),
                            IdentifierName("EqualTo")),
                        ArgumentList(SingletonSeparatedList(
                            Argument(IdentifierName("expected"))))))
                    })))));
        }

        // Assert.Fail("autogenerated");
        statements.Add(ExpressionStatement(
            InvocationExpression(
                MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    IdentifierName("Assert"),
                    IdentifierName("Fail")),
                ArgumentList(SingletonSeparatedList(
                    Argument(LiteralExpression(
                        SyntaxKind.StringLiteralExpression,
                        Literal("autogenerated"))))))));

        return MethodDeclaration(PredefinedType(Token(SyntaxKind.VoidKeyword)), testName)
            .WithAttributeLists(SingletonList(
                AttributeList(SingletonSeparatedList(
                    Attribute(IdentifierName("Test"))))))
            .WithModifiers(TokenList(Token(SyntaxKind.PublicKeyword)))
            .WithBody(Block(statements));
    }

    private static ExpressionSyntax GetDefaultValueExpression(string typeName) =>
        typeName switch
        {
            "int" or "long" or "short" or "byte"
                or "uint" or "ulong" or "ushort"
                or "float" or "double" or "decimal" =>
                LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(0)),

            "bool" =>
                LiteralExpression(SyntaxKind.FalseLiteralExpression),

            "string" =>
                LiteralExpression(SyntaxKind.StringLiteralExpression, Literal("")),

            "char" =>
                LiteralExpression(SyntaxKind.CharacterLiteralExpression, Literal('\0')),

            _ =>
                LiteralExpression(SyntaxKind.NullLiteralExpression)
        };
}