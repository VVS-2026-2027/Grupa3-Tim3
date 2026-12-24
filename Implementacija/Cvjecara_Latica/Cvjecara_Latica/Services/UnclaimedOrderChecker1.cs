using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Cvjecara_Latica.Data;
using Cvjecara_Latica.Services;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

// Tuning 1 (EF Core): AsNoTracking i projekcija samo potrebnih kolona
public partial class UnclaimedOrderChecker
{
    public async Task ExecuteAsync1(CancellationToken stoppingToken)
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

                    // 2. Deaktivacije
                    var overdueUsers = await _context.Orders
                        .Where(o => !o.IsPickedUp && o.DeliveryDate < DateTime.Now.AddDays(-1))
                        .Select(o => o.PersonID)
                        .Distinct()
                        .ToListAsync();

                    foreach (var userId in overdueUsers)
                    {
                        var user = await _context.Users.FindAsync(userId);
                        if (user != null && !user.LockoutEnabled)
                        {
                            user.LockoutEnabled = true;
                            user.LockoutEnd = DateTimeOffset.MaxValue;
                            _context.Users.Update(user);
                            await _emailService.SendDeactivationNotice(user.Email);
                        }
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