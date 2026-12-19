using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.Models;
using SmartBid.Services;

namespace SmartBid.Controllers;

public class AccountController(SmartBidDbContext db, PasswordHasherService hasher) : Controller
{
    [HttpGet] public IActionResult Login() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !hasher.Verify(user, password))
        {
            ViewBag.Error = "Invalid email or password.";
            return View();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        return RedirectToAction("Index", "Home");
    }

    [HttpGet] public IActionResult Register() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string fullName, string email, string password, string role)
    {
        role = role == "Seller" ? "Seller" : "Buyer";
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || password.Length < 8)
        {
            ViewBag.Error = "Enter a name, valid email and password of at least 8 characters.";
            return View();
        }
        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            ViewBag.Error = "This email is already registered.";
            return View();
        }
        var user = new AppUser { FullName = fullName.Trim(), Email = email.Trim().ToLowerInvariant(), Role = role };
        user.PasswordHash = hasher.Hash(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        TempData["Success"] = "Account created. Please log in.";
        return RedirectToAction(nameof(Login));
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => Content("Access denied.");
}
