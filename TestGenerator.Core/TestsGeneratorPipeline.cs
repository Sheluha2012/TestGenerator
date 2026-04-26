using System.Reflection.Metadata;
using System.Threading.Tasks.Dataflow;
using TestsGenerator.Core.Models;

namespace TestsGenerator.Core;

public class TestsGeneratorPipeline
{
    private readonly PipelineOptions _options;

    public TestsGeneratorPipeline(PipelineOptions options)
    {
        _options = options;
    }

    public Task GenerateAsync(IEnumerable<string> inputFilePaths)
    {
        var readBlock = new TransformBlock<string, ValueTuple<string, string>>(
            async filePath =>
            {
                var content = await File.ReadAllTextAsync(filePath);
                return (filePath, content);
            },
            new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = _options.MaxReadingFiles
            });

        var generateBlock = new TransformManyBlock<ValueTuple<string, string>, ValueTuple<string, string>>(
            input =>
            {
                var classes = SourceParser.Parse(input.Item2);
                return classes.Select(classInfo => ValueTuple.Create(
                    classInfo.ClassName + "Tests.cs",
                    TestClassGenerator.Generate(classInfo)
                ));
            },
            new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = _options.MaxProcessingTasks
            });

        var writeBlock = new ActionBlock<ValueTuple<string, string>>(
            async output =>
            {
                var outputPath = Path.Combine(_options.OutputDirectory, output.Item1);
                await File.WriteAllTextAsync(outputPath, output.Item2);
            },
            new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = _options.MaxWritingFiles
            });

        var linkOptions = new DataflowLinkOptions { PropagateCompletion = true };

        readBlock.LinkTo(generateBlock, linkOptions);
        generateBlock.LinkTo(writeBlock, linkOptions);

        foreach (var path in inputFilePaths)
            readBlock.Post(path);

        readBlock.Complete();

        return writeBlock.Completion;
    }
}