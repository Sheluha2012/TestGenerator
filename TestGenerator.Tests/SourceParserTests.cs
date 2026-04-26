using NUnit.Framework;
using TestsGenerator.Core;
using TestsGenerator.Core.Models;

namespace TestsGenerator.Tests;

[TestFixture]
public class SourceParserTests : TestBase
{
    private const string SingleClassSource = """
        using System;
        namespace MyCode
        {
            public class MyClass
            {
                public void FirstMethod() { }
                public int SecondMethod(string s, int n) { return 0; }
                private void PrivateMethod() { }
            }
        }
        """;

    private const string TwoClassesSource = """
        namespace MyCode
        {
            public class Foo { public void DoFoo() { } }
            public class Bar { public void DoBar() { } }
        }
        """;

    private const string OverloadsSource = """
        namespace MyCode
        {
            public class MyClass
            {
                public void Process(int a) { }
                public void Process(double a) { }
                public void Process(string a) { }
            }
        }
        """;

    private const string DependenciesSource = """
        namespace MyCode
        {
            public class MyService
            {
                public MyService(IRepository repo, ILogger logger) { }
                public void DoWork() { }
            }
        }
        """;

    private const string NonPublicClassSource = """
        namespace MyCode
        {
            internal class Hidden { public void Method() { } }
            public class Visible { public void Method() { } }
        }
        """;

    // Базовые

    [Test]
    public void Parse_SingleClass_ReturnsOneClassInfo()
    {
        var result = SourceParser.Parse(SingleClassSource);
        Assert.That(result, Has.Count.EqualTo(1));
    }

    [Test]
    public void Parse_SingleClass_CorrectClassName()
    {
        var result = SourceParser.Parse(SingleClassSource);
        Assert.That(result[0].ClassName, Is.EqualTo("MyClass"));
    }

    [Test]
    public void Parse_SingleClass_CorrectNamespace()
    {
        var result = SourceParser.Parse(SingleClassSource);
        Assert.That(result[0].Namespace, Is.EqualTo("MyCode"));
    }

    // Методы

    [Test]
    public void Parse_OnlyPublicMethodsExtracted()
    {
        var result = SourceParser.Parse(SingleClassSource);
        var methodNames = result[0].PublicMethods.Select(m => m.Name).ToList();

        Assert.That(methodNames, Contains.Item("FirstMethod"));
        Assert.That(methodNames, Contains.Item("SecondMethod"));
        Assert.That(methodNames, Does.Not.Contain("PrivateMethod"));
    }

    [Test]
    public void Parse_MethodParameters_ExtractedCorrectly()
    {
        var result = SourceParser.Parse(SingleClassSource);
        var secondMethod = result[0].PublicMethods.First(m => m.Name == "SecondMethod");

        Assert.That(secondMethod.Parameters, Has.Count.EqualTo(2));
        Assert.That(secondMethod.Parameters[0].TypeName, Is.EqualTo("string"));
        Assert.That(secondMethod.Parameters[1].TypeName, Is.EqualTo("int"));
    }

    [Test]
    public void Parse_MethodReturnType_ExtractedCorrectly()
    {
        var result = SourceParser.Parse(SingleClassSource);
        var secondMethod = result[0].PublicMethods.First(m => m.Name == "SecondMethod");

        Assert.That(secondMethod.ReturnTypeName, Is.EqualTo("int"));
    }

    [Test]
    public void Parse_Overloads_AllExtracted()
    {
        var result = SourceParser.Parse(OverloadsSource);
        Assert.That(result[0].PublicMethods, Has.Count.EqualTo(3));
    }

    // Несколько классов

    [Test]
    public void Parse_TwoClasses_ReturnsTwoClassInfos()
    {
        var result = SourceParser.Parse(TwoClassesSource);
        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public void Parse_TwoClasses_CorrectNames()
    {
        var result = SourceParser.Parse(TwoClassesSource);
        var names = result.Select(c => c.ClassName).ToList();

        Assert.That(names, Contains.Item("Foo"));
        Assert.That(names, Contains.Item("Bar"));
    }

    // Видимость классов

    [Test]
    public void Parse_NonPublicClass_NotExtracted()
    {
        var result = SourceParser.Parse(NonPublicClassSource);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].ClassName, Is.EqualTo("Visible"));
    }

    // Зависимости (доп. задание)

    [Test]
    public void Parse_CtorDependencies_InterfacesExtracted()
    {
        var result = SourceParser.Parse(DependenciesSource);
        var deps = result[0].CtorDependencies;

        Assert.That(deps, Has.Count.EqualTo(2));
        Assert.That(deps.Select(d => d.TypeName), Contains.Item("IRepository"));
        Assert.That(deps.Select(d => d.TypeName), Contains.Item("ILogger"));
    }

    [Test]
    public void Parse_CtorDependencies_FieldNamesCorrect()
    {
        var result = SourceParser.Parse(DependenciesSource);
        var deps = result[0].CtorDependencies;

        Assert.That(deps.Select(d => d.FieldName), Contains.Item("_repository"));
        Assert.That(deps.Select(d => d.FieldName), Contains.Item("_logger"));
    }
}