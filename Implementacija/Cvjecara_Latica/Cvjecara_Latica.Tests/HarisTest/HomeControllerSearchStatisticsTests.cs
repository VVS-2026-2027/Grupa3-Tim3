using Cvjecara_Latica.Models;
using Microsoft.AspNetCore.Mvc;

namespace Cvjecara_Latica.Tests.HarisTest;

public partial class HomeControllerTests
{
    // Loop, branch i data flow: jedan, dva i više prolaza, uz rastuće, opadajuće i jednake cijene.
    [TestMethod]
    [DataRow(new double[] { 20 }, 20d, 20d, 20d, 20d)]
    [DataRow(new double[] { 10, 20 }, 10d, 20d, 15d, 30d)]
    [DataRow(new double[] { 20, 10 }, 10d, 20d, 15d, 30d)]
    [DataRow(new double[] { 20, 20 }, 20d, 20d, 20d, 40d)]
    [DataRow(new double[] { 20.5, 10.25, 30.75, 20.5 }, 10.25d, 30.75d, 20.5d, 82d)]
    public void SearchResults_PriceSequence_ReturnsExpectedStatistics(
        double[] prices, double minimum, double maximum, double average, double total)
    {
        _context.Products.AddRange(prices.Select((price, index) =>
            Product(index + 1, "Target", "Test description", "Rose", "Red", "Bouquet", price, false)));
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        var result = (ViewResult)_controller.SearchResults(null!, null!, null!, null!, null!);

        CollectionAssert.AreEqual(prices, ((List<Product>)result.Model!).Select(p => p.Price).ToArray());
        Assert.AreEqual(new SearchPriceStatistics(minimum, maximum, average, total), result.ViewData["PriceStatistics"]);
    }

    // Loop i branch: nula prolaza u praznoj bazi i nakon filtera koji isključi svaki proizvod.
    [TestMethod]
    [DataRow(false, null)]
    [DataRow(true, "Not found")]
    public void SearchResults_NoMatches_OmitsPriceStatistics(bool seedCatalog, string? query)
    {
        if (seedCatalog)
        {
            SeedProducts();
        }

        var result = (ViewResult)_controller.SearchResults(query!, null!, null!, null!, null!);

        Assert.IsEmpty((List<Product>)result.Model!);
        Assert.IsNull(result.ViewData["PriceStatistics"]);
    }

    // Statement i data flow: zbir i prosjek koriste samo rezultate oba aktivna filtera.
    [TestMethod]
    public void SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts()
    {
        SeedProducts();
        var colors = new List<string> { "red", "yellow" };

        var result = (ViewResult)_controller.SearchResults(null!, null!, colors, null!, "10-20 USD");

        CollectionAssert.AreEquivalent(new[] { 1, 2, 4 }, ((List<Product>)result.Model!).Select(p => p.ProductID).ToArray());
        Assert.AreSame(colors, result.ViewData["Colors"]);
        var statistics = (SearchPriceStatistics)result.ViewData["PriceStatistics"]!;
        Assert.AreEqual(10d, statistics.Minimum);
        Assert.AreEqual(20d, statistics.Maximum);
        Assert.AreEqual(50d, statistics.Total);
        Assert.AreEqual(50d / 3, statistics.Average);
    }

    // Condition, MC/DC i osnovne putanje: izolovati svaki filter nad istim proizvodom i svaki ishod parsiranja.
    [TestMethod]
    [DataRow(null, null, null, null, null)]
    [DataRow("Target", null, null, null, null)]
    [DataRow(null, "", null, null, null)]
    [DataRow(null, "rose", null, null, null)]
    [DataRow(null, null, "", null, null)]
    [DataRow(null, null, "red", null, null)]
    [DataRow(null, null, null, "bouquet", null)]
    [DataRow(null, null, null, null, "bad")]
    [DataRow(null, null, null, null, "20")]
    [DataRow(null, null, null, null, "10-20-30")]
    [DataRow(null, null, null, null, "bad-20")]
    [DataRow(null, null, null, null, "10-bad")]
    [DataRow(null, null, null, null, "10-20")]
    public void SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch(
        string? query, string? flowerType, string? color, string? category, string? price)
    {
        _context.Products.Add(Product(1, "Target", "Test description", "Rose", "Red", "Bouquet", 20, false));
        _context.SaveChanges();
        var flowerTypes = ToFilterList(flowerType);
        var colors = ToFilterList(color);

        var result = (ViewResult)_controller.SearchResults(query!, flowerTypes!, colors!, category!, price!);

        Assert.AreEqual(1, ((List<Product>)result.Model!).Single().ProductID);
        Assert.AreEqual(new SearchPriceStatistics(20, 20, 20, 20), result.ViewData["PriceStatistics"]);
    }

    // Condition i data flow: parser cijene zadržava postojeća pravila na rubnim formatima.
    [TestMethod]
    [DataRow("2USD0", "2,4")]
    [DataRow("USD20USD", "2,4")]
    [DataRow("+20 USD ", "2,4")]
    [DataRow("10-2USD0 USD", "1,2,4")]
    [DataRow("10--20", "1,2,3,4")]
    [DataRow("20 usd", "1,2,3,4")]
    public void SearchResults_LegacyPriceFormats_PreserveProductSelection(string price, string expectedIds)
    {
        SeedProducts();

        var result = (ViewResult)_controller.SearchResults(null!, null!, null!, null!, price);

        CollectionAssert.AreEquivalent(expectedIds.Split(',').Select(int.Parse).ToArray(),
            ((List<Product>)result.Model!).Select(p => p.ProductID).ToArray());
        Assert.AreEqual(price, result.ViewData["Price"]);
    }

    private static List<string>? ToFilterList(string? value)
    {
        return value switch
        {
            null => null,
            "" => new List<string>(),
            _ => new List<string> { value }
        };
    }
}
