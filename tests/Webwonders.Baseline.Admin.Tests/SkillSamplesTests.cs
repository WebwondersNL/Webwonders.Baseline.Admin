using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Webwonders.Baseline.Admin.Tests;

/// <summary>
/// Compiles every ```csharp block of the agent skill against the real package, so the skill cannot
/// drift from the public API. Each block must be a complete file; the blocks are compiled together
/// with the implicit usings of a web project.
/// </summary>
public class SkillSamplesTests
{
    private const string ImplicitUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    [Fact]
    public void Skill_code_samples_compile_against_the_package()
    {
        var skill = File.ReadAllText(FindSkillFile());
        var blocks = Regex.Matches(skill, @"```csharp\r?\n(.*?)```", RegexOptions.Singleline)
            .Select(m => m.Groups[1].Value)
            .ToList();
        Assert.NotEmpty(blocks);

        var trees = blocks
            .Select((code, i) => CSharpSyntaxTree.ParseText(code, path: $"SKILL.md block {i + 1}"))
            .Append(CSharpSyntaxTree.ParseText(ImplicitUsings, path: "ImplicitUsings.cs"));

        var compilation = CSharpCompilation.Create(
            "SkillSamples",
            trees,
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var errors = compilation.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .ToList();

        Assert.True(errors.Count == 0, "SKILL.md samples do not compile:\n" + string.Join("\n", errors));
    }

    private static IEnumerable<MetadataReference> References()
    {
        // The test host loads the framework (incl. ASP.NET Core), Umbraco and the package itself.
        var trusted = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "").Split(Path.PathSeparator);
        var local = Directory.GetFiles(AppContext.BaseDirectory, "*.dll");

        return trusted.Concat(local)
            .Where(p => p.Length > 0 && File.Exists(p))
            .GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .Where(IsManagedAssembly)
            .Select(p => MetadataReference.CreateFromFile(p));
    }

    private static bool IsManagedAssembly(string path)
    {
        try
        {
            System.Reflection.AssemblyName.GetAssemblyName(path);
            return true;
        }
        catch (BadImageFormatException)
        {
            return false;
        }
    }

    private static string FindSkillFile()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "skills", "webwonders-baseline-admin", "SKILL.md");
            if (File.Exists(candidate))
                return candidate;
        }

        throw new FileNotFoundException("skills/webwonders-baseline-admin/SKILL.md not found above " + AppContext.BaseDirectory);
    }
}
