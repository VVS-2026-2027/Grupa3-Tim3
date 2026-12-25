using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Cvjecara_Latica.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

BenchmarkRunner.Run<CheckerBenchmark>();

public class TihiEmail : IEmailService
{
    public Task SendEmailAsync(string toEmail, string subject, string bodyHtml) => Task.CompletedTask;
    public Task SendReminder(string toEmail) => Task.CompletedTask;
    public Task SendDeactivationNotice(string toEmail) => Task.CompletedTask;
}

// ExecuteAsync je protected, pa ga izlazemo kroz izvedenu klasu
public class Izlozeni : UnclaimedOrderChecker
{
    public Izlozeni(IServiceProvider s) : base(s) { }
    public Task Original(CancellationToken t) => ExecuteAsync(t);
}

[MemoryDiagnoser]
public class CheckerBenchmark
{
    private ServiceProvider _servisi = null!;
    private Izlozeni _servis = null!;

    [Params(100, 1000)]
    public int BrojNarudzbi;

    [GlobalSetup]
    public void Setup()
    {
        var ime = Guid.NewGuid().ToString();
        var s = new ServiceCollection();
        s.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(ime));
        s.AddSingleton<IEmailService, TihiEmail>();
        _servisi = s.BuildServiceProvider();

        using var scope = _servisi.CreateScope();
        var baza = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        for (var i = 0; i < BrojNarudzbi; i++)
        {
            // LockoutEnabled = true da podaci ostanu isti u svakom pokretanju
            baza.Users.Add(new Person
            {
                Id = "k" + i,
                UserName = "k" + i,
                Email = $"k{i}@test.com",
                FirstName = "Test",
                LastName = "Korisnik",
                HomeAdress = "Test Ulica 10",
                LockoutEnabled = true
            });
            baza.Orders.Add(new Order
            {
                OrderID = i + 1,
                PersonID = "k" + i,
                PaymentID = 1,
                TotalAmountToPay = 30,
                DeliveryDate = DateTime.Now.AddDays(-3)
            });
        }
        baza.SaveChanges();
        _servis = new Izlozeni(_servisi);
    }

    private static async Task Jednom(Func<CancellationToken, Task> metoda)
    {
        using var cts = new CancellationTokenSource();
        var zadatak = metoda(cts.Token);
        cts.Cancel();
        try { await zadatak; } catch (OperationCanceledException) { }
    }

    [Benchmark(Baseline = true)] public Task Verzija0() => Jednom(_servis.Original);
    [Benchmark] public Task Verzija1() => Jednom(_servis.ExecuteAsync1);
    [Benchmark] public Task Verzija2() => Jednom(_servis.ExecuteAsync2);
    [Benchmark] public Task Verzija3() => Jednom(_servis.ExecuteAsync3);
    [Benchmark] public Task Verzija4() => Jednom(_servis.ExecuteAsync4);
}