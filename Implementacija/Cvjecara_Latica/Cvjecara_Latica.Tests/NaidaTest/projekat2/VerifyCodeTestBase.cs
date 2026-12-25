using Cvjecara_Latica.Controllers;
using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Cvjecara_Latica.Tests.NaidaTest.Projekat2;

// Zajednička priprema: kontroler sa pravim UserManager-om i lažnim skladištem korisnika u memoriji.
public abstract class VerifyCodeTestBase
{
    protected const string Kod = "123456";
    protected const string Email = "naida@example.com";
    protected const string PorukaNemaPodataka = "Code has expired. Please register again.";
    protected const string PorukaIstekao = "Code expired. Please request a new one.";
    protected const string PorukaPogresan = "The code you entered is incorrect.";

    private protected LaznoSkladiste Skladiste = null!;
    private protected HomeController Kontroler = null!;

    [TestInitialize]
    public void Pripremi()
    {
        Skladiste = new LaznoSkladiste();
        var korisnici = new UserManager<Person>(Skladiste, Options.Create(new IdentityOptions()),
            new PasswordHasher<Person>(), [], [], new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(), null!, NullLogger<UserManager<Person>>.Instance);
        // VerifyCode ne koristi SignInManager, bazu ni email servis.
        Kontroler = new HomeController(NullLogger<HomeController>.Instance, korisnici, null!, null!, null!);
        Kontroler.TempData = new TempDataDictionary(new DefaultHttpContext(), new PrazanTempData());
    }

    [TestCleanup]
    public void Ocisti() => Kontroler.Dispose();

    protected void PostaviPodatke(int starostSekundi = 0, string? kod = Kod, string? email = Email, bool imaVrijeme = true)
    {
        if (kod != null) Kontroler.TempData["VerificationCode"] = kod;
        if (email != null) Kontroler.TempData["UserEmail"] = email;
        if (imaVrijeme) Kontroler.TempData["CodeGeneratedAt"] = DateTime.UtcNow.AddSeconds(-starostSekundi);
    }

    protected Person DodajKorisnika(bool potvrdjen)
    {
        Skladiste.Korisnik = new Person { UserName = Email, Email = Email, EmailConfirmed = potvrdjen };
        return Skladiste.Korisnik;
    }

    protected void ProvjeriGresku(IActionResult rezultat, string poruka)
    {
        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsNull(((ViewResult)rezultat).ViewName);
        Assert.AreEqual(poruka, Kontroler.ViewData["Error"]);
        Assert.AreEqual(0, Skladiste.BrojAzuriranja);
    }

    protected void ProvjeriUspjeh(IActionResult rezultat, int ocekivanoAzuriranja)
    {
        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.AreEqual("VerificationSuccess", ((ViewResult)rezultat).ViewName);
        Assert.IsNull(Kontroler.ViewData["Error"]);
        Assert.AreEqual(ocekivanoAzuriranja, Skladiste.BrojAzuriranja);
    }

    // Dvije sekunde tolerancije, jer metoda sama čita sat.
    protected void ProvjeriPreostalo(int ocekivano)
    {
        var preostalo = (int)Kontroler.ViewData["RemainingSeconds"]!;
        Assert.IsTrue(preostalo <= ocekivano && preostalo >= ocekivano - 2,
            $"Očekivano oko {ocekivano}, dobijeno {preostalo}.");
    }

    private sealed class PrazanTempData : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}

internal sealed class LaznoSkladiste : IUserEmailStore<Person>
{
    public Person? Korisnik;
    public int BrojAzuriranja;

    public Task<Person?> FindByEmailAsync(string normalizedEmail, CancellationToken ct) =>
        Task.FromResult(Korisnik?.Email?.ToUpperInvariant() == normalizedEmail ? Korisnik : null);

    public Task<IdentityResult> UpdateAsync(Person user, CancellationToken ct)
    {
        BrojAzuriranja++;
        return Task.FromResult(IdentityResult.Success);
    }

    public Task<string> GetUserIdAsync(Person user, CancellationToken ct) => Task.FromResult(user.Id);
    public Task<string?> GetUserNameAsync(Person user, CancellationToken ct) => Task.FromResult(user.UserName);
    public Task<string?> GetEmailAsync(Person user, CancellationToken ct) => Task.FromResult(user.Email);
    public Task<bool> GetEmailConfirmedAsync(Person user, CancellationToken ct) => Task.FromResult(user.EmailConfirmed);
    public Task<string?> GetNormalizedEmailAsync(Person user, CancellationToken ct) => Task.FromResult(user.NormalizedEmail);
    public Task<string?> GetNormalizedUserNameAsync(Person user, CancellationToken ct) => Task.FromResult(user.NormalizedUserName);
    public Task SetNormalizedEmailAsync(Person user, string? value, CancellationToken ct) { user.NormalizedEmail = value; return Task.CompletedTask; }
    public Task SetNormalizedUserNameAsync(Person user, string? value, CancellationToken ct) { user.NormalizedUserName = value; return Task.CompletedTask; }

    // Metode koje VerifyCode ne koristi.
    public Task SetUserNameAsync(Person user, string? value, CancellationToken ct) => throw new NotSupportedException();
    public Task SetEmailAsync(Person user, string? value, CancellationToken ct) => throw new NotSupportedException();
    public Task SetEmailConfirmedAsync(Person user, bool value, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> CreateAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<IdentityResult> DeleteAsync(Person user, CancellationToken ct) => throw new NotSupportedException();
    public Task<Person?> FindByIdAsync(string id, CancellationToken ct) => throw new NotSupportedException();
    public Task<Person?> FindByNameAsync(string name, CancellationToken ct) => throw new NotSupportedException();
    public void Dispose() { }
}