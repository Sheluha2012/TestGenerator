using TestsGenerator.Core;

if (args.Length < 5)
{
    Console.WriteLine("Usage: <maxRead> <maxProcess> <maxWrite> <outputDir> <file1> [file2 ...]");
    return;
}

if (!int.TryParse(args[0], out var maxRead) ||
    !int.TryParse(args[1], out var maxProcess) ||
    !int.TryParse(args[2], out var maxWrite))
{
    Console.WriteLine("Error: first three arguments must be integers.");
    return;
}

var outputDir = args[3];
var inputFiles = args[4..];

var missingFiles = inputFiles.Where(f => !File.Exists(f)).ToList();
if (missingFiles.Count > 0)
{
    Console.WriteLine("Files not found:");
    missingFiles.ForEach(f => Console.WriteLine($"  {f}"));
    return;
}

Directory.CreateDirectory(outputDir);

var options = new PipelineOptions
{
    MaxReadingFiles = maxRead,
    MaxProcessingTasks = maxProcess,
    MaxWritingFiles = maxWrite,
    OutputDirectory = outputDir
};

var pipeline = new TestsGeneratorPipeline(options);

await pipeline.GenerateAsync(inputFiles);

Console.WriteLine($"Done. Files written to: {outputDir}");