using Fixie.Console;

namespace Fixie.Tests.Console;

public class SolutionFileTests
{
    public void ShouldReadProjectsFromClassicSolutionFiles()
    {
        using var directory = new TemporaryDirectory();

        var solutionPath = Path.Combine(directory.Path, "Example.sln");

        File.WriteAllLines(solutionPath, [
            "Microsoft Visual Studio Solution File, Format Version 12.00",
            "Project(\"{9A19103F-16F7-4668-BE54-9A1E7A4F7556}\") = \"Example.Tests\", \"tests\\Example.Tests\\Example.Tests.csproj\", \"{GUID}\"",
            "EndProject",
            "Project(\"{2150E333-8FDC-42A3-9474-1A3956D46DE8}\") = \"Solution Items\", \"Solution Items\", \"{GUID}\"",
            "EndProject"
        ]);

        SolutionFile.Projects(solutionPath).ShouldMatch([
            Path.Combine(directory.Path, "tests", "Example.Tests", "Example.Tests.csproj")
        ]);
    }

    public void ShouldReadProjectsFromXmlSolutionFiles()
    {
        using var directory = new TemporaryDirectory();

        var solutionPath = Path.Combine(directory.Path, "Example.slnx");

        File.WriteAllText(solutionPath, """
            <Solution>
              <Project Path="tests/Example.Tests/Example.Tests.csproj" />
              <Project Path="src/Example/Example.csproj" />
            </Solution>
            """);

        SolutionFile.Projects(solutionPath).ShouldMatch([
            Path.Combine(directory.Path, "tests", "Example.Tests", "Example.Tests.csproj"),
            Path.Combine(directory.Path, "src", "Example", "Example.csproj")
        ]);
    }

    class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            System.IO.Path.GetRandomFileName());

        public TemporaryDirectory()
        {
            Directory.CreateDirectory(Path);
        }

        public void Dispose()
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
