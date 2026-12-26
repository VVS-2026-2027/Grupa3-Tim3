using System.Security.Claims;
using Cvjecara_Latica.Controllers;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Cvjecara_Latica.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Cvjecara_Latica.Tests.AdelTest;

/// <summary>
/// White-box testovi za CartsController.SubmitOrderFinal (Projekat II, Task 2).
/// Čvorovi CFG-a: 1 ulaz | 2 D1 prazna korpa | 3 izlaz Redirect | 4 D2a Card | 5 D2b prazan broj kartice |
/// 6 AddModelError | 7 D3 ModelState | 8 izlaz ConfirmOrder | 9 D4 Delivery | 10 Cash | 11 CreditCard |
/// 12 Payment+Order+FindAsync | 13 D5 user != null | 14 productDetails | 15 D6 e-mail oznaka | 16 "Credit Card" |
/// 17 "Cash on Delivery" | 18 SendEmailAsync | 19 RemoveRange+Save | 20 D7 foreach | 21 tijelo petlje | 22 izlaz OrderSuccess
/// </summary>
[TestClass]
[TestCategory("WhiteBox-SubmitOrderFinal")]
public class SubmitOrderFinalWhiteBoxTests
{
    private const string UserId = "user-1";
    private const string UserEmail = "kupac@test.ba";
    private const string EmailSubject = "Your order was successful";
    private static readonly DateTime DeliveryDate = new(2027, 1, 10, 10, 0, 0);

    private DbContextOptions<ApplicationDbContext> _options = null!;
    private Mock<IEmailService> _emailMock = null!;

    [TestInitialize]
    public void Postavi()
    {
        _options = TestDb.NewOptions();
        _emailMock = new Mock<IEmailService>();
    }

    // ---------- pomoćne metode (bez logike testa) ----------

    private CartsController CreateController()
    {
        var controller = new CartsController(new ApplicationDbContext(_options), _emailMock.Object);
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, UserId) }, "TestAuth");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }

    // Person ima obavezna polja FirstName, LastName i HomeAdress
    private void SeedUser() =>
        TestDb.Seed(_options, new Person { Id = UserId, UserName = UserEmail, Email = UserEmail, FirstName = "Ime", LastName = "Prezime", HomeAdress = "Main Street 5" });

    private void SeedCart(params int?[] quantities)
    {
        for (int i = 0; i < quantities.Length; i++)
        {
            TestDb.Seed(_options,
                TestEntities.NewProduct(i + 1),
                new Cart { CartID = i + 1, ProductID = i + 1, PersonID = UserId, ProductQuantity = quantities[i] });
        }
    }

    private static Task<IActionResult> Submit(CartsController controller, string? paymentType, string? bankAccount = null, double total = 50.0) =>
        controller.SubmitOrderFinal("Ime Prezime", "Sarajevo", "Main Street 5", "061111222", paymentType!, total, bankAccount, DeliveryDate);

    private ApplicationDbContext OpenVerificationContext() => new(_options);

    private void VerifyEmailSent(string bodyPart) =>
        _emailMock.Verify(e => e.SendEmailAsync(UserEmail, EmailSubject, It.Is<string>(body => body.Contains(bodyPart))), Times.Once());

    private void VerifyNoEmailSent() =>
        _emailMock.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());

    // =====================================================================
    // IZLAZI BEZ SNIMANJA (P1-P4)
    // =====================================================================

    // White-box: Statement + Branch coverage (D1 = true) + Path coverage P1.
    // Slučaj: prazna korpa. Putanja: 1 -> 2 -> 3
    [TestMethod]
    public async Task SubmitOrderFinal_EmptyCart_RedirectsToIndexAndSavesNothing()
    {
        // Arrange
        SeedUser();
        var controller = CreateController();

        // Act
        var result = await Submit(controller, "Delivery");

        // Assert
        Assert.IsInstanceOfType<RedirectToActionResult>(result);
        Assert.AreEqual("Index", ((RedirectToActionResult)result).ActionName);
        using var verify = OpenVerificationContext();
        Assert.IsEmpty(verify.Payments);
        Assert.IsEmpty(verify.Orders);
        VerifyNoEmailSent();
    }

    // White-box: Statement + Branch (D2 = true, D3 = true) + Condition (A=T, B=T) + MC/DC (par za A i za B) + Path P2.
    // Slučaj: plaćanje karticom, broj kartice null / prazan / samo razmaci. Putanja: 1 -> 2 -> 4 -> 5 -> 6 -> 7 -> 8
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public async Task SubmitOrderFinal_CardWithoutCardNumber_ReturnsConfirmOrderViewWithError(string? bankAccount)
    {
        // Arrange
        SeedUser();
        SeedCart(1);
        var controller = CreateController();

        // Act
        var result = await Submit(controller, "Card", bankAccount);

        // Assert
        Assert.IsInstanceOfType<ViewResult>(result);
        var view = (ViewResult)result;
        Assert.AreEqual("ConfirmOrder", view.ViewName);
        Assert.IsInstanceOfType<Payment>(view.Model);
        Assert.IsTrue(controller.ModelState.ContainsKey("BankAccount"));
        using var verify = OpenVerificationContext();
        Assert.IsEmpty(verify.Payments);
        VerifyNoEmailSent();
    }

    // White-box: Branch coverage (D2b = false, D3 = true) + Path P3.
    // Slučaj: kartica s brojem, ali ModelState već ima grešku (npr. loš datum). Putanja: 1 -> 2 -> 4 -> 5 -> 7 -> 8
    [TestMethod]
    public async Task SubmitOrderFinal_CardWithNumberButInvalidModelState_ReturnsConfirmOrderView()
    {
        // Arrange
        SeedUser();
        SeedCart(1);
        var controller = CreateController();
        controller.ModelState.AddModelError("deliveryDate", "Invalid delivery date.");

        // Act
        var result = await Submit(controller, "Card", "4111111111111111", total: 50.0);

        // Assert
        Assert.IsInstanceOfType<ViewResult>(result);
        var view = (ViewResult)result;
        Assert.AreEqual("ConfirmOrder", view.ViewName);
        Assert.AreEqual(50.0, (double)view.ViewData["Total"]!);
        using var verify = OpenVerificationContext();
        Assert.IsEmpty(verify.Payments);
    }

    // White-box: Branch coverage (D2a = false, D3 = true) + Path P4.
    // Slučaj: plaćanje pri dostavi, ModelState nevalidan. Putanja: 1 -> 2 -> 4 -> 7 -> 8
    [TestMethod]
    public async Task SubmitOrderFinal_DeliveryWithInvalidModelState_ReturnsConfirmOrderViewWithFormData()
    {
        // Arrange
        SeedUser();
        SeedCart(1);
        var controller = CreateController();
        controller.ModelState.AddModelError("deliveryDate", "Invalid delivery date.");

        // Act
        var result = await Submit(controller, "Delivery");

        // Assert
        Assert.IsInstanceOfType<ViewResult>(result);
        var view = (ViewResult)result;
        Assert.AreEqual("ConfirmOrder", view.ViewName);
        Assert.AreEqual("Sarajevo", view.ViewData["City"]);
        Assert.AreEqual(DeliveryDate, view.ViewData["DeliveryDate"]);
        VerifyNoEmailSent();
    }

    // =====================================================================
    // USPJEŠNE PUTANJE (P5-P10)
    // =====================================================================

    // White-box: Statement + Branch (D4 true, D5 true, D6 false, D7 true/false) + MC/DC (A=F, B=T/ne evaluira se)
    //            + Data flow (selectedPaymentType def=10 -> use 12, 15; total -> Payment, Order, e-mail) + Path P5.
    // Slučaj: plaćanje pri dostavi, korisnik postoji, 1 stavka. Putanja: 1-2-4-7-9-10-12-13-14-15-17-18-19-20-21-20-22
    [TestMethod]
    public async Task SubmitOrderFinal_DeliveryWithExistingUser_CreatesCashPaymentOrderAndSendsEmail()
    {
        // Arrange
        SeedUser();
        SeedCart(2);
        var controller = CreateController();

        // Act
        var result = await Submit(controller, "Delivery", total: 73.5);

        // Assert
        Assert.IsInstanceOfType<ViewResult>(result);
        Assert.AreEqual("OrderSuccess", ((ViewResult)result).ViewName);
        using var verify = OpenVerificationContext();
        var payment = verify.Payments.Single();
        Assert.AreEqual(PaymentType.Cash, payment.PaymentType);
        Assert.AreEqual(73.5, payment.PayedAmount);
        Assert.IsNull(payment.BankAccount);
        var order = verify.Orders.Single();
        Assert.AreEqual(73.5, order.TotalAmountToPay);
        Assert.AreEqual(UserId, order.PersonID);
        Assert.AreEqual(payment.PaymentID, order.PaymentID);
        Assert.IsEmpty(verify.Cart);
        Assert.AreEqual(2, verify.ProductOrders.Single().ProductQuantity);
        VerifyEmailSent("Cash on Delivery");
    }

    // White-box: Branch coverage (D5 = false) + Path P6.
    // Slučaj: plaćanje pri dostavi, korisnik ne postoji u tabeli Users. Putanja: 1-2-4-7-9-10-12-13-19-20-21-20-22
    [TestMethod]
    public async Task SubmitOrderFinal_DeliveryWithoutUser_CreatesOrderButSendsNoEmail()
    {
        // Arrange
        SeedCart(1);
        var controller = CreateController();

        // Act
        var result = await Submit(controller, "Delivery");

        // Assert
        Assert.AreEqual("OrderSuccess", ((ViewResult)result).ViewName);
        using var verify = OpenVerificationContext();
        Assert.AreEqual(1, verify.Orders.Count());
        VerifyNoEmailSent();
    }

    // White-box: Branch (D4 = false bez prethodne provjere kartice) + Path P7.
    // Slučaj: nepoznata/neispravna vrsta plaćanja (Online, "card" malim slovima, null) se tretira kao kartica
    //         i zaobilazi provjeru broja kartice (ponašanje postojećeg koda). Putanja: 1-2-4-7-9-11-12-13-14-15-16-18-19-20-21-20-22
    [TestMethod]
    [DataRow("Online")]
    [DataRow("card")]
    [DataRow(null)]
    public async Task SubmitOrderFinal_UnknownPaymentType_IsTreatedAsCreditCard(string? paymentType)
    {
        // Arrange
        SeedUser();
        SeedCart(1);
        var controller = CreateController();

        // Act
        var result = await Submit(controller, paymentType);

        // Assert
        Assert.AreEqual("OrderSuccess", ((ViewResult)result).ViewName);
        using var verify = OpenVerificationContext();
        var payment = verify.Payments.Single();
        Assert.AreEqual(PaymentType.CreditCard, payment.PaymentType);
        Assert.IsNull(payment.BankAccount);
        VerifyEmailSent("Credit Card");
    }

    // White-box: Path P8 (D4 = false, D5 = false).
    // Slučaj: nepoznata vrsta plaćanja i korisnik ne postoji. Putanja: 1-2-4-7-9-11-12-13-19-20-21-20-22
    [TestMethod]
    public async Task SubmitOrderFinal_UnknownPaymentTypeWithoutUser_CreatesCreditCardPaymentWithoutEmail()
    {
        // Arrange
        SeedCart(1);
        var controller = CreateController();

        // Act
        var result = await Submit(controller, "Online");

        // Assert
        Assert.AreEqual("OrderSuccess", ((ViewResult)result).ViewName);
        using var verify = OpenVerificationContext();
        Assert.AreEqual(PaymentType.CreditCard, verify.Payments.Single().PaymentType);
        VerifyNoEmailSent();
    }

    // White-box: Branch (D2 = true/false, D6 = true) + Condition (A=T, B=F) + MC/DC (par za B) + Loop (više iteracija)
    //            + Data flow (BankAccount, selectedPaymentType def=11) + Path P9.
    // Slučaj: kartica s brojem, korisnik postoji, 2 stavke. Putanja: 1-2-4-5-7-9-11-12-13-14-15-16-18-19-20-21-20-21-20-22
    [TestMethod]
    public async Task SubmitOrderFinal_CardWithNumberAndExistingUser_CreatesCreditCardPaymentAndSendsEmail()
    {
        // Arrange
        SeedUser();
        SeedCart(1, 1);
        var controller = CreateController();

        // Act
        var result = await Submit(controller, "Card", "4111111111111111");

        // Assert
        Assert.AreEqual("OrderSuccess", ((ViewResult)result).ViewName);
        using var verify = OpenVerificationContext();
        var payment = verify.Payments.Single();
        Assert.AreEqual(PaymentType.CreditCard, payment.PaymentType);
        Assert.AreEqual("4111111111111111", payment.BankAccount);
        Assert.AreEqual(2, verify.ProductOrders.Count());
        VerifyEmailSent("Credit Card");
    }

    // White-box: Path P10 (kartica, D5 = false).
    // Slučaj: kartica s brojem, korisnik ne postoji. Putanja: 1-2-4-5-7-9-11-12-13-19-20-21-20-22
    [TestMethod]
    public async Task SubmitOrderFinal_CardWithNumberWithoutUser_CreatesPaymentWithoutEmail()
    {
        // Arrange
        SeedCart(1);
        var controller = CreateController();

        // Act
        var result = await Submit(controller, "Card", "4111111111111111");

        // Assert
        Assert.AreEqual("OrderSuccess", ((ViewResult)result).ViewName);
        using var verify = OpenVerificationContext();
        Assert.AreEqual("4111111111111111", verify.Payments.Single().BankAccount);
        VerifyNoEmailSent();
    }

    // =====================================================================
    // PETLJA I TOK PODATAKA
    // =====================================================================

    // White-box: Loop coverage. 0 iteracija nije izvodivo (D1 garantira bar jednu stavku),
    //            testiraju se 1, 2 i više (5) iteracija. Putanja: ... 19 -> 20 -> (21 -> 20) x n -> 22
    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(5)]
    public async Task SubmitOrderFinal_CartWithNItems_CreatesOneProductOrderPerItem(int itemCount)
    {
        // Arrange
        SeedUser();
        SeedCart(Enumerable.Repeat<int?>(1, itemCount).ToArray());
        var controller = CreateController();

        // Act
        await Submit(controller, "Delivery");

        // Assert
        using var verify = OpenVerificationContext();
        Assert.AreEqual(itemCount, verify.ProductOrders.Count());
    }

    // White-box: Data flow (def ProductQuantity -> c-use u operatoru "?? 1" na čvoru 21).
    // Slučaj: količina stavke je null, u ProductOrder se upisuje 1.
    [TestMethod]
    public async Task SubmitOrderFinal_NullQuantity_StoresQuantityOne()
    {
        // Arrange
        SeedUser();
        SeedCart((int?)null);
        var controller = CreateController();

        // Act
        await Submit(controller, "Delivery");

        // Assert
        using var verify = OpenVerificationContext();
        Assert.AreEqual(1, verify.ProductOrders.Single().ProductQuantity);
    }

    // White-box: Data flow (def userId na čvoru 1 -> p-use u Where filteru).
    // Slučaj: stavke korpe drugog korisnika se ne diraju.
    [TestMethod]
    public async Task SubmitOrderFinal_OtherUsersCartItems_AreNotRemoved()
    {
        // Arrange
        SeedUser();
        SeedCart(1);
        TestDb.Seed(_options,
            TestEntities.NewProduct(99),
            new Cart { CartID = 99, ProductID = 99, PersonID = "user-2", ProductQuantity = 1 });
        var controller = CreateController();

        // Act
        await Submit(controller, "Delivery");

        // Assert
        using var verify = OpenVerificationContext();
        Assert.AreEqual("user-2", verify.Cart.Single().PersonID);
        Assert.AreEqual(1, verify.ProductOrders.Count());
    }
}
