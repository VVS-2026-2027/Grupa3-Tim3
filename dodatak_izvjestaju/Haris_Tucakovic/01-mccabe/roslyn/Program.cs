using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeMetrics;
using Microsoft.CodeAnalysis.CSharp;

var app = args[0];
var build = Path.Combine(app, "bin/Release/net8.0");
var referenceDirectories = args.Skip(1).Append(build);
var references = referenceDirectories.SelectMany(path => Directory.EnumerateFiles(path, "*.dll"))
    .Where(path => Path.GetFileNameWithoutExtension(path) != "Cvjecara_Latica")
    .DistinctBy(Path.GetFileName)
    .Select(path => MetadataReference.CreateFromFile(path));
var sources = Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories)
    .Where(path => !Path.GetRelativePath(app, path).StartsWith("obj/") &&
        !Path.GetRelativePath(app, path).StartsWith("bin/"))
    .Append(Path.Combine(app, "obj/Release/net8.0/Cvjecara_Latica.GlobalUsings.g.cs"))
    .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), new CSharpParseOptions(LanguageVersion.CSharp12), path));
var compilation = CSharpCompilation.Create("Cvjecara_Latica", sources, references,
    new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));
var errors = compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
foreach (var error in errors.Take(8))
    Console.WriteLine(error);
if (errors.Length != 0)
    return 1;
var type = compilation.GetTypeByMetadataName("Cvjecara_Latica.Controllers.HomeController")!;
var context = new CodeMetricsAnalysisContext(compilation, CancellationToken.None);
var data = CodeAnalysisMetricData.ComputeSynchronously(type, context);
var analyzer = typeof(CodeAnalysisMetricData).Assembly;
Console.WriteLine(analyzer.FullName);
Console.WriteLine($"ControllerDepth={data.DepthOfInheritance}");
var methods = data.Children.Where(item => item.Symbol.Name.StartsWith("SearchResults", StringComparison.Ordinal) ||
    item.Symbol.Name is "ApplyPriceFilter" or "TryParseSearchPrice" or "CalculateSearchPriceStatistics");
foreach (var method in methods)
{
    Console.WriteLine(method);
    Console.WriteLine($"Coupling={method.CoupledNamedTypes.Count}; MethodDepth={method.DepthOfInheritance?.ToString() ?? "N/A"}");
}
return 0;
