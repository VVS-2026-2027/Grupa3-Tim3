using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Services;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

// Refaktoring nastao iz ExecuteAsync3
public partial class UnclaimedOrderChecker
{
    private const double StopaPoDanu = 0.05;
    private const double MaksimalnaStopa = 0.5;
    private const int DanaDoDeaktivacije = 1;

    public async Task ExecuteAsync4(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ProvjeriSigurnoAsync();
            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task ProvjeriSigurnoAsync()
    {
        try
        {
            await ProvjeriNarudzbeAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Greška u UnclaimedOrderChecker servisu: " + ex.Message);
        }
    }

    private async Task ProvjeriNarudzbeAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailService>();
        var sada = DateTime.Now;

        await PosaljiPodsjetnikeAsync(context, email, sada);
        await DeaktivirajKorisnikeAsync(context, email, sada.AddDays(-DanaDoDeaktivacije));
        await context.SaveChangesAsync();
    }

    private async Task PosaljiPodsjetnikeAsync(ApplicationDbContext context, IEmailService email, DateTime sada)
    {
        var narudzbe = await context.Orders
            .AsNoTracking()
            .Where(o => !o.IsPickedUp && o.DeliveryDate < sada && o.Person != null)
            .Select(o => new { o.Person.Email, o.DeliveryDate, o.TotalAmountToPay })
            .ToListAsync();

        double naknada = 0;
        foreach (var narudzba in narudzbe)
        {
            naknada += IzracunajNaknadu(narudzba.TotalAmountToPay, sada - narudzba.DeliveryDate);
            await email.SendReminder(narudzba.Email);
        }
        UkupnaNaknada = naknada;
    }

    private static double IzracunajNaknadu(double iznos, TimeSpan kasnjenje)
        => iznos * Math.Min((int)kasnjenje.TotalDays * StopaPoDanu, MaksimalnaStopa);

    private static async Task DeaktivirajKorisnikeAsync(ApplicationDbContext context, IEmailService email, DateTime granica)
    {
        var overdueIds = context.Orders
            .Where(o => !o.IsPickedUp && o.DeliveryDate < granica)
            .Select(o => o.PersonID);

        var korisnici = await context.Users
            .Where(u => !u.LockoutEnabled && overdueIds.Contains(u.Id))
            .ToListAsync();

        foreach (var korisnik in korisnici)
        {
            korisnik.LockoutEnabled = true;
            korisnik.LockoutEnd = DateTimeOffset.MaxValue;
            await email.SendDeactivationNotice(korisnik.Email);
        }
    }
}