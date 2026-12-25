using System.Diagnostics;
using System.Globalization;
using System.Net;
using Cvjecara_Latica.Controllers;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Cvjecara_Latica.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

if (args is ["--http"])
{
    await CheckHttpAsync();
    return;
}

var version = args is [] ? "4" : args.Single();
Func<HomeController, Scenario, IActionResult> search = version switch
{
    "0" => (controller, s) => controller.SearchResults(s.Query!, s.Types!, s.Colors!, null!, s.Price!),
    "1" => (controller, s) => controller.SearchResults1(s.Query!, s.Types!, s.Colors!, null!, s.Price!),
    "2" => (controller, s) => controller.SearchResults2(s.Query!, s.Types!, s.Colors!, null!, s.Price!),
    "3" => (controller, s) => controller.SearchResults3(s.Query!, s.Types!, s.Colors!, null!, s.Price!),
    "4" => (controller, s) => controller.SearchResults4(s.Query!, s.Types!, s.Colors!, null!, s.Price!),
    _ => throw new ArgumentException("Odaberi verziju od 0 do 4 ili --http.")
};

const int warmup = 600;
const int series = 7;
const int iterations = 1200;
var red = new List<string> { "red" };
var rose = new List<string> { "rose" };
var scenarios = new[]
{
    new Scenario("Bez filtera, 16 proizvoda", 16, null, null, null, null),
    new Scenario("Bez filtera, 256 proizvoda", 256, null, null, null, null),
    new Scenario("Raspon, 16 proizvoda", 16, null, null, null, "5-20 USD"),
    new Scenario("Kombinovani filteri, 256 proizvoda", 256, "Target", rose, red, "10-20 USD"),
    new Scenario("Prazan rezultat, 16 proizvoda", 16, "Missing", null, null, null),
};

Console.WriteLine($"Runtime: {Environment.Version}; OS: {System.Runtime.InteropServices.RuntimeInformation.OSDescription}");
Console.WriteLine($"Verzija: {version}; EF Core InMemory; zagrijavanje: {warmup}; mjerenje: {series} x {iterations} poziva po scenariju");
Console.WriteLine("scenario;rezultati;serija;us/poziv;B/poziv");
foreach (var scenario in scenarios)
{
    var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(scenario.Name).Options;
    using (var seed = new ApplicationDbContext(options))
    {
        seed.Products.AddRange(Enumerable.Range(1, scenario.CatalogSize).Select(CreateProduct));
        seed.SaveChanges();
    }

    int matches = 0;
    for (int i = 0; i < warmup; i++)
    {
        matches = RunSearch(options, scenario, search);
    }

    for (int sample = 1; sample <= series; sample++)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (int i = 0; i < iterations; i++)
        {
            matches = RunSearch(options, scenario, search);
        }
        var elapsed = Stopwatch.GetElapsedTime(start);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine($"{scenario.Name};{matches};{sample};{elapsed.TotalMicroseconds / iterations:F3};{(double)allocated / iterations:F1}");
    }
}

static int RunSearch(DbContextOptions<ApplicationDbContext> options, Scenario scenario,
    Func<HomeController, Scenario, IActionResult> search)
{
    using var context = new ApplicationDbContext(options);
    using var controller = new HomeController(NullLogger<HomeController>.Instance, null!, null!, context, null!);
    var result = (ViewResult)search(controller, scenario);
    return ((List<Product>)result.Model!).Count;
}

static Product CreateProduct(int id) => new()
{
    ProductID = id,
    Name = $"Target {id}",
    Description = "Benchmark fixture",
    FlowerType = id % 2 == 0 ? "Rose" : "Lily",
    Color = id % 2 == 0 ? "Red" : "White",
    Category = "Bouquet",
    productType = "Single",
    ImageUrl = "/fixture.jpg",
    Price = 5 + id % 26,
    Stock = 10
};

static async Task CheckHttpAsync()
{
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions
    {
        ApplicationName = typeof(HomeController).Assembly.GetName().Name,
        EnvironmentName = "Development"
    });
    builder.WebHost.UseUrls("http://127.0.0.1:0");
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
    builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase("mvc-smoke"));
    builder.Services.AddIdentity<Person, IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
    builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
    builder.Services.AddControllersWithViews();
    builder.Services.AddScoped<IEmailService>(_ => new UnusedEmailService());
    await using var app = builder.Build();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Products.AddRange(CreateProduct(1), CreateProduct(2));
        db.SaveChanges();
    }

    await app.StartAsync();
    using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    await CheckPageAsync(client, "/Home/SearchResults", ["Price summary", "Target 1", "Target 2", "6.50 USD", "13.00 USD"], []);
    await CheckPageAsync(client, "/Home/SearchResults?colors=red&price=7", ["Price summary", "Target 2", "7.00 USD"], ["Target 1"]);
    await CheckPageAsync(client, "/Home/SearchResults?query=Missing", ["No products match your search criteria."], ["Price summary"]);
    for (int version = 1; version <= 4; version++)
    {
        var path = $"/Home/SearchResults{version}";
        using var response = await client.GetAsync(path);
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException($"Verzija ima javnu rutu: {path}.");
        }
        Console.WriteLine($"404 {path}");
    }
    await app.StopAsync();
}

static async Task CheckPageAsync(HttpClient client, string path, string[] expected, string[] forbidden)
{
    using var response = await client.GetAsync(path);
    response.EnsureSuccessStatusCode();
    var html = await response.Content.ReadAsStringAsync();
    if (!expected.All(html.Contains) || forbidden.Any(html.Contains))
    {
        throw new InvalidOperationException($"Neočekivan sadržaj za {path}.");
    }
    Console.WriteLine($"{(int)response.StatusCode} {path}; provjeren Razor sadržaj");
}

sealed record Scenario(string Name, int CatalogSize, string? Query, List<string>? Types, List<string>? Colors, string? Price);

sealed class UnusedEmailService : IEmailService
{
    public Task SendEmailAsync(string to, string subject, string body) => throw new NotSupportedException();
    public Task SendReminder(string email) => throw new NotSupportedException();
    public Task SendDeactivationNotice(string email) => throw new NotSupportedException();
}
