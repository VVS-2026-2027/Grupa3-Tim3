using Microsoft.AspNetCore.Mvc;

namespace Cvjecara_Latica.Tests.NaidaTest.Projekat2;

// Regresijski testovi: isti scenariji nad početnom metodom (0), tuning verzijama (1-3) i refaktoringom (4).
[TestClass]
[TestCategory("NaidaProjekat2")]
public class VerifyCodeVarijanteTests : VerifyCodeTestBase
{
    private Task<IActionResult> Pozovi(int verzija, string? kod) => verzija switch
    {
        0 => Kontroler.VerifyCode(kod!),
        1 => Kontroler.VerifyCode1(kod!),
        2 => Kontroler.VerifyCode2(kod!),
        3 => Kontroler.VerifyCode3(kod!),
        4 => Kontroler.VerifyCode4(kod!),
        _ => throw new ArgumentOutOfRangeException(nameof(verzija))
    };

    // Regresija: svaki od tri podatka može nedostajati.
    [TestMethod]
    [DataRow(0)] [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task NedostajePodatak_IstaGreska(int verzija)
    {
        foreach (var kljuc in new[] { "VerificationCode", "UserEmail", "CodeGeneratedAt" })
        {
            PostaviPodatke();
            Kontroler.TempData.Remove(kljuc);
            ProvjeriGresku(await Pozovi(verzija, Kod), PorukaNemaPodataka);
            Assert.AreEqual(0, Kontroler.ViewData["RemainingSeconds"]);
        }
    }

    // Regresija: istekao kod.
    [TestMethod]
    [DataRow(0)] [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task IstekaoKod_IstaGreska(int verzija)
    {
        PostaviPodatke(starostSekundi: 125);
        ProvjeriGresku(await Pozovi(verzija, Kod), PorukaIstekao);
        Assert.AreEqual(0, Kontroler.ViewData["RemainingSeconds"]);
    }

    // Regresija: ispravan kod potvrđuje email samo jednom, a podaci ostaju u TempData.
    [TestMethod]
    [DataRow(0)] [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task IspravanKod_PotvrdaIPodaciOstaju(int verzija)
    {
        PostaviPodatke();
        var korisnik = DodajKorisnika(potvrdjen: false);

        ProvjeriUspjeh(await Pozovi(verzija, Kod), 1);
        Assert.IsTrue(korisnik.EmailConfirmed);
        ProvjeriUspjeh(await Pozovi(verzija, Kod), 1);

        Kontroler.TempData.Save();
        Assert.AreEqual(Kod, Kontroler.TempData.Peek("VerificationCode"));
        Assert.AreEqual(Email, Kontroler.TempData.Peek("UserEmail"));
        Assert.IsNotNull(Kontroler.TempData.Peek("CodeGeneratedAt"));
    }

    // Regresija: nepostojeći korisnik.
    [TestMethod]
    [DataRow(0)] [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task KorisnikNePostoji_NemaAzuriranja(int verzija)
    {
        PostaviPodatke();
        ProvjeriUspjeh(await Pozovi(verzija, Kod), 0);
    }

    // Regresija: pogrešni unosi, broj neispravnih znakova i preostalo vrijeme.
    [TestMethod]
    [DataRow(0)] [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task PogresanUnos_IstaPorukaIPreracun(int verzija)
    {
        var unosi = new (string? Kod, int Neispravnih)[]
        {
            (null, 0), ("", 0), ("000000", 0), ("09", 0), ("/", 1), (":", 1), (" 123456 ", 2), ("12a-4č", 3)
        };
        foreach (var (kod, neispravnih) in unosi)
        {
            PostaviPodatke(starostSekundi: 50);
            Kontroler.ViewData.Clear();
            ProvjeriGresku(await Pozovi(verzija, kod), PorukaPogresan);
            ProvjeriPreostalo(70);
            Assert.AreEqual(
                neispravnih == 0 ? null : $"The code contains only digits. Invalid characters: {neispravnih}.",
                Kontroler.ViewData["Hint"]);
        }
    }

    // Regresija: vrijeme zapisano kao tekst se i dalje čita, a neispravan tekst baca izuzetak.
    [TestMethod]
    [DataRow(0)] [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task VrijemeKaoTekst_IstoPonasanje(int verzija)
    {
        PostaviPodatke();
        Kontroler.TempData["CodeGeneratedAt"] = DateTime.UtcNow.ToString();
        ProvjeriUspjeh(await Pozovi(verzija, Kod), 0);

        Kontroler.TempData["CodeGeneratedAt"] = "nije-datum";
        await Assert.ThrowsExactlyAsync<FormatException>(() => Pozovi(verzija, Kod));
    }
}