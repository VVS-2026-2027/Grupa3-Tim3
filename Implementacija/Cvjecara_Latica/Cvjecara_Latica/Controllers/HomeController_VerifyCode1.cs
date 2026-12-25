using Microsoft.AspNetCore.Mvc;

namespace Cvjecara_Latica.Controllers
{
    public partial class HomeController
    {
        // Tuning 1 - logički izrazi: prestani testirati čim je odgovor poznat (uređivanje testova).
        [NonAction]
        public async Task<IActionResult> VerifyCode1(string code)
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

            if (DateTime.UtcNow - codeTime > TimeSpan.FromMinutes(2))
            {
                ViewBag.Error = "Code expired. Please request a new one.";
                ViewBag.RemainingSeconds = 0;
                return View();
            }

            // Ispravan kod se provjerava prvi: tada petlja nije potrebna.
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

            int invalidCharacters = 0;
            foreach (char c in code ?? string.Empty)
            {
                if (c < '0' || c > '9')
                {
                    invalidCharacters++;
                }
            }

            if (invalidCharacters > 0)
            {
                ViewBag.Hint = $"The code contains only digits. Invalid characters: {invalidCharacters}.";
            }

            ViewBag.RemainingSeconds = 120 - (int)(DateTime.UtcNow - codeTime.Value).TotalSeconds;
            ViewBag.Error = "The code you entered is incorrect.";
            return View();
        }
    }
}