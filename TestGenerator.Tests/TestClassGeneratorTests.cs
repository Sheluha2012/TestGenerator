using NUnit.Framework;
using TestsGenerator.Core;
using TestsGenerator.Core.Models;
using MethodInfo = TestsGenerator.Core.Models.MethodInfo;

namespace TestsGenerator.Tests;

[TestFixture]
public class TestClassGeneratorTests : TestBase
{
    // Фикстуры

    private static ClassInfo SimpleClass => new()
    {
        ClassName = "MyClass",
        Namespace = "MyCode",
        PublicMethods =
        [
            new MethodInfo { Name = "FirstMethod", ReturnTypeName = "void", Parameters = [] },
            new MethodInfo { Name = "SecondMethod", ReturnTypeName = "int", Parameters = [] }
        ],
        CtorDependencies = []
    };

    private static ClassInfo ClassWithOverloads => new()
    {
        ClassName = "MyClass",
        Namespace = "MyCode",
        PublicMethods =
        [
            new MethodInfo { Name = "Process", ReturnTypeName = "void",
                Parameters = [new() { Name = "a", TypeName = "int" }] },
            new MethodInfo { Name = "Process", ReturnTypeName = "void",
                Parameters = [new() { Name = "a", TypeName = "double" }] }
        ],
        CtorDependencies = []
    };

    private static ClassInfo ClassWithDependencies => new()
    {
        ClassName = "MyService",
        Namespace = "MyCode",
        PublicMethods =
        [
            new MethodInfo
            {
                Name = "DoWork",
                ReturnTypeName = "string",
                Parameters = [new() { Name = "count", TypeName = "int" }]
            }
        ],
        CtorDependencies =
        [
            new ConstructorDependency { TypeName = "IRepository", FieldName = "_repository" }
        ]
    };

    // Структура

    [Test]
    public void Generate_ContainsTestFixtureAttribute()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        Assert.That(result, Contains.Substring("TestFixture"));
    }

    [Test]
    public void Generate_ClassNameHasTestsSuffix()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        Assert.That(result, Contains.Substring("class MyClassTests"));
    }

    [Test]
    public void Generate_NamespaceHasTestsSuffix()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        Assert.That(result, Contains.Substring("namespace MyCode.Tests"));
    }

    [Test]
    public void Generate_ContainsNUnitUsing()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        Assert.That(result, Contains.Substring("using NUnit.Framework"));
    }

    [Test]
    public void Generate_ContainsSourceNamespaceUsing()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        Assert.That(result, Contains.Substring("using MyCode"));
    }

    // Тестовые методы

    [Test]
    public void Generate_OneTestPerMethod()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        var count = CountOccurrences(result, "public void");
        // FirstMethodTest + SecondMethodTest = 2
        Assert.That(count, Is.EqualTo(2));
    }

    [Test]
    public void Generate_TestMethodNames_Correct()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        Assert.That(result, Contains.Substring("FirstMethodTest"));
        Assert.That(result, Contains.Substring("SecondMethodTest"));
    }

    [Test]
    public void Generate_AllTestsContainAssertFail()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        var count = CountOccurrences(result, "Assert.Fail");
        Assert.That(count, Is.EqualTo(SimpleClass.PublicMethods.Count));
    }

    // Перегрузки

    [Test]
    public void Generate_Overloads_NumberedCorrectly()
    {
        var result = TestClassGenerator.Generate(ClassWithOverloads);
        Assert.That(result, Contains.Substring("Process1Test"));
        Assert.That(result, Contains.Substring("Process2Test"));
    }

    // Arrange/Act/Assert

    [Test]
    public void Generate_NonVoidMethod_ContainsActualAndExpected()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        Assert.That(result, Contains.Substring("actual"));
        Assert.That(result, Contains.Substring("expected"));
    }

    [Test]
    public void Generate_NonVoidMethod_ContainsAssertThat()
    {
        var result = TestClassGenerator.Generate(SimpleClass);
        Assert.That(result, Contains.Substring("Assert.That"));
    }

    // Зависимости (доп. задание)

    [Test]
    public void Generate_WithDependencies_ContainsSetUp()
    {
        var result = TestClassGenerator.Generate(ClassWithDependencies);
        Assert.That(result, Contains.Substring("SetUp"));
    }

    [Test]
    public void Generate_WithDependencies_ContainsMockField()
    {
        var result = TestClassGenerator.Generate(ClassWithDependencies);
        Assert.That(result, Contains.Substring("Mock<IRepository>"));
    }

    [Test]
    public void Generate_WithDependencies_ContainsMockObject()
    {
        var result = TestClassGenerator.Generate(ClassWithDependencies);
        Assert.That(result, Contains.Substring("_repository.Object"));
    }

    [Test]
    public void Generate_WithDependencies_ContainsMoqUsing()
    {
        var result = TestClassGenerator.Generate(ClassWithDependencies);
        Assert.That(result, Contains.Substring("using Moq"));
    }

    // Компилируемость

    [Test]
    public void Generate_SimpleClass_Compiles()
    {
        var generated = TestClassGenerator.Generate(SimpleClass);

        // Добавляем stub исходного класса чтобы компилятор нашёл MyClass
        var sourceStub = """
            namespace MyCode
            {
                public class MyClass
                {
                    public void FirstMethod() { }
                    public int SecondMethod() { return 0; }
                }
            }
            """;

        AssertCompiles(generated, [sourceStub]);
    }

    [Test]
    public void Generate_EmptyClass_Compiles()
    {
        var emptyClass = new ClassInfo
        {
            ClassName = "Empty",
            Namespace = "MyCode",
            PublicMethods = [],
            CtorDependencies = []
        };

        var generated = TestClassGenerator.Generate(emptyClass);
        var sourceStub = "namespace MyCode { public class Empty { } }";

        AssertCompiles(generated, [sourceStub]);
    }

    // Helpers

    private static int CountOccurrences(string text, string pattern)
    {
        int count = 0;
        int index = 0;
        while ((index = text.IndexOf(pattern, index, StringComparison.Ordinal)) != -1)
        {
            count++;
            index += pattern.Length;
        }
        return count;
    }
}