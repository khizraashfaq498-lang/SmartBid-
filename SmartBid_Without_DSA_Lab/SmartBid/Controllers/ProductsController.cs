using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBid.Data;
using SmartBid.Models;
using SmartBid.Services;

namespace SmartBid.Controllers;

public class ProductsController(SmartBidDbContext db, ProductService products) : Controller
{
    public async Task<IActionResult> Index(string? q, string? category, string? sort)
    {
        var result = await products.SearchAsync(q, category, sort);
        ViewBag.Categories = result.Categories;
        ViewBag.Q = q;
        ViewBag.Category = category;
        ViewBag.Sort = string.IsNullOrWhiteSpace(sort) ? "price_asc" : sort;
        return View(result.Items);
    }

    [Authorize(Roles = "Seller")]
    [HttpGet] public IActionResult Create() => View();

    [Authorize(Roles = "Seller")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product model)
    {
        if (model.StartingPrice <= 0)
            ModelState.AddModelError(nameof(model.StartingPrice), "Starting price must be greater than zero.");
        if (!ModelState.IsValid) return View(model);

        model.SellerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        model.IsApproved = false;
        db.Products.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Product submitted for admin approval.";
        return RedirectToAction(nameof(Index));
    }
}
