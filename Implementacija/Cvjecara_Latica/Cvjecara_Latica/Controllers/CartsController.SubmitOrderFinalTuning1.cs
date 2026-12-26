using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cvjecara_Latica.Controllers
{
    public partial class CartsController
    {
        // CODE TUNING 1: smanjenje broja upisa u bazu (batching / redukcija I/O).
        // Payment i Order se snimaju u ISTOM SaveChangesAsync pozivu: umjesto order.PaymentID = payment.PaymentID
        // koristi se navigaciono svojstvo order.Payment, a EF sam popuni vanjski ključ pri snimanju.
        // Rezultat: 2 SaveChangesAsync poziva umjesto 3.
        [NonAction]
        public async Task<IActionResult> SubmitOrderFinal1(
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

            if (!cartItems.Any())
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
            // (uklonjen prvi SaveChangesAsync)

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
                var productDetails = string.Join("<br/>", cartItems.Select(ci =>
                    $"- {ci.Product.Name} x {ci.ProductQuantity} = {ci.Product.Price * ci.ProductQuantity} USD"));

                var emailBody = $@"
            <h3>Order Confirmation</h3>
            <p><strong>Name:</strong> {name}</p>
            <p><strong>City:</strong> {city}</p>
            <p><strong>Address:</strong> {address}</p>
            <p><strong>Phone:</strong> {phone}</p>
            <p><strong>Delivery Date:</strong>{deliveryDate}</p>
            <p><strong>Payment Method:</strong> {(selectedPaymentType == PaymentType.CreditCard ? "Credit Card" : "Cash on Delivery")}</p>
            <p><strong>Total Amount:</strong> {total} USD</p>
            <p><strong>Products:</strong><br/>{productDetails}</p>";

                await _emailService.SendEmailAsync(user.Email, "Your order was successful", emailBody);
            }

            _context.Cart.RemoveRange(cartItems);
            await _context.SaveChangesAsync(); // snima Payment + Order + brisanje korpe odjednom

            foreach (var item in cartItems)
            {
                var productOrder = new ProductOrder
                {
                    OrderID = order.OrderID,
                    ProductID = item.ProductID,
                    ProductQuantity = item.ProductQuantity ?? 1
                };
                _context.ProductOrders.Add(productOrder);
            }
            await _context.SaveChangesAsync();
            ViewBag.OrderId = order.OrderID;
            return View("OrderSuccess");
        }
    }
}
