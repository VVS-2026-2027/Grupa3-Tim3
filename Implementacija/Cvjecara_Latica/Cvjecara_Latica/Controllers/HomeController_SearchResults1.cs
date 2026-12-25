using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cvjecara_Latica.Controllers
{
    public partial class HomeController
    {
        [NonAction]
        public IActionResult SearchResults1(string query, List<string> flowerTypes, List<string> colors, string category, string price)
        {
            var products = _context.Products.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(query))
            {
                products = products.Where(p =>
                    p.Name.Contains(query) ||
                    p.Description.Contains(query) ||
                    p.FlowerType.Contains(query) ||
                    p.Color.Contains(query));
            }

            if (flowerTypes != null && flowerTypes.Any())
            {
                products = products.Where(p => flowerTypes.Contains(p.FlowerType.ToLower()));
            }

            if (colors != null && colors.Any())
            {
                products = products.Where(p => colors.Contains(p.Color.ToLower()));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                products = products.Where(p => p.Category.ToLower() == category.ToLower());
            }

            if (!string.IsNullOrWhiteSpace(price))
            {
                if (price.Contains("-"))
                {
                    var range = price.Split('-');
                    if (range.Length == 2 &&
                        int.TryParse(range[0].Trim(), out int min) &&
                        int.TryParse(range[1].Replace("USD", "").Trim(), out int max))
                    {
                        products = products.Where(p => p.Price >= min && p.Price <= max);
                    }
                }
                else if (int.TryParse(price.Replace("USD", "").Trim(), out int exact))
                {
                    products = products.Where(p => p.Price == exact);
                }
            }

            ViewBag.Query = query;
            ViewBag.FlowerTypes = flowerTypes;
            ViewBag.Colors = colors;
            ViewBag.Category = category;
            ViewBag.Price = price;

            var results = products.ToList();
            double minimum = double.PositiveInfinity;
            double maximum = double.NegativeInfinity;
            double total = 0;

            foreach (var product in results)
            {
                var productPrice = product.Price;
                if (productPrice < minimum)
                {
                    minimum = productPrice;
                }
                if (productPrice > maximum)
                {
                    maximum = productPrice;
                }
                total += productPrice;
            }

            ViewData["PriceStatistics"] = results.Count == 0
                ? null
                : new SearchPriceStatistics(minimum, maximum, total / results.Count, total);

            return View(results);
        }
    }
}
