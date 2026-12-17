using QuanLyChiTieu.Models;

namespace QuanLyChiTieu.ViewModels
{
    public record CategorySum(string Name, decimal Total);

    public record MonthSum(string Label, decimal Income, decimal Expense);

    public record BudgetStatus(string Name, decimal Limit, decimal Spent)
    {
        public decimal Percent => Limit <= 0 ? 0 : Math.Round(Spent / Limit * 100, 0);
        public bool Over => Spent > Limit;
    }

    public class DashboardViewModel
    {
        public string Month { get; set; } = "";
        public string MonthLabel { get; set; } = "";
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
        public decimal Balance => Income - Expense;
        public List<CategorySum> ExpenseByCategory { get; set; } = new();
        public List<MonthSum> Monthly { get; set; } = new();
        public List<BudgetStatus> Budgets { get; set; } = new();
        public List<Transaction> Recent { get; set; } = new();
    }

    public class TransactionListViewModel
    {
        public string Month { get; set; } = "";
        public CategoryType? Type { get; set; }
        public int? CategoryId { get; set; }
        public List<Transaction> Items { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
        public decimal Balance => Income - Expense;
        public int Page { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalCount { get; set; }
        public int PageSize { get; set; } = 20;
    }

    public class AdminUserRow
    {
        public string Id { get; set; } = "";
        public string Email { get; set; } = "";
        public bool IsAdmin { get; set; }
        public bool IsLocked { get; set; }
        public bool IsSelf { get; set; }
        public int TransactionCount { get; set; }
        public decimal TotalIncome { get; set; }
        public decimal TotalExpense { get; set; }
        public DateTime? LastActivity { get; set; }
    }

    public class AdminViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalTransactions { get; set; }
        public int LockedUsers { get; set; }
        public List<AdminUserRow> Users { get; set; } = new();
    }
}
