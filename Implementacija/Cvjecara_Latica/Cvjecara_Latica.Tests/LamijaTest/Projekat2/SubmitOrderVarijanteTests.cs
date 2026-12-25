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
    public class SubmitOrderVarijanteTests
    {
        private const string KorisnikId = "korisnik-1";
        private const double Tolerancija = 0.001;

        private ApplicationDbContext _context = null!;
        private CartsController _controller = null!;

        [TestInitialize]
        public void Postavi()
        {
            _context = TestDbContextFactory.Kreiraj();

            var tempDataMock = new Mock<ITempDataProvider>();
            tempDataMock
                .Setup(p => p.LoadTempData(It.IsAny<HttpContext>()))
                .Returns(new Dictionary<string, object>());

            _controller = new CartsController(_context, new Mock<IEmailService>().Object);
            _controller.TempData = new TempDataDictionary(new DefaultHttpContext(), tempDataMock.Object);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, KorisnikId) }, "TestAuth"))
                }
            };
        }

        [TestCleanup]
        public void Ocisti()
        {
            _controller.Dispose();
            _context.Dispose();
        }

        // Regresijsko testiranje (bazna putanja P1) – jedna ispravna stavka, validan datum, bez promo koda.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R01_JednaStavka_IstaCijenaUSvimVerzijama(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 1, cijena: 10);

            var view = await Pozovi(verzija, ValidanDatum(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(10.0, (double)_controller.ViewBag.Total, Tolerancija);
        }

        // Regresijsko testiranje (loop coverage, 0 prolaza) – prazna korpa.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R02_PraznaKorpa_UkupnoNula(string verzija)
        {
            var view = await Pozovi(verzija, ValidanDatum(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(0.0, (double)_controller.ViewBag.Total, Tolerancija);
        }

        // Regresijsko testiranje (loop coverage, više prolaza; grane kolicina <= 0 i ProductQuantity ?? 1) –
        // stavke sa količinom 0 i null zajedno sa ispravnom stavkom.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R03_KolicinaNulaINull_IstiZbirUSvimVerzijama(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 0, cijena: 100);
            DodajStavkuUKorpu(kolicina: null, cijena: 10);
            DodajStavkuUKorpu(kolicina: 2, cijena: 5);

            var view = await Pozovi(verzija, ValidanDatum(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(20.0, (double)_controller.ViewBag.Total, Tolerancija);
        }

        // Regresijsko testiranje (granična vrijednost 10 komada) – količinski popust od 5%.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R04_DesetKomada_KolicinskiPopust(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 10, cijena: 2);

            var view = await Pozovi(verzija, ValidanDatum(), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(19.0, (double)_controller.ViewBag.Total, Tolerancija);
        }

        // Regresijsko testiranje (MC/DC, A = true) – isporuka manje od 2 dana unaprijed.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R05_PreranaIsporuka_VracaPlaceOrder(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 1, cijena: 10);

            var view = await Pozovi(verzija, DateTime.Today.AddDays(1).AddHours(10), "");

            Assert.AreEqual("PlaceOrder", view.ViewName);
            Assert.IsFalse(_controller.ModelState.IsValid);
            Assert.AreEqual(10.0, (double)_controller.ViewBag.Total, Tolerancija);
        }

        // Regresijsko testiranje (MC/DC, B = true, granična vrijednost 08:59) – isporuka prije 09:00.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R06_IsporukaU0859_VracaPlaceOrder(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 1, cijena: 10);

            var view = await Pozovi(verzija, DateTime.Today.AddDays(3).AddHours(8).AddMinutes(59), "");

            Assert.AreEqual("PlaceOrder", view.ViewName);
            Assert.IsFalse(_controller.ModelState.IsValid);
        }

        // Regresijsko testiranje (MC/DC, C = true, granična vrijednost 17:00) – isporuka u 17:00.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R07_IsporukaU1700_VracaPlaceOrder(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 1, cijena: 10);

            var view = await Pozovi(verzija, DateTime.Today.AddDays(3).AddHours(17), "");

            Assert.AreEqual("PlaceOrder", view.ViewName);
            Assert.IsFalse(_controller.ModelState.IsValid);
        }

        // Regresijsko testiranje (MC/DC, sva tri uslova false, granične vrijednosti) – tačno 2 dana unaprijed u 09:00.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R08_TacnoDvaDanaU0900_VracaConfirmOrder(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 1, cijena: 10);

            var view = await Pozovi(verzija, DateTime.Today.AddDays(2).AddHours(9), "");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.IsTrue(_controller.ModelState.IsValid);
        }

        // Regresijsko testiranje (data flow varijable total) – količinski i procentualni popust zajedno.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R09_KolicinskiIProcentualniPopust_IstiRezultat(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 10, cijena: 2);
            var popust = DodajPopust("POPUST10", DiscountType.PercentageOff, 10);

            var view = await Pozovi(verzija, ValidanDatum(), "POPUST10");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(17.1, (double)_controller.ViewBag.Total, Tolerancija);
            Assert.AreEqual(19.0, (double)_controller.TempData["OriginalTotal"]!, Tolerancija);
            Assert.AreEqual(1.9, (double)_controller.TempData["SavedAmount"]!, Tolerancija);
            Assert.IsTrue((bool)_controller.TempData["DiscountApplied"]!);
            Assert.IsTrue(popust.IsUsed);
        }

        // Regresijsko testiranje (bazna putanja P12) – fiksni popust veći od cijene daje cijenu 0.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R10_FiksniPopustVeciOdCijene_CijenaNula(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 1, cijena: 50);
            var popust = DodajPopust("MINUS80", DiscountType.AmountOff, 80);

            var view = await Pozovi(verzija, ValidanDatum(), "MINUS80");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(0.0, (double)_controller.ViewBag.Total, Tolerancija);
            Assert.IsTrue(popust.IsUsed);
        }

        // Regresijsko testiranje (bazna putanja P9) – nepostojeći promo kod se ne primjenjuje.
        [TestMethod]
        [DataRow("SubmitOrder")]
        [DataRow("SubmitOrder1")]
        [DataRow("SubmitOrder2")]
        [DataRow("SubmitOrder3")]
        [DataRow("SubmitOrder4")]
        public async Task R11_NepostojeciKod_PopustNijePrimijenjen(string verzija)
        {
            DodajStavkuUKorpu(kolicina: 1, cijena: 50);

            var view = await Pozovi(verzija, ValidanDatum(), "NEPOSTOJI");

            Assert.AreEqual("ConfirmOrder", view.ViewName);
            Assert.AreEqual(50.0, (double)_controller.ViewBag.Total, Tolerancija);
            Assert.IsFalse((bool)_controller.TempData["DiscountApplied"]!);
        }

        private async Task<ViewResult> Pozovi(string verzija, DateTime datumIsporuke, string promoKod)
        {
            var metoda = typeof(CartsController).GetMethod(verzija);
            if (metoda == null)
                Assert.Inconclusive($"Metoda {verzija} još nije implementirana.");

            var zadatak = (Task<IActionResult>)metoda!.Invoke(_controller,
                new object[] { "Lamija", "Sarajevo", "Zmaja od Bosne 1", "061111222", datumIsporuke, promoKod })!;
            return (ViewResult)await zadatak;
        }

        private static DateTime ValidanDatum() => DateTime.Today.AddDays(3).AddHours(10);

        private void DodajStavkuUKorpu(int? kolicina, double cijena)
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
            _context.Cart.Add(new Cart { Product = proizvod, PersonID = KorisnikId, ProductQuantity = kolicina });
            _context.SaveChanges();
        }

        private Discount DodajPopust(string kod, DiscountType tip, double iznos)
        {
            var popust = new Discount
            {
                DiscountCode = kod,
                PersonID = KorisnikId,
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
