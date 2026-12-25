namespace Cvjecara_Latica.Tests.NaidaTest.Projekat2;

// White-box testovi za HomeController.VerifyCode(string code).
// Brojevi čvorova odgovaraju kontrolnom grafu iz izvještaja.
[TestClass]
[TestCategory("NaidaProjekat2")]
public class VerifyCodeWhiteBoxTests : VerifyCodeTestBase
{
    // Statement i branch coverage: TempData je prazan, grane 2 -> 4 i 6 -> 9.
    [TestMethod]
    public async Task TC01_NemaPodataka_VracaGresku()
    {
        // TempData ostaje prazan.
        var rezultat = await Kontroler.VerifyCode(Kod);

        ProvjeriGresku(rezultat, PorukaNemaPodataka);
        Assert.AreEqual(0, Kontroler.ViewData["RemainingSeconds"]);
    }

    // Condition i MC/DC za A || B || C: A (storedCode == null) = T, odluka T.
    [TestMethod]
    public async Task TC02_NedostajeSacuvaniKod_VracaGresku()
    {
        PostaviPodatke(kod: null);

        var rezultat = await Kontroler.VerifyCode(Kod);

        ProvjeriGresku(rezultat, PorukaNemaPodataka);
        Assert.AreEqual(0, Kontroler.ViewData["RemainingSeconds"]);
    }

    // Condition i MC/DC za A || B || C: A = F, B (codeTime == null) = T, odluka T.
    [TestMethod]
    public async Task TC03_NedostajeVrijeme_VracaGresku()
    {
        PostaviPodatke(imaVrijeme: false);

        var rezultat = await Kontroler.VerifyCode(Kod);

        ProvjeriGresku(rezultat, PorukaNemaPodataka);
        Assert.AreEqual(0, Kontroler.ViewData["RemainingSeconds"]);
    }

    // Condition i MC/DC za A || B || C: A = F, B = F, C (email == null) = T, odluka T.
    [TestMethod]
    public async Task TC04_NedostajeEmail_VracaGresku()
    {
        PostaviPodatke(email: null);

        var rezultat = await Kontroler.VerifyCode(Kod);

        ProvjeriGresku(rezultat, PorukaNemaPodataka);
        Assert.AreEqual(0, Kontroler.ViewData["RemainingSeconds"]);
    }

    // Branch coverage: istekao kod (121 s), grana 10 -> 11.
    [TestMethod]
    public async Task TC05_KodStarijiOdDvijeMinute_VracaIstekao()
    {
        PostaviPodatke(starostSekundi: 121);

        var rezultat = await Kontroler.VerifyCode(Kod);

        ProvjeriGresku(rezultat, PorukaIstekao);
        Assert.AreEqual(0, Kontroler.ViewData["RemainingSeconds"]);
    }

    // Statement, branch i MC/DC: A || B || C = F,F,F; user != null = T, !EmailConfirmed = T.
    // Loop coverage: tipičan broj prolaza (6).
    [TestMethod]
    public async Task TC06_IspravanKod_PotvrdjujeEmail()
    {
        PostaviPodatke();
        var korisnik = DodajKorisnika(potvrdjen: false);

        var rezultat = await Kontroler.VerifyCode(Kod);

        ProvjeriUspjeh(rezultat, 1);
        Assert.IsTrue(korisnik.EmailConfirmed);
    }

    // Condition i MC/DC za user != null && !EmailConfirmed: prvi uslov F, grana 19 -> 22.
    [TestMethod]
    public async Task TC07_KorisnikNePostoji_NemaAzuriranja()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode(Kod);

        ProvjeriUspjeh(rezultat, 0);
    }

    // Condition i MC/DC za user != null && !EmailConfirmed: T,F, grana 20 -> 22.
    [TestMethod]
    public async Task TC08_KorisnikVecPotvrdjen_NemaAzuriranja()
    {
        PostaviPodatke();
        DodajKorisnika(potvrdjen: true);

        var rezultat = await Kontroler.VerifyCode(Kod);

        ProvjeriUspjeh(rezultat, 0);
    }

    // Loop coverage: 0 prolaza (prazan unos), grane 13 -> 17 i 23 -> 25.
    [TestMethod]
    public async Task TC09_PrazanKod_PetljaNulaProlaza()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode("");

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.IsNull(Kontroler.ViewData["Hint"]);
    }

    // Branch coverage: grana operatora ?? kada je code null.
    [TestMethod]
    public async Task TC10_KodNull_PetljaNulaProlaza()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode(null!);

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.IsNull(Kontroler.ViewData["Hint"]);
    }

    // Loop coverage: 1 prolaz.
    [TestMethod]
    public async Task TC11_JednaCifra_PetljaJedanProlaz()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode("1");

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.IsNull(Kontroler.ViewData["Hint"]);
    }

    // Loop coverage: 2 prolaza.
    [TestMethod]
    public async Task TC12_DvijeCifre_PetljaDvaProlaza()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode("12");

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.IsNull(Kontroler.ViewData["Hint"]);
    }

    // Loop coverage: mnogo prolaza (100), svi znakovi neispravni.
    [TestMethod]
    public async Task TC13_DugUnos_PetljaMnogoProlaza()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode(new string('x', 100));

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.AreEqual("The code contains only digits. Invalid characters: 100.", Kontroler.ViewData["Hint"]);
    }

    // Condition i MC/DC za c < '0' || c > '9': prvi uslov T, granica '/' (znak prije '0').
    [TestMethod]
    public async Task TC14_ZnakIspodNule_BrojiSeKaoNeispravan()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode("/");

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.AreEqual("The code contains only digits. Invalid characters: 1.", Kontroler.ViewData["Hint"]);
    }

    // Condition i MC/DC za c < '0' || c > '9': F,T, granica ':' (znak poslije '9').
    [TestMethod]
    public async Task TC15_ZnakIznadDevet_BrojiSeKaoNeispravan()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode(":");

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.AreEqual("The code contains only digits. Invalid characters: 1.", Kontroler.ViewData["Hint"]);
    }

    // Condition i MC/DC za c < '0' || c > '9': F,F, granice '0' i '9'.
    [TestMethod]
    public async Task TC16_GranicneCifre_NisuNeispravne()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode("09");

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.IsNull(Kontroler.ViewData["Hint"]);
    }

    // Data flow coverage: def-use lanac za invalidCharacters
    // (def = 0 -> redef u petlji -> use u uslovu > 0 -> use u ViewBag.Hint).
    [TestMethod]
    public async Task TC17_MjesovitUnos_BrojNeispravnihSeSabira()
    {
        PostaviPodatke();

        var rezultat = await Kontroler.VerifyCode("12a-4 ");

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.AreEqual("The code contains only digits. Invalid characters: 3.", Kontroler.ViewData["Hint"]);
    }

    // Data flow coverage: def-use za codeTime (def -> use u provjeri isteka -> use u RemainingSeconds).
    [TestMethod]
    public async Task TC18_PogresanKod_RacunaPreostaloVrijeme()
    {
        PostaviPodatke(starostSekundi: 50);

        var rezultat = await Kontroler.VerifyCode("000000");

        ProvjeriGresku(rezultat, PorukaPogresan);
        Assert.IsNull(Kontroler.ViewData["Hint"]);
        ProvjeriPreostalo(70);
    }

    // Branch coverage: kod star 115 s još vrijedi, grana 10 -> 12 blizu granice od 120 s.
    [TestMethod]
    public async Task TC19_KodPredIstekom_JosVrijedi()
    {
        PostaviPodatke(starostSekundi: 115);
        DodajKorisnika(potvrdjen: false);

        var rezultat = await Kontroler.VerifyCode(Kod);

        ProvjeriUspjeh(rezultat, 1);
    }
}