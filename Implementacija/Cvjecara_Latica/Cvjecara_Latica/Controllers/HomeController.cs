using Cvjecara_Latica.Data;
using Cvjecara_Latica.Models;
using Cvjecara_Latica.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Cvjecara_Latica.Controllers
{
    
    public partial class HomeController : Controller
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
                    // Generi�i 6-cifreni kod
                    var code = new Random().Next(100000, 999999).ToString();

                    // Privremeno �uvaj u sesiji
                    TempData["VerificationCode"] = code;
                    TempData["UserEmail"] = user.Email;
                    TempData["CodeGeneratedAt"] = DateTime.UtcNow;

                    TempData.Keep("VerificationCode");
                    TempData.Keep("UserEmail");
                    TempData.Keep("CodeGeneratedAt");


                    // Po�alji email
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
                ViewBag.RemainingSeconds = 0;
                return View();
            }

            // Provjera da li je proslo vise od 2 minute
            if (DateTime.UtcNow - codeTime > TimeSpan.FromMinutes(2))
            {
                ViewBag.Error = "Code expired. Please request a new one.";
                ViewBag.RemainingSeconds = 0;
                return View();
            }

            // Prosirenje: brojanje znakova koji nisu cifre
            int invalidCharacters = 0;
            foreach (char c in code ?? string.Empty)
            {
                if (c < '0' || c > '9')
                {
                    invalidCharacters++;
                }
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

            if (invalidCharacters > 0)
            {
                ViewBag.Hint = $"The code contains only digits. Invalid characters: {invalidCharacters}.";
            }

            // Prosirenje: preracunavanje preostalog vremena
            ViewBag.RemainingSeconds = 120 - (int)(DateTime.UtcNow - codeTime.Value).TotalSeconds;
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

            TempData.Keep(); // da se podaci zadr�e jo� jedan request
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
            // Ovdje kasnije dodaj pretragu iz baze, sada �aljemo samo View
            return View("FilteredResults");
        }
        [NonAction]
        public IActionResult SearchResults(string query, List<string> flowerTypes, List<string> colors, string category, string price)
        {
            var products = _context.Products.AsQueryable();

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
