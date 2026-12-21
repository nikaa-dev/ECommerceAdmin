using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using src.DTO.CategoryDto;
using src.Extensions.Pagenations;
using src.Security;
using src.Services.CategoriesService;

namespace src.Controllers;

public class CategoriesController(
    ILogger<CategoriesController> logger,
    ICategoryService categoryService) : Controller
{
    private readonly ILogger<CategoriesController> _logger = logger;

    [HttpGet]
    [Authorize(Policy = Permissions.Category.Read)]
    public async Task<IActionResult> Index(string? searchItem, int page = 1)
    {
        page = Math.Max(1, page);

        var categories = (await categoryService.GetCategoryListingAsync()).ToList();
        ViewBag.Total = categories.Count;

        if (!string.IsNullOrWhiteSpace(searchItem))
        {
            var term = searchItem.Trim();
            categories = categories
                .Where(p =>
                    (!string.IsNullOrEmpty(p.Name) && p.Name.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(p.Description) && p.Description.Contains(term, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        var categoryResults = categories.AsQueryable().ToPagedResultAsync(page, 8);
        return View(categoryResults);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Permissions.Category.Create)]
    public async Task<IActionResult> Create([FromForm] CategoryRequestCreateDto request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { success = false, message = "Category name is required." });

        var created = await categoryService.CreateCategoryData(request);
        return !created
            ? BadRequest(new { success = false, message = "Create failed" })
            : Json(new { success = true, message = "Category Created successfully" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Permissions.Category.Update)]
    public async Task<IActionResult> Update([FromForm] CategoryRequestUpdateDto request)
    {
        if (request is null)
            return BadRequest(new { success = false, message = "Field is empty!" });

        var updated = await categoryService.UpdateCategoryData(request);
        return !updated
            ? BadRequest(new { success = false, message = "Update failed" })
            : Json(new { success = true, message = "Category Updated successfully" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Permissions.Category.Delete)]
    public async Task<IActionResult> Delete([FromForm] Guid id)
    {
        var deleted = await categoryService.DeleteCategoryData(id);
        return !deleted
            ? BadRequest(new { success = false, message = "Delete failed" })
            : Json(new { success = true, message = "Category Deleted successfully" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Permissions.Category.Read)]
    public async Task<IActionResult> Export(string? searchItem)
    {
        var categories = (await categoryService.GetCategoryListingAsync()).ToList();

        if (!string.IsNullOrWhiteSpace(searchItem))
        {
            var term = searchItem.Trim();
            categories = categories
                .Where(p => !string.IsNullOrEmpty(p.Name) && p.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        static string Escape(string? val) => $"\"{(val ?? string.Empty).Replace("\"", "\"\"")}\"";

        var sb = new StringBuilder();
        sb.AppendLine("Id,Name,Description");
        foreach (var c in categories)
            sb.AppendLine($"{Escape(c.Id.ToString())},{Escape(c.Name)},{Escape(c.Description)}");

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "categories.csv");
    }
}