using Microsoft.AspNetCore.Mvc;
using PolyglotWorld.Services;

namespace PolyglotWorld.Controllers;

/// <summary>The language switch in the top menu (English / Chinese / Malay / French / Japanese / Korean / Spanish). Works for guests too.</summary>
public class UiLanguageController : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Set(string? lang, string? returnUrl)
    {
        if (lang != null && Localizer.Supported.Contains(lang))
        {
            Response.Cookies.Append(Localizer.CookieName, lang, new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }
}
