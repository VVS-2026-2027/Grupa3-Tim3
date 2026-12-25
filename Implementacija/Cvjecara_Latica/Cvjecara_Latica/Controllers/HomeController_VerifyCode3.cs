using Microsoft.AspNetCore.Mvc;

namespace Cvjecara_Latica.Controllers
{
    public partial class HomeController
    {
        // Tuning 3 - .NET i izrazi: TempData.Peek, bez pretvaranja datuma u tekst, bez ponovljenog podizraza.
        [NonAction]
        public async Task<IActionResult> VerifyCode3(string code)
        {
            // Peek čita vrijednost bez označavanja za brisanje, pa Keep nije potreban,
            // a DateTime se ne pretvara u tekst i nazad.
            var storedCode = TempData.Peek("VerificationCode")?.ToString();
            var email = TempData.Peek("UserEmail")?.ToString();
            var rawTime = TempData.Peek("CodeGeneratedAt");
            DateTime? codeTime = rawTime is DateTime time
                ? time
                : rawTime != null ? DateTime.Parse(rawTime.ToString()!) : null;

            if (storedCode == null || codeTime == null || email == null)
            {
                ViewBag.Error = "Code has expired. Please register again.";
                ViewBag.RemainingSeconds = 0;
                return View();
            }

            // Proteklo vrijeme se računa jednom i koristi na oba mjesta.
            var elapsed = DateTime.UtcNow - codeTime.Value;
            if (elapsed > TimeSpan.FromMinutes(2))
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
                // Jedno poređenje umjesto dva: znak ispod '0' postaje veliki pozitivan broj.
                if ((uint)(c - '0') > 9)
                {
                    invalidCharacters++;
                }
            }

            if (invalidCharacters > 0)
            {
                ViewBag.Hint = $"The code contains only digits. Invalid characters: {invalidCharacters}.";
            }

            ViewBag.RemainingSeconds = 120 - (int)elapsed.TotalSeconds;
            ViewBag.Error = "The code you entered is incorrect.";
            return View();
        }
    }
}