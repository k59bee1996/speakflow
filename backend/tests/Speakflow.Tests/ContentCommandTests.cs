using System.Diagnostics;
using System.Reflection;
using Speakflow.Api.Content;

namespace Speakflow.Tests;

[TestClass]
public sealed class ContentCommandTests
{
    [TestMethod]
    [DataRow("--content-root")]
    [DataRow("--other")]
    [DataRow("--content-root|--other")]
    [DataRow("--content-root|placeholder|--content-root|second")]
    public void InvalidArgumentsPrintUsage(string options)
    {
        using var error = new StringWriter();
        var args = new[] { "validate-content" }.Concat(options.Split('|')).ToArray();
        Assert.IsFalse(ContentCommand.TryValidate(args, TextWriter.Null, error, out _));
        StringAssert.Contains(error.ToString(), "--content-root");
    }

    [TestMethod]
    public async Task ValidatorExecutableWorksWithoutConfigFromAnotherWorkingDirectory()
    {
        using var fixture = new LessonContentFixtures();
        using var working = new LessonContentFixtures();
        fixture.WriteStages(LessonContentFixtures.Stage());
        fixture.WriteLesson(1);
        fixture.Write("L002.json", LessonContentFixtures.Review(2, 1));
        var result = await InvokeAsync(working.DirectoryPath, "validate-content", "--content-root", fixture.DirectoryPath);
        Assert.AreEqual(0, result.ExitCode, result.Error);
        StringAssert.Contains(result.Output, "Processed 2 lesson files");
        Assert.AreEqual("", result.Error);
    }

    [TestMethod]
    [DataRow("validate-content")]
    [DataRow("seed-content")]
    public async Task InvalidContentFailsBeforeHostOrDatabase(string command)
    {
        using var fixture = new LessonContentFixtures();
        fixture.WriteStages(LessonContentFixtures.Stage());
        var lesson = LessonContentFixtures.Lesson();
        lesson["goal"] = "{{unknown}}";
        fixture.WriteLesson(1, lesson);

        var result = await InvokeAsync(fixture.DirectoryPath, command, "--content-root", fixture.DirectoryPath);
        Assert.AreEqual(1, result.ExitCode);
        StringAssert.Contains(result.Error, "L001.json: $.goal:");
        Assert.AreEqual("", result.Output);
    }

    [TestMethod]
    public async Task ValidSeedRequiresDatabaseConfiguration()
    {
        using var fixture = new LessonContentFixtures();
        fixture.WriteStages(LessonContentFixtures.Stage());
        fixture.WriteLesson(1);
        var result = await InvokeAsync(fixture.DirectoryPath, "seed-content", "--content-root", fixture.DirectoryPath);
        Assert.AreEqual(1, result.ExitCode);
        StringAssert.Contains(result.Error, "ConnectionStrings:Speakflow");
        Assert.AreEqual("", result.Output);
    }

    [TestMethod]
    public void DefaultPathIsRelativeToWorkingDirectory()
    {
        using var fixture = new LessonContentFixtures();
        fixture.Write("content/lessons/stages.json", new System.Text.Json.Nodes.JsonArray(LessonContentFixtures.Stage()));
        fixture.Write("content/lessons/L001.json", LessonContentFixtures.Lesson());

        using var output = new StringWriter();
        Assert.IsTrue(ContentCommand.TryValidate(["validate-content"], output, TextWriter.Null, out _, fixture.DirectoryPath));
        StringAssert.Contains(output.ToString(), "Processed 1 lesson files");
    }

    [TestMethod]
    [DataRow("default")]
    [DataRow("relative")]
    [DataRow("absolute")]
    public async Task ProjectCommandResolvesContentFromCallerEvenWhenPathsContainSpaces(string pathMode)
    {
        using var fixtures = new LessonContentFixtures();
        var caller = Path.Combine(fixtures.DirectoryPath, "caller with spaces");
        var relative = pathMode == "default" ? Path.Combine("content", "lessons") : "explicit content";
        var root = Path.Combine(caller, relative);
        var target = Path.Combine("caller with spaces", relative);
        fixtures.Write(Path.Combine(target, "stages.json"), new System.Text.Json.Nodes.JsonArray(LessonContentFixtures.Stage()));
        fixtures.Write(Path.Combine(target, "L001.json"), LessonContentFixtures.Lesson());

        string[] command = pathMode == "default" ? ["validate-content"] :
            ["validate-content", "--content-root", pathMode == "relative" ? relative : root];
        var result = await RunDotnetAsync(caller,
            ["run", "--project", ApiProjectPath(), "--configuration",
                typeof(ContentCommandTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration,
                "--no-build", "--no-launch-profile", "--", .. command]);
        Assert.AreEqual(0, result.ExitCode, result.Error);
        StringAssert.Contains(result.Output, "Processed 1 lesson files");
        Assert.AreEqual("", result.Error);
    }

    private static string ApiProjectPath()
    {
        for (var current = new DirectoryInfo(AppContext.BaseDirectory); current is not null; current = current.Parent)
        {
            var project = Path.Combine(current.FullName, "src", "Speakflow.Api", "Speakflow.Api.csproj");
            if (File.Exists(project))
                return project;
        }
        throw new FileNotFoundException("Speakflow.Api.csproj was not found above the test build output.");
    }

    private static Task<(int ExitCode, string Output, string Error)> InvokeAsync(string workingDirectory, params string[] args) =>
        RunApiAsync(workingDirectory, args);

    internal static Task<(int ExitCode, string Output, string Error)> RunApiAsync(string workingDirectory, string[] args,
        string? connectionString = null) =>
        RunDotnetAsync(workingDirectory, [Path.Combine(AppContext.BaseDirectory, "Speakflow.Api.dll"), .. args], connectionString);

    private static async Task<(int ExitCode, string Output, string Error)> RunDotnetAsync(string workingDirectory, string[] args,
        string? connectionString = null)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8,
        };
        foreach (var argument in args)
            info.ArgumentList.Add(argument);
        foreach (var key in info.Environment.Keys.ToArray())
            if (key.Contains("ConnectionStrings", StringComparison.OrdinalIgnoreCase)
                || key.Equals("ASPNETCORE_CONTENTROOT", StringComparison.OrdinalIgnoreCase)
                || key.Equals("DOTNET_CONTENTROOT", StringComparison.OrdinalIgnoreCase))
                info.Environment.Remove(key);

        if (connectionString is not null)
            info.Environment["ConnectionStrings__Speakflow"] = connectionString;

        info.Environment["ASPNETCORE_ENVIRONMENT"] = "Testing";
        info.Environment["DOTNET_ENVIRONMENT"] = "Testing";
        using var process = Process.Start(info)!;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            return (process.ExitCode, await stdout, await stderr);
        }
        finally
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
    }
}
