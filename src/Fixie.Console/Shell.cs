using System.Diagnostics;

namespace Fixie.Console;

static class Shell
{
    public static int Run(string executable, string workingDirectory, string[] arguments, IDictionary<string, string>? environmentVariables = null, bool silent = false)
    {
        var startInfo = new ProcessStartInfo(executable, arguments)
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false
        };

        if (silent)
        {
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
        }

        if (environmentVariables != null)
            foreach (var pair in environmentVariables)
                startInfo.Environment.Add(pair.Key, pair.Value);

        return Run(startInfo);
    }

    public static int RunTarget(string project, string target, string configuration)
        => MsBuild(project, target, configuration);

    public static string[] QueryTarget(string project, string target)
        => QueryTarget(project, target, outputPath => MsBuild(project, target, outputPath: outputPath));

    public static string[] QueryTarget(string project, string target, string configuration, string targetFramework)
        => QueryTarget(project, target, outputPath => MsBuild(project, target, configuration, targetFramework, outputPath));

    public static bool TryQueryTarget(string project, string target, out string[] output)
    {
        var outputPath = Path.GetTempFileName();

        try
        {
            if (MsBuild(project, target, outputPath: outputPath, silent: true) != 0)
            {
                output = [];
                return false;
            }

            output = File.ReadAllLines(outputPath);
            return true;
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    public static bool IsTestProject(string project)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        startInfo.ArgumentList.Add("msbuild");
        startInfo.ArgumentList.Add(project);
        startInfo.ArgumentList.Add("/nologo");
        startInfo.ArgumentList.Add("/verbosity:quiet");
        startInfo.ArgumentList.Add("/getProperty:IsTestProject");

        using var process = Start(startInfo);

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();

        process.WaitForExit();

        var output = outputTask.GetAwaiter().GetResult();
        errorTask.GetAwaiter().GetResult();

        return process.ExitCode == 0 &&
               output.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    static string[] QueryTarget(string project, string target, Func<string, int> msbuild)
    {
        var outputPath = Path.GetTempFileName();

        try
        {
            var exitCode = msbuild(outputPath);

            if (exitCode != 0)
                throw new Exception($"msbuild failed while trying to run target '{target}' in project '{project}'.");

            return File.ReadAllLines(outputPath);
        }
        finally
        {
            File.Delete(outputPath);
        }
    }

    static int MsBuild(string project, string target, string? configuration = null, string? targetFramework = null, string? outputPath = null, bool silent = false)
    {
        List<string> arguments =
        [
            "msbuild",
            project,
            "/nologo",
            "/verbosity:minimal",
            "/t:" + target
        ];

        if (configuration != null)
            arguments.Add($"/p:Configuration={configuration}");

        if (targetFramework != null)
            arguments.Add($"/p:TargetFramework={targetFramework}");

        if (outputPath != null)
            arguments.Add($"/p:_Fixie_OutputFile={outputPath}");

        return Run("dotnet", workingDirectory: "", arguments.ToArray(), silent: silent);
    }

    static int Run(ProcessStartInfo startInfo)
    {
        using var process = Start(startInfo);

        if (startInfo.RedirectStandardOutput)
        {
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

            process.WaitForExit();

            outputTask.GetAwaiter().GetResult();
            errorTask.GetAwaiter().GetResult();
        }
        else
        {
            process.WaitForExit();
        }

        return process.ExitCode;
    }

    static Process Start(ProcessStartInfo startInfo)
    {
        var process = new Process
        {
            StartInfo = startInfo
        };

        if (process.Start())
            return process;

        throw new Exception("Failed to start process: " + startInfo.FileName);
    }
}