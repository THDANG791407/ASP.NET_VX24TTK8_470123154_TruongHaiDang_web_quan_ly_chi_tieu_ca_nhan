using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyChiTieu.Data;
using QuanLyChiTieu.Helpers;
using QuanLyChiTieu.Models;
using QuanLyChiTieu.ViewModels;

namespace QuanLyChiTieu.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public HomeController(ApplicationDbContext db) => _db = db;

        public async Task<IActionResult> Index(string? month)
        {
            // Chưa đăng nhập: hiện trang giới thiệu
            if (User.Identity?.IsAuthenticated != true)
                return View("Landing");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            await DefaultData.EnsureCategoriesAsync(_db, userId);

            var selected = Fmt.ParseMonth(month);
            var next = selected.AddMonths(1);
            var from = selected.AddMonths(-5); // 6 tháng gần nhất để vẽ biểu đồ cột

            var rows = await _db.Transactions
                .Where(t => t.UserId == userId && t.Date >= from && t.Date < next)
                .Select(t => new
                {
                    t.Date,
                    t.Amount,
                    t.CategoryId,
                    Type = t.Category!.Type,
                    CategoryName = t.Category!.Name
                })
                .ToListAsync();

            var current = rows.Where(r => r.Date >= selected).ToList();

            var vm = new DashboardViewModel
            {
                Month = Fmt.MonthValue(selected),
                MonthLabel = $"Tháng {selected.Month}/{selected.Year}",
                Income = current.Where(r => r.Type == CategoryType.Thu).Sum(r => r.Amount),
                Expense = current.Where(r => r.Type == CategoryType.Chi).Sum(r => r.Amount),
                ExpenseByCategory = current
                    .Where(r => r.Type == CategoryType.Chi)
                    .GroupBy(r => r.CategoryName)
                    .Select(g => new CategorySum(g.Key, g.Sum(x => x.Amount)))
                    .OrderByDescending(x => x.Total)
                    .ToList()
            };

            for (int i = 0; i < 6; i++)
            {
                var m = from.AddMonths(i);
                var inMonth = rows.Where(r => r.Date.Year == m.Year && r.Date.Month == m.Month).ToList();
                vm.Monthly.Add(new MonthSum(
                    $"T{m.Month}/{m.Year}",
                    inMonth.Where(r => r.Type == CategoryType.Thu).Sum(r => r.Amount),
                    inMonth.Where(r => r.Type == CategoryType.Chi).Sum(r => r.Amount)));
            }

            // Ngân sách: so sánh chi tiêu trong tháng với hạn mức của từng danh mục
            var budgetCategories = await _db.Categories
                .Where(c => c.UserId == userId && c.Type == CategoryType.Chi && c.MonthlyBudget > 0)
                .ToListAsync();

            vm.Budgets = budgetCategories
                .Select(c => new BudgetStatus(
                    c.Name,
                    c.MonthlyBudget!.Value,
                    current.Where(r => r.CategoryId == c.Id).Sum(r => r.Amount)))
                .OrderByDescending(b => b.Percent)
                .ToList();

            vm.Recent = await _db.Transactions
                .Include(t => t.Category)
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .Take(5)
                .ToListAsync();

            return View(vm);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
