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
/// Dokaz da code tuning i refaktoring nisu promijenili ponašanje: isti scenariji se izvršavaju nad originalom
/// i nad svakom varijantom koja trenutno postoji u kodu (pronalaze se refleksijom, pa se fajl može commitati
/// odmah, a varijante se uključuju same čim se dodaju).
/// </summary>
[TestClass]
[TestCategory("WhiteBox-SubmitOrderFinal-Varijante")]
public class SubmitOrderFinalVariantsTests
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

    public static IEnumerable<object[]> ExistingVariants()
    {
        foreach (var name in new[] { "SubmitOrderFinal", "SubmitOrderFinal1", "SubmitOrderFinal2", "SubmitOrderFinal3", "SubmitOrderFinalRefactored" })
        {
            if (typeof(CartsController).GetMethod(name) != null)
                yield return new object[] { name };
        }
    }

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

    private void SeedUser() =>
        TestDb.Seed(_options, new Person { Id = UserId, UserName = UserEmail, Email = UserEmail, FirstName = "Ime", LastName = "Prezime", HomeAdress = "Main Street 5" });

    private void SeedCart(int itemCount)
    {
        for (int i = 1; i <= itemCount; i++)
        {
            TestDb.Seed(_options,
                TestEntities.NewProduct(i),
                new Cart { CartID = i, ProductID = i, PersonID = UserId, ProductQuantity = 1 });
        }
    }

    private static async Task<IActionResult> Invoke(CartsController controller, string methodName, string paymentType, string? bankAccount)
    {
        var method = typeof(CartsController).GetMethod(methodName)!;
        var task = (Task<IActionResult>)method.Invoke(controller,
            new object?[] { "Ime Prezime", "Sarajevo", "Main Street 5", "061111222", paymentType, 73.5, bankAccount, DeliveryDate })!;
        return await task;
    }

    // White-box (regresija/ekvivalencija): original i varijante 1-3 i Refactored moraju dati isti ishod na putanji P9
    // (kartica s brojem, korisnik postoji, 2 stavke, petlja s vise iteracija). Putanja: 1-2-4-5-7-9-11-12-13-14-15-16-18-19-20-21-20-21-20-22
    [TestMethod]
    [DynamicData(nameof(ExistingVariants))]
    public async Task SubmitOrderFinalVariants_CardPaymentWithTwoItems_ProduceSameOutcome(string methodName)
    {
        // Arrange
        SeedUser();
        SeedCart(2);
        var controller = CreateController();

        // Act
        var result = await Invoke(controller, methodName, "Card", "4111111111111111");

        // Assert
        Assert.AreEqual("OrderSuccess", ((ViewResult)result).ViewName);
        using var verify = new ApplicationDbContext(_options);
        var payment = verify.Payments.Single();
        Assert.AreEqual(PaymentType.CreditCard, payment.PaymentType);
        Assert.AreEqual("4111111111111111", payment.BankAccount);
        var order = verify.Orders.Single();
        Assert.AreEqual(payment.PaymentID, order.PaymentID);
        Assert.AreEqual(73.5, order.TotalAmountToPay);
        Assert.AreEqual(2, verify.ProductOrders.Count());
        Assert.IsEmpty(verify.Cart);
        _emailMock.Verify(e => e.SendEmailAsync(UserEmail, EmailSubject,
            It.Is<string>(body => body.Contains("Credit Card") && body.Contains("<br/>- Red Rose x 1 = 5 USD<br/>- Red Rose x 1 = 5 USD"))),
            Times.Once());
    }

    // White-box (regresija/ekvivalencija): isti ishod svih varijanti na putanji P6 (D4 = true, D5 = false: nema e-maila).
    // Putanja: 1-2-4-7-9-10-12-13-19-20-21-20-22
    [TestMethod]
    [DynamicData(nameof(ExistingVariants))]
    public async Task SubmitOrderFinalVariants_DeliveryWithoutUser_ProduceSameOutcome(string methodName)
    {
        // Arrange
        SeedCart(1);
        var controller = CreateController();

        // Act
        var result = await Invoke(controller, methodName, "Delivery", null);

        // Assert
        Assert.AreEqual("OrderSuccess", ((ViewResult)result).ViewName);
        using var verify = new ApplicationDbContext(_options);
        Assert.AreEqual(PaymentType.Cash, verify.Payments.Single().PaymentType);
        Assert.AreEqual(1, verify.ProductOrders.Count());
        _emailMock.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
    }

    // White-box (regresija/ekvivalencija): isti ishod svih varijanti na putanji P2 (D2a = true, D2b = true, D3 = true).
    // Putanja: 1-2-4-5-6-7-8
    [TestMethod]
    [DynamicData(nameof(ExistingVariants))]
    public async Task SubmitOrderFinalVariants_CardWithoutNumber_ReturnsConfirmOrderView(string methodName)
    {
        // Arrange
        SeedUser();
        SeedCart(1);
        var controller = CreateController();

        // Act
        var result = await Invoke(controller, methodName, "Card", null);

        // Assert
        Assert.AreEqual("ConfirmOrder", ((ViewResult)result).ViewName);
        using var verify = new ApplicationDbContext(_options);
        Assert.IsEmpty(verify.Payments);
    }

    // White-box (regresija/ekvivalencija): isti ishod svih varijanti na putanji P1 (D1 = true). Putanja: 1-2-3
    [TestMethod]
    [DynamicData(nameof(ExistingVariants))]
    public async Task SubmitOrderFinalVariants_EmptyCart_RedirectsToIndex(string methodName)
    {
        // Arrange
        SeedUser();
        var controller = CreateController();

        // Act
        var result = await Invoke(controller, methodName, "Delivery", null);

        // Assert
        Assert.AreEqual("Index", ((RedirectToActionResult)result).ActionName);
    }
}
