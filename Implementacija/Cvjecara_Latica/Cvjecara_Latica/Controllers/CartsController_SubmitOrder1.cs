using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Cvjecara_Latica.Controllers
{
    public partial class CartsController
    {
        // Code tuning 1 – tuning petlje: foreach zamijenjen for petljom, broj stavki izdvojen
        // izvan uslova petlje, a svojstva stavke se čitaju jednom u lokalne varijable.
        [NonAction]
        public async Task<IActionResult> SubmitOrder1(string name, string city, string address, string phone, DateTime deliveryDate, string discountCode)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var cartItems = _context.Cart
                .Include(c => c.Product)
                .Where(c => c.PersonID == userId)
                .ToList();

            double total = 0;
            int ukupnoKomada = 0;
            int brojStavki = cartItems.Count;
            for (int i = 0; i < brojStavki; i++)
            {
                var item = cartItems[i];
                var proizvod = item.Product;
                if (proizvod == null)
                    continue;

                int kolicina = item.ProductQuantity ?? 1;
                if (kolicina <= 0)
                    continue;

                total += proizvod.Price * kolicina;
                ukupnoKomada += kolicina;
            }

            if (ukupnoKomada >= 10)
                total *= 0.95;

            double originalTotal = total;

            if (deliveryDate < DateTime.Today.AddDays(2) ||
                deliveryDate.Hour < 9 ||
                deliveryDate.Hour >= 17)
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
                    TempData["SavedAmount"] = originalTotal - total;

                    TempData["DiscountMessage"] = $"Promo code successfully applied! You saved\" {(originalTotal - total):F2} USD.";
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
