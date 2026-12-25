using System.Security.Claims;
using BenchmarkDotNet.Attributes;
using Cvjecara_Latica.Controllers;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Cvjecara_Latica.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace Cvjecara_Latica.Benchmark
{
    [MemoryDiagnoser]
    public class SubmitOrderBenchmarks
    {
        private const string KorisnikId = "korisnik-benchmark";

        [Params(100, 1000)]
        public int BrojStavki;

        private ApplicationDbContext _context = null!;
        private CartsController _controller = null!;
        private DateTime _datumIsporuke;

        [GlobalSetup]
        public void Postavi()
        {
            var opcije = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("benchmark-" + BrojStavki)
                .Options;
            _context = new ApplicationDbContext(opcije);

            for (int i = 0; i < BrojStavki; i++)
            {
                var proizvod = new Product
                {
                    Name = "Proizvod " + i,
                    ImageUrl = "slika.jpg",
                    Price = 1 + i % 20,
                    Stock = 100,
                    Category = "Cvijeće",
                    Description = "Benchmark proizvod",
                    productType = "Single",
                    Color = "Crvena"
                };
                int? kolicina = i % 10 == 0 ? null : i % 7 == 0 ? 0 : 1 + i % 3;
                _context.Cart.Add(new Cart { Product = proizvod, PersonID = KorisnikId, ProductQuantity = kolicina });
            }
            _context.SaveChanges();
            _context.ChangeTracker.Clear();

            _controller = new CartsController(_context, new PrazanEmailServis());
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, KorisnikId) }, "Benchmark"))
                }
            };
            _controller.TempData = new TempDataDictionary(new DefaultHttpContext(), new PrazanTempDataProvider());
            _datumIsporuke = DateTime.Today.AddDays(3).AddHours(10);
        }

        [GlobalCleanup]
        public void Ocisti()
        {
            _controller.Dispose();
            _context.Dispose();
        }

        [Benchmark(Baseline = true)]
        public Task<IActionResult> Original() =>
            _controller.SubmitOrder("Lamija", "Sarajevo", "Zmaja od Bosne 1", "061111222", _datumIsporuke, "");

        [Benchmark]
        public Task<IActionResult> Faza1_TuningPetlje() =>
            _controller.SubmitOrder1("Lamija", "Sarajevo", "Zmaja od Bosne 1", "061111222", _datumIsporuke, "");

        [Benchmark]
        public Task<IActionResult> Faza2_AsNoTrackingProjekcija() =>
            _controller.SubmitOrder2("Lamija", "Sarajevo", "Zmaja od Bosne 1", "061111222", _datumIsporuke, "");

        [Benchmark]
        public Task<IActionResult> Faza3_LogickiIzrazi() =>
            _controller.SubmitOrder3("Lamija", "Sarajevo", "Zmaja od Bosne 1", "061111222", _datumIsporuke, "");

        [Benchmark]
        public Task<IActionResult> Faza4_Refaktoring() =>
            _controller.SubmitOrder4("Lamija", "Sarajevo", "Zmaja od Bosne 1", "061111222", _datumIsporuke, "");

        private sealed class PrazanEmailServis : IEmailService
        {
            public Task SendEmailAsync(string toEmail, string subject, string bodyHtml) => Task.CompletedTask;
            public Task SendReminder(string toEmail) => Task.CompletedTask;
            public Task SendDeactivationNotice(string toEmail) => Task.CompletedTask;
        }

        private sealed class PrazanTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
            public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
        }
    }
}
