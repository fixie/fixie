using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Fixie.Console;

static class SolutionFile
{
    static readonly Regex ClassicProject = new(
        @"^Project\(""\{[^}]+\}""\)\s*=\s*""[^""]*""\s*,\s*""([^""]+)""\s*,",
        RegexOptions.Compiled);

    public static IEnumerable<string> Projects(string solutionPath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(solutionPath))!;

        var projectPaths =
            Path.GetExtension(solutionPath).Equals(".slnx", StringComparison.OrdinalIgnoreCase)
                ? ProjectsFromXml(solutionPath)
                : ProjectsFromText(solutionPath);

        foreach (var projectPath in projectPaths)
        {
            if (string.IsNullOrWhiteSpace(projectPath))
                continue;

            var relativePath = projectPath
                .Replace('\\', Path.DirectorySeparatorChar)
                .Replace('/', Path.DirectorySeparatorChar);

            if (!Path.GetExtension(relativePath).EndsWith("proj", StringComparison.OrdinalIgnoreCase))
                continue;

            yield return Path.GetFullPath(Path.Combine(directory, relativePath));
        }
    }

    static IEnumerable<string> ProjectsFromText(string solutionPath)
    {
        foreach (var line in File.ReadLines(solutionPath))
        {
            var match = ClassicProject.Match(line);

            if (match.Success)
                yield return match.Groups[1].Value;
        }
    }

    static IEnumerable<string> ProjectsFromXml(string solutionPath)
    {
        var document = XDocument.Load(solutionPath);

        return document
            .Descendants()
            .Where(element => element.Name.LocalName == "Project")
            .Select(element => (string?)element.Attribute("Path"))
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => path!);
    }
}
