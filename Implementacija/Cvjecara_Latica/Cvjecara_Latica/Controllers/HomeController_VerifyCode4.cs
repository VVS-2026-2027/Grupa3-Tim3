using Microsoft.AspNetCore.Mvc;

namespace Cvjecara_Latica.Controllers
{
    public partial class HomeController
    {
        private const int CodeValiditySeconds = 120;
        private const string MissingDataMessage = "Code has expired. Please register again.";
        private const string ExpiredCodeMessage = "Code expired. Please request a new one.";
        private const string IncorrectCodeMessage = "The code you entered is incorrect.";

        // Refaktorisana verzija metode VerifyCode3.
        [NonAction]
        public async Task<IActionResult> VerifyCode4(string code)
        {
            var storedCode = TempData.Peek("VerificationCode")?.ToString();
            var email = TempData.Peek("UserEmail")?.ToString();
            var codeTime = ReadCodeTime();

            if (storedCode == null || codeTime == null || email == null)
                return VerificationError(MissingDataMessage, 0);

            var elapsed = DateTime.UtcNow - codeTime.Value;
            if (IsCodeExpired(elapsed))
                return VerificationError(ExpiredCodeMessage, 0);

            if (code != storedCode)
                return IncorrectCode(code, elapsed);

            await ConfirmEmailAsync(email);
            return View("VerificationSuccess");
        }

        private DateTime? ReadCodeTime()
        {
            var rawTime = TempData.Peek("CodeGeneratedAt");
            if (rawTime == null) return null;
            if (rawTime is DateTime time) return time;
            return DateTime.Parse(rawTime.ToString()!);
        }

        private static bool IsCodeExpired(TimeSpan elapsed) =>
            elapsed > TimeSpan.FromSeconds(CodeValiditySeconds);

        private static bool IsDigit(char c) => (uint)(c - '0') <= 9;

        private static int CountInvalidCharacters(string? code)
        {
            int invalidCharacters = 0;
            foreach (char c in code ?? string.Empty)
            {
                if (!IsDigit(c)) invalidCharacters++;
            }
            return invalidCharacters;
        }

        private IActionResult IncorrectCode(string? code, TimeSpan elapsed)
        {
            int invalidCharacters = CountInvalidCharacters(code);
            if (invalidCharacters > 0)
            {
                ViewBag.Hint = $"The code contains only digits. Invalid characters: {invalidCharacters}.";
            }

            int remainingSeconds = CodeValiditySeconds - (int)elapsed.TotalSeconds;
            return VerificationError(IncorrectCodeMessage, remainingSeconds);
        }

        private IActionResult VerificationError(string message, int remainingSeconds)
        {
            ViewBag.Error = message;
            ViewBag.RemainingSeconds = remainingSeconds;
            return View();
        }

        private async Task ConfirmEmailAsync(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null || user.EmailConfirmed) return;

            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);
        }
    }
}