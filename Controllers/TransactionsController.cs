using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanLyChiTieu.Data;
using QuanLyChiTieu.Helpers;
using QuanLyChiTieu.Models;
using QuanLyChiTieu.ViewModels;

namespace QuanLyChiTieu.Controllers
{
    [Authorize]
    public class TransactionsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TransactionsController(ApplicationDbContext context) => _context = context;

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        private Task<Transaction?> FindMine(int? id) =>
            _context.Transactions
                .Include(t => t.Category)
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == CurrentUserId);

        // Đổ danh mục của người dùng vào ô chọn, nhóm theo Thu nhập / Chi tiêu
        private async Task LoadCategories(int? selected = null)
        {
            await DefaultData.EnsureCategoriesAsync(_context, CurrentUserId);
            var list = await _context.Categories
                .Where(c => c.UserId == CurrentUserId)
                .OrderBy(c => c.Type)
                .ThenBy(c => c.Name)
                .ToListAsync();

            var groupIncome = new SelectListGroup { Name = "Thu nhập" };
            var groupExpense = new SelectListGroup { Name = "Chi tiêu" };

            ViewBag.Categories = list.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
                Selected = selected == c.Id,
                Group = c.Type == CategoryType.Thu ? groupIncome : groupExpense
            }).ToList();
        }

        // Không tin dữ liệu từ form: danh mục phải thuộc về người dùng này
        private async Task CheckCategory(int categoryId)
        {
            var ok = await _context.Categories.AnyAsync(c => c.Id == categoryId && c.UserId == CurrentUserId);
            if (!ok) ModelState.AddModelError("CategoryId", "Danh mục không hợp lệ.");
        }

        public async Task<IActionResult> Index(string? month, CategoryType? type, int? categoryId, bool all = false)
        {
            IQueryable<Transaction> query = _context.Transactions
                .Include(t => t.Category)
                .Where(t => t.UserId == CurrentUserId);

            // Mặc định lọc theo tháng hiện tại; "all=true" và không chọn tháng thì xem tất cả
            var monthValue = "";
            if (!(all && string.IsNullOrEmpty(month)))
            {
                var first = Fmt.ParseMonth(month);
                var next = first.AddMonths(1);
                monthValue = Fmt.MonthValue(first);
                query = query.Where(t => t.Date >= first && t.Date < next);
            }

            if (type.HasValue)
            {
                var typeValue = type.Value;
                query = query.Where(t => t.Category!.Type == typeValue);
            }

            if (categoryId.HasValue)
            {
                var catId = categoryId.Value;
                query = query.Where(t => t.CategoryId == catId);
            }

            var items = await query
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .ToListAsync();

            var vm = new TransactionListViewModel
            {
                Month = monthValue,
                Type = type,
                CategoryId = categoryId,
                Items = items,
                Income = items.Where(t => t.Category!.Type == CategoryType.Thu).Sum(t => t.Amount),
                Expense = items.Where(t => t.Category!.Type == CategoryType.Chi).Sum(t => t.Amount),
                Categories = await _context.Categories
                    .Where(c => c.UserId == CurrentUserId)
                    .OrderBy(c => c.Type)
                    .ThenBy(c => c.Name)
                    .ToListAsync()
            };
            return View(vm);
        }

        public async Task<IActionResult> Create()
        {
            await LoadCategories();
            return View(new Transaction());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Amount,Date,Note,CategoryId")] Transaction transaction)
        {
            await CheckCategory(transaction.CategoryId);
            if (!ModelState.IsValid)
            {
                await LoadCategories(transaction.CategoryId);
                return View(transaction);
            }

            transaction.UserId = CurrentUserId;
            _context.Add(transaction);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã thêm giao dịch.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int? id)
        {
            var item = await FindMine(id);
            if (item == null) return NotFound();
            await LoadCategories(item.CategoryId);
            return View(item);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Amount,Date,Note,CategoryId")] Transaction transaction)
        {
            var item = await FindMine(id);
            if (item == null) return NotFound();

            await CheckCategory(transaction.CategoryId);
            if (!ModelState.IsValid)
            {
                await LoadCategories(transaction.CategoryId);
                return View(transaction);
            }

            item.Amount = transaction.Amount;
            item.Date = transaction.Date;
            item.Note = transaction.Note;
            item.CategoryId = transaction.CategoryId;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật giao dịch.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int? id)
        {
            var item = await FindMine(id);
            return item == null ? NotFound() : View(item);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await FindMine(id);
            if (item == null) return NotFound();

            _context.Transactions.Remove(item);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã xóa giao dịch.";
            return RedirectToAction(nameof(Index));
        }

        // Tạo nhanh dữ liệu mẫu 3 tháng gần nhất để thử giao diện và chụp ảnh báo cáo
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SeedDemo()
        {
            await DefaultData.EnsureCategoriesAsync(_context, CurrentUserId);
            var cats = await _context.Categories.Where(c => c.UserId == CurrentUserId).ToListAsync();
            var incomeCats = cats.Where(c => c.Type == CategoryType.Thu).ToList();
            var expenseCats = cats.Where(c => c.Type == CategoryType.Chi).ToList();

            if (incomeCats.Count == 0 || expenseCats.Count == 0)
            {
                TempData["Error"] = "Cần có ít nhất 1 danh mục thu nhập và 1 danh mục chi tiêu.";
                return RedirectToAction(nameof(Index));
            }

            var rnd = new Random(42);
            var today = DateTime.Today;
            for (int m = 0; m < 3; m++)
            {
                var first = new DateTime(today.Year, today.Month, 1).AddMonths(-m);
                var days = m == 0 ? today.Day : DateTime.DaysInMonth(first.Year, first.Month);

                _context.Transactions.Add(new Transaction
                {
                    Amount = 15000000,
                    Date = first.AddDays(Math.Min(4, days - 1)),
                    Note = "Lương tháng",
                    CategoryId = incomeCats[0].Id,
                    UserId = CurrentUserId
                });

                for (int i = 0; i < 12; i++)
                {
                    var cat = expenseCats[rnd.Next(expenseCats.Count)];
                    _context.Transactions.Add(new Transaction
                    {
                        Amount = rnd.Next(2, 80) * 10000,
                        Date = first.AddDays(rnd.Next(days)),
                        Note = "Dữ liệu mẫu",
                        CategoryId = cat.Id,
                        UserId = CurrentUserId
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã tạo dữ liệu mẫu.";
            return RedirectToAction(nameof(Index));
        }
    }
}
