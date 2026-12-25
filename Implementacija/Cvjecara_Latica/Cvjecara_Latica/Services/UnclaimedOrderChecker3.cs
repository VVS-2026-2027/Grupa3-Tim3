using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Services;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

// Tuning 3: vrijeme se cita jednom i lokalni akumulator
public partial class UnclaimedOrderChecker
{
    public async Task ExecuteAsync3(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var _context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var _emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

                    var sada = DateTime.Now;
                    var granica = sada.AddDays(-1);

                    // 1. Podsjetnici i naknada za cuvanje
                    var unclaimedOrders = await _context.Orders
                        .AsNoTracking()
                        .Where(o => !o.IsPickedUp && o.DeliveryDate < sada && o.Person != null)
                        .Select(o => new { o.Person.Email, o.DeliveryDate, o.TotalAmountToPay })
                        .ToListAsync();

                    double naknada = 0;
                    foreach (var order in unclaimedOrders)
                    {
                        int dani = (int)(sada - order.DeliveryDate).TotalDays;
                        double stopa = dani * 0.05;
                        if (stopa > 0.5)
                        {
                            stopa = 0.5;
                        }
                        naknada += order.TotalAmountToPay * stopa;
                        await _emailService.SendReminder(order.Email);
                    }
                    UkupnaNaknada = naknada;

                    // 2. Deaktivacije
                    var overdueIds = _context.Orders
                        .Where(o => !o.IsPickedUp && o.DeliveryDate < granica)
                        .Select(o => o.PersonID);

                    var users = await _context.Users
                        .Where(u => !u.LockoutEnabled && overdueIds.Contains(u.Id))
                        .ToListAsync();

                    foreach (var user in users)
                    {
                        user.LockoutEnabled = true;
                        user.LockoutEnd = DateTimeOffset.MaxValue;
                        await _emailService.SendDeactivationNotice(user.Email);
                    }

                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Greška u UnclaimedOrderChecker servisu: " + ex.Message);
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }
}