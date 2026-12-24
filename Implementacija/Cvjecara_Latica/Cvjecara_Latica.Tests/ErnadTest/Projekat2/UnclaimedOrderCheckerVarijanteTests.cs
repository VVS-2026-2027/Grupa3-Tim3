using Cvjecara_Latica.Data;
using Cvjecara_Latica.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Cvjecara_Latica.Tests.ErnadTest.Projekat2;

// Regresija: verzije 1-4 moraju se ponasati kao original
[TestClass]
public class UnclaimedOrderCheckerVarijanteTests
{
    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task Verzija_IstiRezultatKaoOriginal(int verzija)
    {
        var ime = Guid.NewGuid().ToString();
        var email = new Mock<IEmailService>();
        var s = new ServiceCollection();
        s.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(ime));
        s.AddSingleton(email.Object);
        using var servisi = s.BuildServiceProvider();
        using (var scope = servisi.CreateScope())
        {
            var baza = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var n1 = ErnadPomocnici.NovaNarudzba(1);
            n1.DeliveryDate = DateTime.Now.AddHours(-48);
            var n2 = ErnadPomocnici.NovaNarudzba(2);
            n2.DeliveryDate = DateTime.Now.AddHours(-480);
            baza.AddRange(ErnadPomocnici.NovaOsoba(), n1, n2);
            baza.SaveChanges();
        }
        using var servis = new UnclaimedOrderChecker(servisi);
        using var cts = new CancellationTokenSource();

        var zadatak = verzija switch
        {
            1 => servis.ExecuteAsync1(cts.Token),
            2 => servis.ExecuteAsync2(cts.Token),
            3 => servis.ExecuteAsync3(cts.Token),
            _ => servis.ExecuteAsync4(cts.Token)
        };
        cts.Cancel();
        try { await zadatak; } catch (OperationCanceledException) { }

        Assert.AreEqual(18.0, servis.UkupnaNaknada, 0.001);
        email.Verify(e => e.SendReminder("k1@test.com"), Times.Exactly(2));
        email.Verify(e => e.SendDeactivationNotice("k1@test.com"), Times.Once());
    }
}