namespace TestsGenerator.Core;

public class PipelineOptions
{
    public int MaxReadingFiles { get; init; } = 1;
    public int MaxProcessingTasks { get; init; } = 1;
    public int MaxWritingFiles { get; init; } = 1;
    public string OutputDirectory { get; init; } = ".";
}