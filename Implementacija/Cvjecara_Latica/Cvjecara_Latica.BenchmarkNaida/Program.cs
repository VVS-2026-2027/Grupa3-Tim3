using System.Diagnostics;
using System.Globalization;
using Cvjecara_Latica.Controllers;
using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

// Mjeri vrijeme i alociranu memoriju po pozivu za VerifyCode (0), VerifyCode1-3 i VerifyCode4.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const int zagrijavanje = 100_000;
const int serija = 15;
const int pozivaPoSeriji = 100_000;

using var kontroler = NapraviKontroler();
var verzije = new (string Naziv, Func<string, Task<IActionResult>> Metoda)[]
{
    ("VerifyCode (baseline)", kontroler.VerifyCode),
    ("VerifyCode1", kontroler.VerifyCode1),
    ("VerifyCode2", kontroler.VerifyCode2),
    ("VerifyCode3", kontroler.VerifyCode3),
    ("VerifyCode4", kontroler.VerifyCode4),
};
var scenariji = new (string Naziv, string Kod)[]
{
    ("Ispravan kod", "123456"),
    ("Pogresan kod", "000000"),
    ("Neispravni znakovi (12a-4x)", "12a-4x"),
};

Console.WriteLine($".NET {Environment.Version}; {System.Runtime.InteropServices.RuntimeInformation.OSDescription}");
Console.WriteLine($"Zagrijavanje: {zagrijavanje}; mjerenje: {serija} serija x {pozivaPoSeriji} poziva; prikazan je medijan");
foreach (var (scenarij, kod) in scenariji)
{
    Console.WriteLine();
    Console.WriteLine($"| {scenarij} | us/poziv | B/poziv |");
    Console.WriteLine("| :--- | ---: | ---: |");
    foreach (var (_, metoda) in verzije) await Izvrsi(metoda, kod, zagrijavanje);

    // Verzije se mjere naizmjenično, da promjena brzine procesora utiče na sve jednako.
    var vremena = verzije.Select(_ => new double[serija]).ToArray();
    var memorija = verzije.Select(_ => new double[serija]).ToArray();
    for (int s = 0; s < serija; s++)
    {
        for (int v = 0; v < verzije.Length; v++)
        {
            kontroler.TempData["CodeGeneratedAt"] = DateTime.UtcNow; // kod ne smije isteći tokom mjerenja
            var bajtova = GC.GetAllocatedBytesForCurrentThread();
            var pocetak = Stopwatch.GetTimestamp();
            await Izvrsi(verzije[v].Metoda, kod, pozivaPoSeriji);
            vremena[v][s] = Stopwatch.GetElapsedTime(pocetak).TotalMicroseconds / pozivaPoSeriji;
            memorija[v][s] = (double)(GC.GetAllocatedBytesForCurrentThread() - bajtova) / pozivaPoSeriji;
        }
    }
    for (int v = 0; v < verzije.Length; v++)
        Console.WriteLine($"| {verzije[v].Naziv} | {Medijan(vremena[v]):F3} | {Medijan(memorija[v]):F0} |");
}

static async Task Izvrsi(Func<string, Task<IActionResult>> metoda, string kod, int broj)
{
    for (int i = 0; i < broj; i++) await metoda(kod);
}

static double Medijan(double[] vrijednosti)
{
    Array.Sort(vrijednosti);
    return vrijednosti[vrijednosti.Length / 2];
}

static HomeController NapraviKontroler()
{
    // Korisnik je već potvrđen, pa se mjeri sama metoda, a ne upis u bazu.
    var skladiste = new Skladiste(new Person { UserName = "a@b.ba", Email = "a@b.ba", EmailConfirmed = true });
    var korisnici = new UserManager<Person>(skladiste, Options.Create(new IdentityOptions()),
        new PasswordHasher<Person>(), [], [], new UpperInvariantLookupNormalizer(),
        new IdentityErrorDescriber(), null!, NullLogger<UserManager<Person>>.Instance);
    var kontroler = new HomeController(NullLogger<HomeController>.Instance, korisnici, null!, null!, null!);
    kontroler.TempData = new TempDataDictionary(new DefaultHttpContext(), new PrazanTempData());
    kontroler.TempData["VerificationCode"] = "123456";
    kontroler.TempData["UserEmail"] = "a@b.ba";
    kontroler.TempData["CodeGeneratedAt"] = DateTime.UtcNow;
    return kontroler;
}

sealed class PrazanTempData : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}

sealed class Skladiste(Person korisnik) : IUserEmailStore<Person>
{
    public Task<Person?> FindByEmailAsync(string normalizedEmail, CancellationToken ct) => Task.FromResult<Person?>(korisnik);
    public Task<IdentityResult> UpdateAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<string> GetUserIdAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<string?> GetUserNameAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<string?> GetEmailAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> GetEmailConfirmedAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<string?> GetNormalizedEmailAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<string?> GetNormalizedUserNameAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task SetNormalizedEmailAsync(Person user, string? value, CancellationToken ct) => throw new NotSupportedException();
    public Task SetNormalizedUserNameAsync(Person user, string? value, CancellationToken ct) => throw new NotSupportedException();
    public Task SetUserNameAsync(Person user, string? value, CancellationToken ct) => throw new NotSupportedException();
    public Task SetEmailAsync(Person user, string? value, CancellationToken ct) => throw new NotSupportedException();
    public Task SetEmailConfirmedAsync(Person user, bool value, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> CreateAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> DeleteAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<Person?> FindByIdAsync(string id, CancellationToken ct) => throw new NotSupportedException();
    public Task<Person?> FindByNameAsync(string name, CancellationToken ct) => throw new NotSupportedException();
    public void Dispose() { }
}