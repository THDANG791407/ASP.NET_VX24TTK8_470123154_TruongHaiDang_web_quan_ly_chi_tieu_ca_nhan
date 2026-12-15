using Microsoft.EntityFrameworkCore;
using QuanLyChiTieu.Models;

namespace QuanLyChiTieu.Data
{
    public static class DefaultData
    {
        private static readonly string[] IncomeNames =
            { "Lương", "Thưởng", "Thu nhập khác" };

        private static readonly string[] ExpenseNames =
            { "Ăn uống", "Đi lại", "Nhà ở", "Hóa đơn", "Mua sắm", "Giải trí", "Sức khỏe", "Học tập", "Chi tiêu khác" };

        // Người dùng mới chưa có danh mục nào thì tạo sẵn một bộ danh mục mặc định
        public static async Task EnsureCategoriesAsync(ApplicationDbContext db, string userId)
        {
            if (await db.Categories.AnyAsync(c => c.UserId == userId)) return;

            foreach (var name in IncomeNames)
                db.Categories.Add(new Category { Name = name, Type = CategoryType.Thu, UserId = userId });
            foreach (var name in ExpenseNames)
                db.Categories.Add(new Category { Name = name, Type = CategoryType.Chi, UserId = userId });

            await db.SaveChangesAsync();
        }
    }
}
