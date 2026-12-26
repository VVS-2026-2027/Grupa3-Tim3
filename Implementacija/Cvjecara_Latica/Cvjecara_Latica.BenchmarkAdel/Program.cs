using System.Diagnostics;
using System.Security.Claims;
using Cvjecara_Latica.Controllers;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Cvjecara_Latica.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;

// Scenarios for SubmitOrderFinal and its tuning/refactoring variants.
// Run from repository root with dotnet run -c Release --project .\Implementacija\Cvjecara_Latica\Cvjecara_Latica.BenchmarkAdel\Cvjecara_Latica.BenchmarkAdel.csproj

const string UserId = "user-1";
const int WarmupIterations = 600;
const int MeasuredIterations = 1200;
const int Rounds = 7;
var deliveryDate = new DateTime(2027, 1, 10, 10, 0, 0);

var scenarios = new BenchmarkScenario[]
{
    new("Kartica, 1 stavka", 1, 6.0, "Card", "4111111111111111"),
    new("Kartica, 5 stavki", 5, 40.0, "Card", "4111111111111111"),
    new("Kartica, 20 stavki", 20, 310.0, "Card", "4111111111111111"),
    new("Pouzece, 5 stavki", 5, 40.0, "Delivery", null),
    new("Prazna korpa", 0, 0.0, "Card", "4111111111111111")
};

var variants = new (string Name, Func<CartsController, BenchmarkScenario, Task<IActionResult>> Call)[]
{
    ("Baseline", (c, s) => c.SubmitOrderFinal("Ime Prezime", "Sarajevo", "Main Street 5", "061111222", s.PaymentType, s.Total, s.CardNumber, deliveryDate)),
    ("T1", (c, s) => c.SubmitOrderFinal1("Ime Prezime", "Sarajevo", "Main Street 5", "061111222", s.PaymentType, s.Total, s.CardNumber, deliveryDate)),
    ("T2", (c, s) => c.SubmitOrderFinal2("Ime Prezime", "Sarajevo", "Main Street 5", "061111222", s.PaymentType, s.Total, s.CardNumber, deliveryDate)),
    ("T3", (c, s) => c.SubmitOrderFinal3("Ime Prezime", "Sarajevo", "Main Street 5", "061111222", s.PaymentType, s.Total, s.CardNumber, deliveryDate)),
    ("Refaktoring", (c, s) => c.SubmitOrderFinalRefactored("Ime Prezime", "Sarajevo", "Main Street 5", "061111222", s.PaymentType, s.Total, s.CardNumber, deliveryDate))
};

#if DEBUG
Console.WriteLine("WARNING: benchmark is running in Debug; use -c Release.");
#endif
Console.WriteLine($"Runtime: .NET {Environment.Version}; OS: {Environment.OSVersion}; logical CPUs: {Environment.ProcessorCount}");
Console.WriteLine($"Warmup: {WarmupIterations}; measured calls per round: {MeasuredIterations}; rounds: {Rounds}.");
Console.WriteLine("Each cell reports median +/- median absolute deviation (MAD) across the seven per-round averages.");
Console.WriteLine();
Console.WriteLine("Time (us/call)");
PrintHeader();

var allResults = new List<(string Scenario, MeasurementSummary[] Results)>();
foreach (var scenario in scenarios)
{
    var results = new MeasurementSummary[variants.Length];
    for (int variantIndex = 0; variantIndex < variants.Length; variantIndex++)
    {
        var variant = variants[variantIndex];
        Measure(variant.Call, scenario, WarmupIterations);
        var roundTimes = new double[Rounds];
        var roundBytes = new double[Rounds];
        for (int round = 0; round < Rounds; round++)
        {
            (roundTimes[round], roundBytes[round]) = Measure(variant.Call, scenario, MeasuredIterations);
        }
        results[variantIndex] = new MeasurementSummary(Summarize(roundTimes), Summarize(roundBytes));
    }
    allResults.Add((scenario.Name, results));
    var timeCells = results.Select(r => $"{r.Time.Median:F1} +/- {r.Time.Deviation:F1}");
    Console.WriteLine($"| {scenario.Name} | {string.Join(" | ", timeCells)} |");
}

Console.WriteLine();
Console.WriteLine("Allocated memory (B/call)");
PrintHeader();
foreach (var (scenario, results) in allResults)
{
    var allocationCells = results.Select(r => $"{r.Bytes.Median:F0} +/- {r.Bytes.Deviation:F0}");
    Console.WriteLine($"| {scenario} | {string.Join(" | ", allocationCells)} |");
}

static void PrintHeader()
{
    Console.WriteLine("| Scenario | Baseline | T1 | T2 | T3 | Refaktoring |");
    Console.WriteLine("| --- | ---: | ---: | ---: | ---: | ---: |");
}

static (double Median, double Deviation) Summarize(double[] values)
{
    var sorted = values.OrderBy(value => value).ToArray();
    int middle = sorted.Length / 2;
    double median = sorted.Length % 2 == 0
        ? (sorted[middle - 1] + sorted[middle]) / 2.0
        : sorted[middle];
    var absoluteDeviations = values.Select(value => Math.Abs(value - median)).OrderBy(value => value).ToArray();
    int deviationMiddle = absoluteDeviations.Length / 2;
    double mad = absoluteDeviations.Length % 2 == 0
        ? (absoluteDeviations[deviationMiddle - 1] + absoluteDeviations[deviationMiddle]) / 2.0
        : absoluteDeviations[deviationMiddle];
    return (median, mad);
}

static (double Microseconds, double Bytes) Measure(
    Func<CartsController, BenchmarkScenario, Task<IActionResult>> call,
    BenchmarkScenario scenario,
    int iterations)
{
    long totalTicks = 0;
    long totalBytes = 0;
    for (int i = 0; i < iterations; i++)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        Seed(options, scenario);
        var controller = CreateController(options);

        long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        call(controller, scenario).GetAwaiter().GetResult();
        long end = Stopwatch.GetTimestamp();
        long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

        totalTicks += end - start;
        totalBytes += bytesAfter - bytesBefore;
    }

    double microseconds = totalTicks * 1_000_000.0 / Stopwatch.Frequency / iterations;
    double bytes = (double)totalBytes / iterations;
    return (microseconds, bytes);
}

static void Seed(DbContextOptions<ApplicationDbContext> options, BenchmarkScenario scenario)
{
    using var context = new ApplicationDbContext(options);
    context.Users.Add(new Person { Id = UserId, UserName = "kupac@test.ba", Email = "kupac@test.ba", FirstName = "Ime", LastName = "Prezime", HomeAdress = "Main Street 5" });
    for (int i = 1; i <= scenario.ItemCount; i++)
    {
        context.Products.Add(new Product
        {
            ProductID = i, Name = $"Product {i}", ImageUrl = "x.jpg", Price = 5 + i, FlowerType = "Rose",
            Stock = 10, Category = "Flowers", Description = "Description text", productType = "Bouquet", Color = "Red"
        });
        context.Cart.Add(new Cart { CartID = i, ProductID = i, PersonID = UserId, ProductQuantity = 1 });
    }
    context.SaveChanges();
}

static CartsController CreateController(DbContextOptions<ApplicationDbContext> options)
{
    var emailService = new Mock<IEmailService>().Object;
    var controller = new CartsController(new ApplicationDbContext(options), emailService);
    var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, UserId) }, "BenchAuth");
    controller.ControllerContext = new ControllerContext
    {
        HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
    };
    return controller;
}

sealed record BenchmarkScenario(string Name, int ItemCount, double Total, string PaymentType, string? CardNumber);
sealed record MeasurementSummary((double Median, double Deviation) Time, (double Median, double Deviation) Bytes);
