using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using MagicOnion.Server.SourceGenerator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace MagicOnion.Server.SourceGenerator.Tests;

// NOTE: To regenerate the verified source files, set the environment variable `MO_WRITE_EXPECTED=1` and run the tests.
internal static class MagicOnionServerSourceGeneratorRunner
{
    static readonly Lazy<IReadOnlyList<MetadataReference>> References = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(File.Exists)
            .Select(x => (MetadataReference)MetadataReference.CreateFromFile(x))
            .ToArray());

    public static (GeneratorDriverRunResult RunResult, ImmutableArray<Diagnostic> CompilationDiagnostics) Run(string sourceCode)
    {
        var compilation = CSharpCompilation.Create(
            "MagicOnionServerSourceGeneratorTests_TestProject",
            [CSharpSyntaxTree.ParseText(sourceCode, new CSharpParseOptions(LanguageVersion.Latest))],
            References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new MagicOnionServerSourceGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        return (driver.GetRunResult(), outputCompilation.GetDiagnostics());
    }

    public static async Task RunAndVerifyAsync(string sourceCode, [CallerFilePath] string? testFile = null, [CallerMemberName] string? testMethod = null)
    {
        var (runResult, compilationDiagnostics) = Run(sourceCode);

        // The generator must not report any errors and the generated code must compile.
        Assert.Empty(runResult.Diagnostics.Where(x => x.Severity >= DiagnosticSeverity.Warning));
        Assert.Empty(compilationDiagnostics.Where(x => x.Severity >= DiagnosticSeverity.Error));

        // Verify the generated sources against the snapshot files. (Resources/{TestClass}/{TestMethod}/{HintName})
        var testClassName = Path.GetFileNameWithoutExtension(testFile)!;
        var resourceDir = Path.Combine(Path.GetDirectoryName(testFile)!, "Resources", testClassName, testMethod!);
        var generatedSources = runResult.Results
            .SelectMany(x => x.GeneratedSources)
            .OrderBy(x => x.HintName, StringComparer.Ordinal)
            .ToArray();

        if (Environment.GetEnvironmentVariable("MO_WRITE_EXPECTED") == "1")
        {
            if (Directory.Exists(resourceDir)) Directory.Delete(resourceDir, recursive: true);
            Directory.CreateDirectory(resourceDir);
            foreach (var generatedSource in generatedSources)
            {
                await File.WriteAllTextAsync(Path.Combine(resourceDir, generatedSource.HintName), generatedSource.SourceText.ToString());
            }
        }

        Assert.True(Directory.Exists(resourceDir), $"The verified snapshot directory '{resourceDir}' does not exist. Set 'MO_WRITE_EXPECTED=1' and run the test to generate it.");

        var expectedFiles = Directory.GetFiles(resourceDir).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(expectedFiles, generatedSources.Select(x => x.HintName).ToArray());

        foreach (var generatedSource in generatedSources)
        {
            var expected = await File.ReadAllTextAsync(Path.Combine(resourceDir, generatedSource.HintName));
            Assert.Equal(expected.ReplaceLineEndings(), generatedSource.SourceText.ToString().ReplaceLineEndings());
        }
    }
}
