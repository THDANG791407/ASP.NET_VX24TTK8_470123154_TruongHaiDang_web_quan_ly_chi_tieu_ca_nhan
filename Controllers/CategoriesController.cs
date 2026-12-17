using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyChiTieu.Data;
using QuanLyChiTieu.Models;

namespace QuanLyChiTieu.Controllers
{
    [Authorize]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context) => _context = context;

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // Chỉ lấy danh mục của chính người đang đăng nhập
        private Task<Category?> FindMine(int? id) =>
            _context.Categories.FirstOrDefaultAsync(c => c.Id == id && c.UserId == CurrentUserId);

        // Hạn mức chỉ áp dụng cho danh mục chi tiêu và phải lớn hơn 0
        private static void NormalizeBudget(Category c)
        {
            if (c.Type != CategoryType.Chi || !c.MonthlyBudget.HasValue || c.MonthlyBudget.Value <= 0)
                c.MonthlyBudget = null;
        }

        public async Task<IActionResult> Index()
        {
            await DefaultData.EnsureCategoriesAsync(_context, CurrentUserId);
            var list = await _context.Categories
                .Where(c => c.UserId == CurrentUserId)
                .OrderBy(c => c.Type)
                .ThenBy(c => c.Name)
                .ToListAsync();
            return View(list);
        }

        public IActionResult Create() => View(new Category());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Type,MonthlyBudget")] Category category)
        {
            if (!ModelState.IsValid) return View(category);

            NormalizeBudget(category);
            category.UserId = CurrentUserId;
            _context.Add(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã thêm danh mục.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            var item = await FindMine(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Type,MonthlyBudget")] Category category)
        {
            var item = await FindMine(id);
            if (item == null) return NotFound();
            if (!ModelState.IsValid) return View(category);

            NormalizeBudget(category);
            item.Name = category.Name;
            item.Type = category.Type;
            item.MonthlyBudget = category.MonthlyBudget;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật danh mục.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int? id)
        {
            var item = await FindMine(id);
            if (item == null) return NotFound();
            ViewBag.InUse = await _context.Transactions.AnyAsync(t => t.CategoryId == item.Id);
            return View(item);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await FindMine(id);
            if (item == null) return NotFound();

            if (await _context.Transactions.AnyAsync(t => t.CategoryId == id))
            {
                TempData["Error"] = "Danh mục đang có giao dịch nên không thể xóa.";
                return RedirectToAction(nameof(Index));
            }

            _context.Categories.Remove(item);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã xóa danh mục.";
            return RedirectToAction(nameof(Index));
        }
    }
}
