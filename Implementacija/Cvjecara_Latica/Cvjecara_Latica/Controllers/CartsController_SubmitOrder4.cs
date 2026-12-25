using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Cvjecara_Latica.Controllers
{
    public partial class CartsController
    {
        private const int MinDanaDoIsporuke = 2;
        private const int PocetakRadnogVremena = 9;
        private const int KrajRadnogVremena = 17;
        private const int PragKolicinskogPopusta = 10;
        private const double FaktorKolicinskogPopusta = 0.95;
        private const string PorukaNevalidanDatum = "Delivery must be at least 2 days from today, between 09:00 and 17:00.";
        private const string PorukaNevazeciKod = "The entered promo code is not valid or has already been used.";

        // Refaktoring – SubmitOrder3 razložena na manje metode sa jednom odgovornošću.
        [NonAction]
        public async Task<IActionResult> SubmitOrder4(string name, string city, string address, string phone, DateTime deliveryDate, string discountCode)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            double total = IzracunajUkupnoKorpe(userId);

            if (!JeDatumIsporukeValidan(deliveryDate))
            {
                ModelState.AddModelError("deliveryDate", PorukaNevalidanDatum);
                ViewBag.Total = total;
                return View("PlaceOrder");
            }

            if (!string.IsNullOrWhiteSpace(discountCode))
                total = PrimijeniPromoKod(discountCode, userId, total);

            PopuniPodatkeZaPotvrdu(total, name, city, address, phone, deliveryDate, discountCode);
            return View("ConfirmOrder");
        }

        private double IzracunajUkupnoKorpe(string? userId)
        {
            var stavke = _context.Cart
                .AsNoTracking()
                .Where(c => c.PersonID == userId && c.Product != null)
                .Select(c => new { c.Product.Price, c.ProductQuantity })
                .ToList();

            double total = 0;
            int ukupnoKomada = 0;
            int brojStavki = stavke.Count;
            for (int i = 0; i < brojStavki; i++)
            {
                int kolicina = stavke[i].ProductQuantity ?? 1;
                if (kolicina <= 0)
                    continue;

                total += stavke[i].Price * kolicina;
                ukupnoKomada += kolicina;
            }

            return ukupnoKomada >= PragKolicinskogPopusta ? total * FaktorKolicinskogPopusta : total;
        }

        private static bool JeDatumIsporukeValidan(DateTime datumIsporuke)
        {
            int sat = datumIsporuke.Hour;
            bool uRadnomVremenu = sat >= PocetakRadnogVremena && sat < KrajRadnogVremena;
            return uRadnomVremenu && datumIsporuke >= DateTime.Today.AddDays(MinDanaDoIsporuke);
        }

        private double PrimijeniPromoKod(string kod, string? userId, double total)
        {
            var popust = _context.Discounts.FirstOrDefault(d =>
                d.DiscountCode == kod &&
                !d.IsUsed &&
                d.PersonID == userId);

            if (popust == null)
            {
                TempData["DiscountApplied"] = false;
                TempData["DiscountMessage"] = PorukaNevazeciKod;
                return total;
            }

            double noviTotal = Math.Max(0, total - IznosPopusta(popust, total));
            double usteda = total - noviTotal;

            popust.IsUsed = true;
            _context.SaveChanges();

            TempData["DiscountApplied"] = true;
            TempData["OriginalTotal"] = total;
            TempData["SavedAmount"] = usteda;
            TempData["DiscountMessage"] = $"Promo code successfully applied! You saved\" {usteda:F2} USD.";
            return noviTotal;
        }

        private static double IznosPopusta(Discount popust, double total) =>
            popust.DiscountType == DiscountType.PercentageOff
                ? total * popust.DiscountAmount / 100
                : popust.DiscountAmount;

        private void PopuniPodatkeZaPotvrdu(double total, string name, string city, string address, string phone, DateTime deliveryDate, string discountCode)
        {
            ViewBag.Total = total;
            ViewBag.Name = name;
            ViewBag.City = city;
            ViewBag.Address = address;
            ViewBag.Phone = phone;
            ViewBag.DeliveryDate = deliveryDate;
            ViewBag.DiscountCode = discountCode;
        }
    }
}
