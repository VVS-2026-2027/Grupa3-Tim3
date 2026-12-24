using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Cvjecara_Latica.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Cvjecara_Latica.Tests.ErnadTest.Projekat2;

[TestClass]
public class UnclaimedOrderCheckerWhiteBoxTests
{
    private const string Adresa = "k1@test.com";
    private string _imeBaze = null!;
    private Mock<IEmailService> _email = null!;
    private ServiceProvider _servisi = null!;

    [TestInitialize]
    public void Postavi()
    {
        _imeBaze = Guid.NewGuid().ToString();
        _email = new Mock<IEmailService>();
        var s = new ServiceCollection();
        s.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(_imeBaze));
        s.AddSingleton(_email.Object);
        _servisi = s.BuildServiceProvider();
    }

    [TestCleanup]
    public void Ocisti() => _servisi.Dispose();

    private ApplicationDbContext NovaBaza()
        => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(_imeBaze).Options);

    private void Dodaj(params object[] entiteti)
    {
        using var baza = NovaBaza();
        baza.AddRange(entiteti);
        baza.SaveChanges();
    }

    private static Order Narudzba(int id, double satiKasnjenja, string osobaId = "k1")
    {
        var n = ErnadPomocnici.NovaNarudzba(id, osobaId);
        n.DeliveryDate = DateTime.Now.AddHours(-satiKasnjenja);
        return n;
    }

    private Person Korisnik()
    {
        using var baza = NovaBaza();
        return baza.Users.Single(u => u.Id == "k1");
    }

    private async Task<UnclaimedOrderChecker> PokreniJednomAsync(CancellationToken token = default)
    {
        var servis = new UnclaimedOrderChecker(_servisi);
        await servis.StartAsync(token);
        await servis.StopAsync(CancellationToken.None);
        return servis;
    }

    // White box: Loop coverage (while, 0 prolaza) + Branch coverage. Putanja P1.
    [TestMethod]
    public async Task TC01_OtkazanTokenPrijePocetka_PetljaSeNeIzvrsava()
    {
        Dodaj(ErnadPomocnici.NovaOsoba(), Narudzba(1, 72));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await PokreniJednomAsync(cts.Token);

        _email.Verify(e => e.SendReminder(It.IsAny<string>()), Times.Never());
    }

    // White box: Loop coverage (obje foreach petlje, 0 prolaza). Putanja P2.
    [TestMethod]
    public async Task TC02_PraznaBaza_NemaPorukaNiNaknade()
    {
        var servis = await PokreniJednomAsync();

        Assert.AreEqual(0, servis.UkupnaNaknada);
        _email.VerifyNoOtherCalls();
    }

    // White box: Branch coverage (catch grana). Putanja P3.
    [TestMethod]
    public async Task TC03_EmailBacaIzuzetak_KorisnikNijeDeaktiviran()
    {
        Dodaj(ErnadPomocnici.NovaOsoba(), Narudzba(1, 48));
        _email.Setup(e => e.SendReminder(It.IsAny<string>())).ThrowsAsync(new InvalidOperationException());

        await PokreniJednomAsync();

        Assert.IsFalse(Korisnik().LockoutEnabled);
    }

    // White box: Statement coverage, Loop coverage (1 prolaz), stopa > 0.5 = false. Putanja P5, P9.
    [TestMethod]
    public async Task TC04_KasniDvaDana_Naknada10PostoIDeaktivacija()
    {
        Dodaj(ErnadPomocnici.NovaOsoba(), Narudzba(1, 48));

        var servis = await PokreniJednomAsync();

        Assert.AreEqual(3.0, servis.UkupnaNaknada, 0.001);
        _email.Verify(e => e.SendDeactivationNotice(Adresa), Times.Once());
    }

    // White box: Branch coverage, stopa > 0.5 = true. Putanja P6.
    [TestMethod]
    public async Task TC05_KasniDvadesetDana_NaknadaOgranicenaNa50Posto()
    {
        Dodaj(ErnadPomocnici.NovaOsoba(), Narudzba(1, 480));

        var servis = await PokreniJednomAsync();

        Assert.AreEqual(15.0, servis.UkupnaNaknada, 0.001);
    }

    // White box: Data flow (dani -> stopa -> UkupnaNaknada), granice 0, 10 i 11 dana.
    [TestMethod]
    [DataRow(12.0, 0.0)]
    [DataRow(240.0, 15.0)]
    [DataRow(264.0, 15.0)]
    public async Task TC06_GraniceStope(double sati, double ocekivano)
    {
        Dodaj(ErnadPomocnici.NovaOsoba(), Narudzba(1, sati));

        var servis = await PokreniJednomAsync();

        Assert.AreEqual(ocekivano, servis.UkupnaNaknada, 0.001);
    }

    // White box: Loop coverage (vise prolaza) + Data flow (akumulacija UkupnaNaknada).
    [TestMethod]
    public async Task TC07_TriNarudzbe_NaknadeSeSabiraju()
    {
        Dodaj(ErnadPomocnici.NovaOsoba(), Narudzba(1, 48), Narudzba(2, 72), Narudzba(3, 12));

        var servis = await PokreniJednomAsync();

        Assert.AreEqual(7.5, servis.UkupnaNaknada, 0.001);
        _email.Verify(e => e.SendReminder(Adresa), Times.Exactly(3));
    }

    // White box: MC/DC (user != null = false). Putanja P7.
    [TestMethod]
    public async Task TC08_NarudzbaBezKorisnika_NemaDeaktivacije()
    {
        Dodaj(Narudzba(1, 72, "nepoznat"));

        await PokreniJednomAsync();

        _email.Verify(e => e.SendDeactivationNotice(It.IsAny<string>()), Times.Never());
    }

    // White box: Condition + MC/DC (user != null = true, !LockoutEnabled = false). Putanja P8.
    [TestMethod]
    public async Task TC09_VecZakljucanKorisnik_NemaDeaktivacije()
    {
        var osoba = ErnadPomocnici.NovaOsoba();
        osoba.LockoutEnabled = true;
        Dodaj(osoba, Narudzba(1, 72));

        await PokreniJednomAsync();

        _email.Verify(e => e.SendDeactivationNotice(It.IsAny<string>()), Times.Never());
    }

    // White box: Condition + MC/DC (oba uslova true). Putanja P9.
    [TestMethod]
    public async Task TC10_NezakljucanKorisnik_RacunSeZakljucava()
    {
        Dodaj(ErnadPomocnici.NovaOsoba(), Narudzba(1, 72));

        await PokreniJednomAsync();

        Assert.IsTrue(Korisnik().LockoutEnabled);
        Assert.AreEqual(DateTimeOffset.MaxValue, Korisnik().LockoutEnd);
    }

    // White box: Loop coverage (while, 2 prolaza).
    [TestMethod]
    public async Task TC11_KratakInterval_PetljaSePonavlja()
    {
        Dodaj(ErnadPomocnici.NovaOsoba(), Narudzba(1, 12));
        var drugiProlaz = new TaskCompletionSource();
        var brojac = 0;
        _email.Setup(e => e.SendReminder(It.IsAny<string>()))
            .Callback(() => { if (++brojac == 2) drugiProlaz.TrySetResult(); })
            .Returns(Task.CompletedTask);
        var servis = new UnclaimedOrderChecker(_servisi, TimeSpan.FromMilliseconds(20));

        await servis.StartAsync(CancellationToken.None);
        await drugiProlaz.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await servis.StopAsync(CancellationToken.None);

        Assert.IsTrue(brojac >= 2);
    }
}