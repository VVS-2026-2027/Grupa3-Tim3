using System.Security.Claims;
using System.Text;
using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cvjecara_Latica.Controllers
{
    public partial class CartsController
    {
        // REFAKTORING (polazi od SubmitOrderFinal3). Ponašanje je isto, struktura je čitljivija.
        private const string FinalPaymentKeyCard = "Card";
        private const string FinalPaymentKeyDelivery = "Delivery";
        private const string FinalCardLabel = "Credit Card";
        private const string FinalCashLabel = "Cash on Delivery";
        private const string FinalEmailSubject = "Your order was successful";

        // Introduce Parameter Object: podaci narudžbe koji putuju u e-mail
        private sealed record FinalOrderInfo(
            string Name, string City, string Address, string Phone,
            DateTime DeliveryDate, PaymentType PaymentKind, double Total);

        [NonAction]
        public async Task<IActionResult> SubmitOrderFinalRefactored(
            string name,
            string city,
            string address,
            string phone,
            string paymentTypeString,
            double total,
            string? BankAccount,
            DateTime deliveryDate)
        {
            var userId = FinalGetUserId();
            var cartItems = FinalLoadCartItems(userId);

            if (cartItems.Count == 0)
            {
                ViewBag.Error = "Your cart is empty.";
                return RedirectToAction("Index");
            }

            FinalValidateCardNumber(paymentTypeString, BankAccount);

            if (!ModelState.IsValid)
                return FinalConfirmOrderView(name, city, address, phone, deliveryDate, total);

            var paymentKind = FinalMapPaymentType(paymentTypeString);
            var payment = FinalCreatePayment(address, total, paymentKind, BankAccount);
            var order = FinalCreateOrder(userId, total, deliveryDate, payment);
            _context.Payments.Add(payment);
            _context.Orders.Add(order);

            var info = new FinalOrderInfo(name, city, address, phone, deliveryDate, paymentKind, total);
            await FinalSendConfirmationEmailAsync(userId, info, cartItems);

            _context.Cart.RemoveRange(cartItems);
            await _context.SaveChangesAsync();

            _context.ProductOrders.AddRange(FinalCreateProductOrders(order.OrderID, cartItems));
            await _context.SaveChangesAsync();

            ViewBag.OrderId = order.OrderID;
            return View("OrderSuccess");
        }

        private string? FinalGetUserId() =>
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        private List<Cart> FinalLoadCartItems(string? userId) =>
            _context.Cart
                .Include(c => c.Product)
                .Where(c => c.PersonID == userId)
                .ToList();

        private void FinalValidateCardNumber(string paymentTypeString, string? bankAccount)
        {
            if (paymentTypeString == FinalPaymentKeyCard && string.IsNullOrWhiteSpace(bankAccount))
                ModelState.AddModelError("BankAccount", "Card number is required when paying by card.");
        }

        private IActionResult FinalConfirmOrderView(
            string name, string city, string address, string phone, DateTime deliveryDate, double total)
        {
            ViewBag.Name = name;
            ViewBag.City = city;
            ViewBag.Address = address;
            ViewBag.Phone = phone;
            ViewBag.DeliveryDate = deliveryDate;
            ViewBag.Total = total;
            return View("ConfirmOrder", new Payment());
        }

        private static PaymentType FinalMapPaymentType(string paymentTypeString) =>
            paymentTypeString == FinalPaymentKeyDelivery
                ? Cvjecara_Latica.Models.PaymentType.Cash
                : Cvjecara_Latica.Models.PaymentType.CreditCard;

        private static Payment FinalCreatePayment(string address, double total, PaymentType paymentKind, string? bankAccount) =>
            new()
            {
                DeliveryAddress = address,
                PayedAmount = total,
                PaymentType = paymentKind,
                BankAccount = bankAccount
            };

        private static Order FinalCreateOrder(string? userId, double total, DateTime deliveryDate, Payment payment) =>
            new()
            {
                PersonID = userId,
                purchaseDate = DateTime.Now,
                TotalAmountToPay = total,
                IsOrderSent = false,
                DeliveryDate = deliveryDate,
                Payment = payment
            };

        private async Task FinalSendConfirmationEmailAsync(string? userId, FinalOrderInfo info, List<Cart> cartItems)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return;

            await _emailService.SendEmailAsync(user.Email, FinalEmailSubject, FinalBuildEmailBody(info, cartItems));
        }

        private static string FinalBuildEmailBody(FinalOrderInfo info, List<Cart> cartItems)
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

            return $@"
            <h3>Order Confirmation</h3>
            <p><strong>Name:</strong> {info.Name}</p>
            <p><strong>City:</strong> {info.City}</p>
            <p><strong>Address:</strong> {info.Address}</p>
            <p><strong>Phone:</strong> {info.Phone}</p>
            <p><strong>Delivery Date:</strong>{info.DeliveryDate}</p>
            <p><strong>Payment Method:</strong> {FinalPaymentLabel(info.PaymentKind)}</p>
            <p><strong>Total Amount:</strong> {info.Total} USD</p>
            <p><strong>Products:</strong>{productDetails}</p>";
        }

        private static string FinalPaymentLabel(PaymentType paymentKind) =>
            paymentKind == PaymentType.CreditCard ? FinalCardLabel : FinalCashLabel;

        private static List<ProductOrder> FinalCreateProductOrders(int orderId, List<Cart> cartItems) =>
            cartItems
                .Select(item => new ProductOrder
                {
                    OrderID = orderId,
                    ProductID = item.ProductID,
                    ProductQuantity = item.ProductQuantity ?? 1
                })
                .ToList();
    }
}
