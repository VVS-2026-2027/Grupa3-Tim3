using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Services;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

// Tuning 2 (petlje): uklonjen N+1 upit i uslov iz petlje
public partial class UnclaimedOrderChecker
{
    public async Task ExecuteAsync2(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var _context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var _emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

                    // 1. Podsjetnici i naknada za cuvanje
                    var unclaimedOrders = await _context.Orders
                        .AsNoTracking()
                        .Where(o => !o.IsPickedUp && o.DeliveryDate < DateTime.Now && o.Person != null)
                        .Select(o => new { o.Person.Email, o.DeliveryDate, o.TotalAmountToPay })
                        .ToListAsync();

                    UkupnaNaknada = 0;
                    foreach (var order in unclaimedOrders)
                    {
                        int dani = (int)(DateTime.Now - order.DeliveryDate).TotalDays;
                        double stopa = dani * 0.05;
                        if (stopa > 0.5)
                        {
                            stopa = 0.5;
                        }
                        UkupnaNaknada += order.TotalAmountToPay * stopa;
                        await _emailService.SendReminder(order.Email);
                    }

                    // 2. Deaktivacije (jedan upit umjesto FindAsync u petlji)
                    var overdueIds = _context.Orders
                        .Where(o => !o.IsPickedUp && o.DeliveryDate < DateTime.Now.AddDays(-1))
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