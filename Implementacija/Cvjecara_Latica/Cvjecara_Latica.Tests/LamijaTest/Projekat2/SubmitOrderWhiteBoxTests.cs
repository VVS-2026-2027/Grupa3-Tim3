using System.Security.Claims;
using Cvjecara_Latica.Controllers;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Cvjecara_Latica.Services;
using Cvjecara_Latica.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace Cvjecara_Latica.Tests.LamijaTest.Projekat2
{
    [TestClass]
    [TestCategory("Projekat2-SubmitOrder")]
    public class SubmitOrderWhiteBoxTests
    {
        private const string KorisnikId = "korisnik-1";
        private const string DrugiKorisnikId = "korisnik-2";
        private const double Tolerancija = 0.001;

        private ApplicationDbContext _context = null!;
        private Mock<IEmailService> _emailMock = null!;
        private Mock<ITempDataProvider> _tempDataMock = null!;
        private CartsController _controller = null!;

        [TestInitialize]
        public void Postavi()
        {
            _context = TestDbContextFactory.Kreiraj();

            _emailMock = new Mock<IEmailService>();

            _tempDataMock = new Mock<ITempDataProvider>();
            _tempDataMock
                .Setup(p => p.LoadTempData(It.IsAny<HttpContext>()))
                .Returns(new Dictionary<string, object>());

            _controller = new CartsController(_context, _emailMock.Object);
            _controller.TempData = new TempDataDictionary(new DefaultHttpContext(), _tempDataMock.Object);
            PostaviKorisnika(Korisnik(KorisnikId));
        }

        [TestCleanup]
        public void Ocisti()
        {
            _controller.Dispose();
            _context.Dispose();
        }

        // Statement + Branch coverage, bazna putanja P1 (1-2-3-4-5-2-6-8-9-10-12-21-22):
        // jedna ispravna stavka, manje od 10 komada, validan datum, bez promo koda.
        [TestMethod]
        public async Task TC01_JednaStavkaValidanDatumBezKoda_VracaConfirmOrder()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 10);

            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(10.0, UkupnaCijena(), Tolerancija);
        }

        // Loop coverage (0 prolaza kroz petlju), bazna putanja P2 (1-2-6-8-9-10-12-21-22):
        // prazna korpa.
        [TestMethod]
        public async Task TC02_PraznaKorpa_UkupnoNula()
        {
            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(0.0, UkupnaCijena(), Tolerancija);
        }

        // Branch coverage (čvor 3, grana T), bazna putanja P3 (1-2-3-2-6-...) – neizvodljiva putanja:
        // stavka bez postojećeg proizvoda se ne uračunava u cijenu jer je Include ne vraća, pa grana 3 → T nije dostižna.
        [TestMethod]
        public async Task TC03_StavkaBezProizvoda_NeUlaziUCijenu()
        {
            _context.Cart.Add(new Cart { ProductID = 999, PersonID = KorisnikId, ProductQuantity = 2 });
            _context.SaveChanges();

            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(0.0, UkupnaCijena(), Tolerancija);
        }

        // Branch coverage (čvor 4, grana T), bazna putanja P4 (1-2-3-4-2-6-...):
        // stavka sa količinom 0 se preskače.
        [TestMethod]
        public async Task TC04_KolicinaNula_StavkaSePreskace()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 0, cijena: 10);

            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(0.0, UkupnaCijena(), Tolerancija);
        }

        // Branch coverage (čvor 6, grana T) + granična vrijednost (tačno 10 komada), bazna putanja P5 (...-6-7-8-...):
        // 10 komada dobija količinski popust od 5%.
        [TestMethod]
        public async Task TC05_TacnoDesetKomada_KolicinskiPopust()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 10, cijena: 2);

            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(19.0, UkupnaCijena(), Tolerancija);
        }

        // Branch coverage (čvor 6, grana F) + granična vrijednost (9 komada, odmah ispod praga):
        // 9 komada nema količinski popust.
        [TestMethod]
        public async Task TC06_DevetKomada_BezKolicinskogPopusta()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 9, cijena: 2);

            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(18.0, UkupnaCijena(), Tolerancija);
        }

        // MC/DC + Condition coverage (A = true, B = false, C = false), bazna putanja P6 (...-8-11-22):
        // isporuka manje od 2 dana unaprijed.
        [TestMethod]
        public async Task TC07_IsporukaZaJedanDan_VracaPlaceOrder()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 10);

            var view = await Posalji(DateTime.Today.AddDays(1).AddHours(10), "");

            Assert.AreEqual("PlaceOrder", view.ViewName);
            Assert.IsFalse(_controller.ModelState.IsValid);
            Assert.AreEqual(10.0, UkupnaCijena(), Tolerancija);
        }

        // MC/DC + Condition coverage (A = false, B = true, C = false) + granična vrijednost 08:59, bazna putanja P7 (...-8-9-11-22):
        // isporuka prije 09:00.
        [TestMethod]
        public async Task TC08_IsporukaU0859_VracaPlaceOrder()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 10);

            var view = await Posalji(DateTime.Today.AddDays(3).AddHours(8).AddMinutes(59), "");

            Assert.AreEqual("PlaceOrder", view.ViewName);
            Assert.IsFalse(_controller.ModelState.IsValid);
        }

        // MC/DC + Condition coverage (A = false, B = false, C = true) + granična vrijednost 17:00, bazna putanja P8 (...-8-9-10-11-22):
        // isporuka u 17:00.
        [TestMethod]
        public async Task TC09_IsporukaU1700_VracaPlaceOrder()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 10);

            var view = await Posalji(DateTime.Today.AddDays(3).AddHours(17), "");

            Assert.AreEqual("PlaceOrder", view.ViewName);
            Assert.IsFalse(_controller.ModelState.IsValid);
        }

        // MC/DC + Condition coverage (A = false, B = false, C = false) + granična vrijednost 09:00:
        // isporuka tačno u 09:00 je dozvoljena.
        [TestMethod]
        public async Task TC10_IsporukaU0900_VracaConfirmOrder()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 10);

            var view = await Posalji(DateTime.Today.AddDays(3).AddHours(9), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.IsTrue(_controller.ModelState.IsValid);
        }

        // Condition coverage (C = false) + granična vrijednost 16:59:
        // isporuka u 16:59 je dozvoljena.
        [TestMethod]
        public async Task TC11_IsporukaU1659_VracaConfirmOrder()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 10);

            var view = await Posalji(DateTime.Today.AddDays(3).AddHours(16).AddMinutes(59), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.IsTrue(_controller.ModelState.IsValid);
        }

        // Condition coverage (A = false) + granična vrijednost (tačno 2 dana unaprijed):
        // isporuka za tačno 2 dana je dozvoljena.
        [TestMethod]
        public async Task TC12_IsporukaZaTacnoDvaDana_VracaConfirmOrder()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 10);

            var view = await Posalji(DateTime.Today.AddDays(2).AddHours(10), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.IsTrue(_controller.ModelState.IsValid);
        }

        // Branch coverage (čvor 13, grana F), bazna putanja P9 (...-12-13-20-21-22):
        // uneseni promo kod ne postoji.
        [TestMethod]
        public async Task TC13_NepostojeciKod_PopustNijePrimijenjen()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 50);

            var view = await Posalji(ValidanDatumIsporuke(), "NEPOSTOJI");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.IsFalse((bool)_controller.TempData["DiscountApplied"]!);
            Assert.AreEqual(50.0, UkupnaCijena(), Tolerancija);
        }

        // Branch coverage (čvor 14, grana T; čvor 17, grana F), bazna putanja P10 (...-13-14-15-17-19-21-22):
        // procentualni popust od 20%.
        [TestMethod]
        public async Task TC14_ProcentualniPopust_UmanjujeCijenu()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 50);
            var popust = DodajPopust("POPUST20", KorisnikId, DiscountType.PercentageOff, 20);

            var view = await Posalji(ValidanDatumIsporuke(), "POPUST20");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(40.0, UkupnaCijena(), Tolerancija);
            Assert.IsTrue((bool)_controller.TempData["DiscountApplied"]!);
            Assert.IsTrue(popust.IsUsed);
        }

        // Branch coverage (čvor 14, grana F; čvor 17, grana F), bazna putanja P11 (...-13-14-16-17-19-21-22):
        // fiksni popust manji od cijene.
        [TestMethod]
        public async Task TC15_FiksniPopustManjiOdCijene_UmanjujeCijenu()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 50);
            var popust = DodajPopust("MINUS15", KorisnikId, DiscountType.AmountOff, 15);

            var view = await Posalji(ValidanDatumIsporuke(), "MINUS15");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(35.0, UkupnaCijena(), Tolerancija);
            Assert.IsTrue(popust.IsUsed);
        }

        // Branch coverage (čvor 17, grana T), bazna putanja P12 (...-13-14-16-17-18-19-21-22):
        // fiksni popust veći od cijene, cijena ne smije biti negativna.
        [TestMethod]
        public async Task TC16_FiksniPopustVeciOdCijene_CijenaNula()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 50);
            var popust = DodajPopust("MINUS80", KorisnikId, DiscountType.AmountOff, 80);

            var view = await Posalji(ValidanDatumIsporuke(), "MINUS80");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(0.0, UkupnaCijena(), Tolerancija);
            Assert.IsTrue(popust.IsUsed);
        }

        // Condition coverage (uslov PersonID == userId u pretrazi popusta = false):
        // promo kod koji pripada drugom korisniku se ne primjenjuje.
        [TestMethod]
        public async Task TC17_KodDrugogKorisnika_PopustNijePrimijenjen()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 50);
            var popust = DodajPopust("TUDJI", DrugiKorisnikId, DiscountType.AmountOff, 10);

            await Posalji(ValidanDatumIsporuke(), "TUDJI");

            Assert.IsFalse((bool)_controller.TempData["DiscountApplied"]!);
            Assert.AreEqual(50.0, UkupnaCijena(), Tolerancija);
            Assert.IsFalse(popust.IsUsed);
        }

        // Condition coverage (uslov !IsUsed u pretrazi popusta = false):
        // već iskorišten promo kod se ne primjenjuje ponovo.
        [TestMethod]
        public async Task TC18_VecIskoristenKod_PopustNijePrimijenjen()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 50);
            var popust = DodajPopust("ISKORISTEN", KorisnikId, DiscountType.AmountOff, 10);
            popust.IsUsed = true;
            _context.SaveChanges();

            await Posalji(ValidanDatumIsporuke(), "ISKORISTEN");

            Assert.IsFalse((bool)_controller.TempData["DiscountApplied"]!);
            Assert.AreEqual(50.0, UkupnaCijena(), Tolerancija);
        }

        // Loop coverage (2 prolaza kroz petlju):
        // dvije stavke se sabiraju.
        [TestMethod]
        public async Task TC19_DvijeStavke_CijeneSeSabiraju()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 10);
            DodajStavkuUKorpu(KorisnikId, kolicina: 2, cijena: 5);

            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(20.0, UkupnaCijena(), Tolerancija);
        }

        // Loop coverage (više prolaza kroz petlju, 15 stavki):
        // 15 stavki po 1 KM, ukupno 15 komada dobija količinski popust.
        [TestMethod]
        public async Task TC20_PetnaestStavki_KolicinskiPopust()
        {
            for (int i = 0; i < 15; i++)
                DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 1);

            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(14.25, UkupnaCijena(), Tolerancija);
        }

        // Branch coverage (ProductQuantity ?? 1, vrijednost null):
        // stavka bez unesene količine računa se kao 1 komad.
        [TestMethod]
        public async Task TC21_KolicinaNull_RacunaSeKaoJedan()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: null, cijena: 10);

            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(10.0, UkupnaCijena(), Tolerancija);
        }

        // Data flow coverage (def-use varijable total: definicija u petlji, redefinicija kod količinskog
        // i procentualnog popusta, upotreba u ViewBag.Total i TempData["SavedAmount"]):
        // 10 komada po 2 KM i promo kod od 10%.
        [TestMethod]
        public async Task TC22_KolicinskiIProcentualniPopust_TokVarijableTotal()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 10, cijena: 2);
            DodajPopust("POPUST10", KorisnikId, DiscountType.PercentageOff, 10);

            var view = await Posalji(ValidanDatumIsporuke(), "POPUST10");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(17.1, UkupnaCijena(), Tolerancija);
            Assert.AreEqual(19.0, (double)_controller.TempData["OriginalTotal"]!, Tolerancija);
            Assert.AreEqual(1.9, (double)_controller.TempData["SavedAmount"]!, Tolerancija);
        }

        // Branch coverage (operator ?. kod userId, grana null):
        // korisnik bez identifikatora nema stavki u korpi.
        [TestMethod]
        public async Task TC23_KorisnikBezId_PraznaKorpaUkupnoNula()
        {
            DodajStavkuUKorpu(KorisnikId, kolicina: 1, cijena: 10);
            PostaviKorisnika(new ClaimsIdentity(Array.Empty<Claim>(), "TestAuth"));

            var view = await Posalji(ValidanDatumIsporuke(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(0.0, UkupnaCijena(), Tolerancija);
        }

        private async Task<ViewResult> Posalji(DateTime datumIsporuke, string promoKod)
        {
            var rezultat = await _controller.SubmitOrder("Lamija", "Sarajevo", "Zmaja od Bosne 1", "061111222", datumIsporuke, promoKod);
            return (ViewResult)rezultat;
        }

        private double UkupnaCijena() => (double)_controller.ViewBag.Total;

        private static ClaimsIdentity Korisnik(string id) =>
            new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, id) }, "TestAuth");

        private void PostaviKorisnika(ClaimsIdentity identitet)
        {
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identitet) }
            };
        }

        private static DateTime ValidanDatumIsporuke() => DateTime.Today.AddDays(3).AddHours(10);

        private Product DodajProizvod(double cijena = 5.5)
        {
            var proizvod = new Product
            {
                Name = "Ruža",
                ImageUrl = "ruza.jpg",
                Price = cijena,
                Stock = 10,
                Category = "Cvijeće",
                Description = "Crvena ruža za test",
                productType = "Single",
                Color = "Crvena"
            };
            _context.Products.Add(proizvod);
            _context.SaveChanges();
            return proizvod;
        }

        private Cart DodajStavkuUKorpu(string vlasnikId, int? kolicina = 1, double cijena = 5.5)
        {
            var stavka = new Cart { Product = DodajProizvod(cijena), PersonID = vlasnikId, ProductQuantity = kolicina };
            _context.Cart.Add(stavka);
            _context.SaveChanges();
            return stavka;
        }

        private Discount DodajPopust(string kod, string vlasnikId, DiscountType tip, double iznos)
        {
            var popust = new Discount
            {
                DiscountCode = kod,
                PersonID = vlasnikId,
                DiscountType = tip,
                DiscountAmount = iznos,
                DiscountBegins = DateTime.Today
            };
            _context.Discounts.Add(popust);
            _context.SaveChanges();
            return popust;
        }
    }
}
