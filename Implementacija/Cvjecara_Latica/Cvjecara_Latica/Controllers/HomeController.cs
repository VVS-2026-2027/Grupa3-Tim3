using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Cvjecara_Latica.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Cvjecara_Latica.Controllers
{
    
    public class HomeController : Controller
    {
    private readonly ILogger<HomeController> _logger;
    private readonly UserManager<Person> _userManager;
    private readonly SignInManager<Person> _signInManager;
    private readonly ApplicationDbContext _context;
    private readonly IEmailService _emailService;



        public HomeController(
        ILogger<HomeController> logger,
        UserManager<Person> userManager,
        SignInManager<Person> signInManager,
        ApplicationDbContext context,
        IEmailService emailService)
    {
        _logger = logger;
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _emailService = emailService;
        }
    public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }
        //novo
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email))
            {
                ViewBag.Message = "Email is required.";
                return View();
            }

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                ViewBag.Message = "This account does not exist.";
                return View();
            }

            if (!user.EmailConfirmed)
            {
                ViewBag.Message = "Please verify your email address before logging in.";
                return View();
            }

            var result = await _signInManager.PasswordSignInAsync(email, password, false, false);

            if (result.Succeeded)
            {
                return RedirectToAction("Index");
            }

            ViewBag.Message = "Invalid login attempt.";
            return View();
        }

        public IActionResult Register()
        {
            return View();
        }
        //novo
        [HttpPost]
        public async Task<IActionResult> Register(Register model)
        {
            var existingUser = await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null)
            {
                if (!existingUser.EmailConfirmed)
                {
                    // Resend code
                    var code = new Random().Next(100000, 999999).ToString();

                    TempData["VerificationCode"] = code;
                    TempData["UserEmail"] = existingUser.Email;
                    TempData["CodeGeneratedAt"] = DateTime.UtcNow;

                    TempData.Keep();

                    await _emailService.SendEmailAsync(
                        existingUser.Email,
                        "Email Verification Code",
                        $"<p>Your new verification code is: <strong>{code}</strong></p>"
                    );

                    ViewBag.Message = "This email is already registered but not verified. A new code has been sent.";
                    return RedirectToAction("VerifyCode");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "This email is already in use.");
                    return View(model);
                }
            }

            if (ModelState.IsValid)
            {
                var user = new Person
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    PhoneNumber=model.PhoneNumber,
                    HomeAdress = model.HomeAdress
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                
                //dodano
                if (result.Succeeded)
                {
                    // Generiši 6-cifreni kod
                    var code = new Random().Next(100000, 999999).ToString();

                    // Privremeno èuvaj u sesiji
                    TempData["VerificationCode"] = code;
                    TempData["UserEmail"] = user.Email;
                    TempData["CodeGeneratedAt"] = DateTime.UtcNow;

                    TempData.Keep("VerificationCode");
                    TempData.Keep("UserEmail");
                    TempData.Keep("CodeGeneratedAt");


                    // Pošalji email
                    await _emailService.SendEmailAsync(
                        user.Email,
                        "Email Verification Code",
                        $"<p>Your verification code is: <strong>{code}</strong></p>"
                    );
                    // --- Dodaj odmah nakon slanja verifikacijskog koda ---
                    var newDiscount = new Discount
                    {
                        DiscountCode = GenerateDiscountCode(),
                        DiscountAmount = 10,
                        DiscountType = DiscountType.PercentageOff,
                        DiscountBegins = DateTime.Now,
                        PersonID = user.Id
                    };

                    _context.Discounts.Add(newDiscount);
                    await _context.SaveChangesAsync();

                    await _emailService.SendEmailAsync(
                        user.Email,
                        "Welcome! Your promo code",
                        $"<p>Thank you for registering! Your promo code for a 10% discount is: <strong>{newDiscount.DiscountCode}</strong></p>"
                    );

                    return RedirectToAction("VerifyCode");

                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }
        private string GenerateDiscountCode()
        {
            return $"PROMO-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
        [HttpGet]
        public IActionResult VerifyCode()
        {
            TempData.Keep("VerificationCode");
            TempData.Keep("UserEmail");
            TempData.Keep("CodeGeneratedAt"); 
            return View();
            
        }

        [HttpPost]
        public async Task<IActionResult> VerifyCode(string code)

        {
            var storedCode = TempData["VerificationCode"]?.ToString();
            var email = TempData["UserEmail"]?.ToString();
            var codeTime = TempData["CodeGeneratedAt"] != null
          ? DateTime.Parse(TempData["CodeGeneratedAt"].ToString())
          : (DateTime?)null;

            TempData.Keep("VerificationCode");
            TempData.Keep("UserEmail");
            TempData.Keep("CodeGeneratedAt");

            if (storedCode == null || codeTime == null || email == null)
            {
                ViewBag.Error = "Code has expired. Please register again.";
                return View();
            }

            // Provjera da li je prošlo više od 2 minute
            if (DateTime.UtcNow - codeTime > TimeSpan.FromMinutes(2))
            {
                ViewBag.Error = "Code expired. Please request a new one.";
                return View();
            }

            if (code == storedCode)
            {
                var user = await _userManager.FindByEmailAsync(email);
                if (user != null && !user.EmailConfirmed)
                {
                    user.EmailConfirmed = true;
                    await _userManager.UpdateAsync(user);
                }

                return View("VerificationSuccess");
            }

            ViewBag.Error = "The code you entered is incorrect.";
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ResendCode()
        {
            var email = TempData["UserEmail"]?.ToString();
            if (email == null) return RedirectToAction("Register");

            var code = new Random().Next(100000, 999999).ToString();

            TempData["VerificationCode"] = code;
            TempData["UserEmail"] = email;
            TempData["CodeGeneratedAt"] = DateTime.UtcNow;

            await _emailService.SendEmailAsync(
                email,
                "New Verification Code",
                $"<p>Your new verification code is: <strong>{code}</strong></p>"
            );

            TempData.Keep(); // da se podaci zadrže još jedan request
            TempData["ResentMessage"] = "A new code has been sent to your email.";

            return RedirectToAction("VerifyCode");
        }




        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult Help()
        {
            return View();
        }
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

       
        public IActionResult Search()
        {
            return View();
        }

        public IActionResult Filter(string type, string color, string category, string price)
        {
            // Ovdje kasnije dodaj pretragu iz baze, sada šaljemo samo View
            return View("FilteredResults");
        }
        private static readonly ConditionalWeakTable<IModel, Func<ApplicationDbContext, IEnumerable<Product>>>
            UnfilteredSearchQueries = new();

        [HttpGet]
        [HttpGet]
        public IActionResult SearchResults(string query, List<string> flowerTypes, List<string> colors, string category, string price)
        {
            return SearchResults3(query, flowerTypes, colors, category, price);
        }

        private IActionResult SearchResults3(string query, List<string> flowerTypes, List<string> colors, string category, string price)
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

        private static bool TryParseSearchPrice(ReadOnlySpan<char> price, out int value)
        {
            const string currency = "USD";
            var trimmed = price.Trim();
            var currencyIndex = trimmed.IndexOf(currency, StringComparison.Ordinal);
            if (currencyIndex < 0)
            {
                return int.TryParse(trimmed, out value);
            }
            if (currencyIndex == trimmed.Length - currency.Length)
            {
                return int.TryParse(trimmed[..currencyIndex].Trim(), out value);
            }

            return int.TryParse(price.ToString().Replace(currency, "").Trim(), out value);
        }

        public IActionResult BestSellers()
        {
            var bestSellers = _context.Products.Where(p => p.IsBestSeller).ToList();
            return View(bestSellers);
        }
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
