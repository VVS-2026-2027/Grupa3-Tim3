using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Cvjecara_Latica.Controllers
{
    public partial class CartsController
    {
        // Code tuning 3 – tuning logičkih izraza: jeftinija poređenja sata se provjeravaju prije poziva
        // DateTime.Today, a zajednički podizraz (originalTotal - total) računa se samo jednom.
        [NonAction]
        public async Task<IActionResult> SubmitOrder3(string name, string city, string address, string phone, DateTime deliveryDate, string discountCode)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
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
                var stavka = stavke[i];
                int kolicina = stavka.ProductQuantity ?? 1;
                if (kolicina <= 0)
                    continue;

                total += stavka.Price * kolicina;
                ukupnoKomada += kolicina;
            }

            if (ukupnoKomada >= 10)
                total *= 0.95;

            double originalTotal = total;

            int satIsporuke = deliveryDate.Hour;
            if (satIsporuke < 9 ||
                satIsporuke >= 17 ||
                deliveryDate < DateTime.Today.AddDays(2))
            {
                ModelState.AddModelError("deliveryDate", "Delivery must be at least 2 days from today, between 09:00 and 17:00.");
                ViewBag.Total = total;
                return View("PlaceOrder");
            }

            if (!string.IsNullOrWhiteSpace(discountCode))
            {
                var discount = _context.Discounts.FirstOrDefault(d =>
                    d.DiscountCode == discountCode &&
                    !d.IsUsed &&
                    d.PersonID == userId);

                if (discount != null)
                {
                    if (discount.DiscountType == DiscountType.PercentageOff)
                    {
                        total -= total * discount.DiscountAmount / 100;
                    }
                    else
                    {
                        total -= discount.DiscountAmount;
                    }

                    if (total < 0)
                        total = 0;

                    discount.IsUsed = true;
                    _context.SaveChanges();
                    TempData["DiscountApplied"] = true;
                    TempData["OriginalTotal"] = originalTotal;
                    double usteda = originalTotal - total;
                    TempData["SavedAmount"] = usteda;

                    TempData["DiscountMessage"] = $"Promo code successfully applied! You saved\" {usteda:F2} USD.";
                }
                else
                {
                    TempData["DiscountApplied"] = false;
                    TempData["DiscountMessage"] = "The entered promo code is not valid or has already been used.";
                }
            }

            ViewBag.Total = total;
            ViewBag.Name = name;
            ViewBag.City = city;
            ViewBag.Address = address;
            ViewBag.Phone = phone;
            ViewBag.DeliveryDate = deliveryDate;
            ViewBag.DiscountCode = discountCode;

            return View("ConfirmOrder");
        }
    }
}
