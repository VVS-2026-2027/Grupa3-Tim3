using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cvjecara_Latica.Controllers
{
    public partial class HomeController
    {
        [HttpGet, ActionName(nameof(SearchResults))]
        public IActionResult SearchResults4(string query, List<string> flowerTypes, List<string> colors, string category, string price)
        {
            var unfilteredProducts = _context.Products.AsNoTracking();
            var filteredProducts = unfilteredProducts;

            if (!string.IsNullOrWhiteSpace(query))
            {
                filteredProducts = filteredProducts.Where(p =>
                    p.Name.Contains(query) ||
                    p.Description.Contains(query) ||
                    p.FlowerType.Contains(query) ||
                    p.Color.Contains(query));
            }

            if (flowerTypes != null && flowerTypes.Any())
            {
                filteredProducts = filteredProducts.Where(p => flowerTypes.Contains(p.FlowerType.ToLower()));
            }

            if (colors != null && colors.Any())
            {
                filteredProducts = filteredProducts.Where(p => colors.Contains(p.Color.ToLower()));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                filteredProducts = filteredProducts.Where(p => p.Category.ToLower() == category.ToLower());
            }

            filteredProducts = ApplyPriceFilter(filteredProducts, price);

            ViewBag.Query = query;
            ViewBag.FlowerTypes = flowerTypes;
            ViewBag.Colors = colors;
            ViewBag.Category = category;
            ViewBag.Price = price;

            var results = ReferenceEquals(filteredProducts, unfilteredProducts)
                ? UnfilteredSearchQueries.GetValue(_context.Model, static _ =>
                    EF.CompileQuery((ApplicationDbContext context) => context.Products.AsNoTracking()))(_context).ToList()
                : filteredProducts.ToList();
            ViewData["PriceStatistics"] = CalculateSearchPriceStatistics(results);
            return View(results);
        }

        private static IQueryable<Product> ApplyPriceFilter(IQueryable<Product> products, string price)
        {
            if (string.IsNullOrWhiteSpace(price))
            {
                return products;
            }

            var priceText = price.AsSpan();
            var separator = priceText.IndexOf('-');
            if (separator < 0)
            {
                return TryParseSearchPrice(priceText, out int exact)
                    ? products.Where(p => p.Price == exact)
                    : products;
            }

            var upperBound = priceText[(separator + 1)..];
            if (upperBound.IndexOf('-') >= 0 ||
                !int.TryParse(priceText[..separator].Trim(), out int min) ||
                !TryParseSearchPrice(upperBound, out int max))
            {
                return products;
            }

            return products.Where(p => p.Price >= min && p.Price <= max);
        }

        private static SearchPriceStatistics? CalculateSearchPriceStatistics(List<Product> results)
        {
            if (results.Count == 0)
            {
                return null;
            }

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

            return new SearchPriceStatistics(minimum, maximum, total / results.Count, total);
        }
    }
}
