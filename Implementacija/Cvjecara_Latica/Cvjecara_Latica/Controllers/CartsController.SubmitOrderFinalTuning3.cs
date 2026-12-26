using System.Text;
using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cvjecara_Latica.Controllers
{
    public partial class CartsController
    {
        // CODE TUNING 3 (nadograđuje SubmitOrderFinal2):
        //  a) izvlačenje invarijanti iz petlje: order.OrderID se čita jednom (orderId),
        //  b) ProductOrder objekti se skupe u listu unaprijed dimenzioniranu na cartItems.Count,
        //     pa se dodaju jednim AddRange umjesto n poziva Add (manje poziva prema DbSet-u; stvarni efekat
        //     na vrijeme i memoriju se ne pretpostavlja nego mjeri u projektu Cvjecara_Latica.BenchmarkAdel).
        [NonAction]
        public async Task<IActionResult> SubmitOrderFinal3(
            string name,
            string city,
            string address,
            string phone,
            string paymentTypeString,
            double total,
            string? BankAccount,
            DateTime deliveryDate)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            var cartItems = _context.Cart
                .Include(c => c.Product)
                .Where(c => c.PersonID == userId)
                .ToList();

            if (cartItems.Count == 0)
            {
                ViewBag.Error = "Your cart is empty.";
                return RedirectToAction("Index");
            }

            if (paymentTypeString == "Card" && string.IsNullOrWhiteSpace(BankAccount))
            {
                ModelState.AddModelError("BankAccount", "Card number is required when paying by card.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Name = name;
                ViewBag.City = city;
                ViewBag.Address = address;
                ViewBag.Phone = phone;
                ViewBag.DeliveryDate = deliveryDate;
                ViewBag.Total = total;
                return View("ConfirmOrder", new Payment());
            }

            var selectedPaymentType = paymentTypeString == "Delivery"
                ? Cvjecara_Latica.Models.PaymentType.Cash
                : Cvjecara_Latica.Models.PaymentType.CreditCard;

            var payment = new Payment
            {
                DeliveryAddress = address,
                PayedAmount = total,
                PaymentType = selectedPaymentType,
                BankAccount = BankAccount?.ToString()
            };

            _context.Payments.Add(payment);

            var order = new Order
            {
                PersonID = userId,
                purchaseDate = DateTime.Now,
                TotalAmountToPay = total,
                IsOrderSent = false,
                DeliveryDate = deliveryDate,
                Payment = payment
            };

            _context.Orders.Add(order);

            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                var productDetails = new StringBuilder();
                foreach (var ci in cartItems)
                {
                    productDetails
                        .Append("<br/>- ").Append(ci.Product.Name)
                        .Append(" x ").Append(ci.ProductQuantity)
                        .Append(" = ").Append(ci.Product.Price * ci.ProductQuantity)
                        .Append(" USD");
                }

                var emailBody = $@"
            <h3>Order Confirmation</h3>
            <p><strong>Name:</strong> {name}</p>
            <p><strong>City:</strong> {city}</p>
            <p><strong>Address:</strong> {address}</p>
            <p><strong>Phone:</strong> {phone}</p>
            <p><strong>Delivery Date:</strong>{deliveryDate}</p>
            <p><strong>Payment Method:</strong> {(selectedPaymentType == PaymentType.CreditCard ? "Credit Card" : "Cash on Delivery")}</p>
            <p><strong>Total Amount:</strong> {total} USD</p>
            <p><strong>Products:</strong>{productDetails}</p>";

                await _emailService.SendEmailAsync(user.Email, "Your order was successful", emailBody);
            }

            _context.Cart.RemoveRange(cartItems);
            await _context.SaveChangesAsync();

            var orderId = order.OrderID;
            var productOrders = new List<ProductOrder>(cartItems.Count);
            foreach (var item in cartItems)
            {
                productOrders.Add(new ProductOrder
                {
                    OrderID = orderId,
                    ProductID = item.ProductID,
                    ProductQuantity = item.ProductQuantity ?? 1
                });
            }
            _context.ProductOrders.AddRange(productOrders);
            await _context.SaveChangesAsync();
            ViewBag.OrderId = order.OrderID;
            return View("OrderSuccess");
        }
    }
}
