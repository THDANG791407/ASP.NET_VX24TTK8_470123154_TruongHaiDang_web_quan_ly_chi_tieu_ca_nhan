using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyChiTieu.Data;
using QuanLyChiTieu.Models;
using QuanLyChiTieu.ViewModels;

namespace QuanLyChiTieu.Controllers
{
    [Authorize(Roles = DbSeeder.AdminRole)]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _users;

        public AdminController(ApplicationDbContext db, UserManager<IdentityUser> users)
        {
            _db = db;
            _users = users;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _users.Users.OrderBy(u => u.Email).ToListAsync();
            var tx = await _db.Transactions
                .Select(t => new { t.UserId, t.Amount, t.Date, Type = t.Category!.Type })
                .ToListAsync();

            var me = _users.GetUserId(User);
            var rows = new List<AdminUserRow>();

            foreach (var u in users)
            {
                var mine = tx.Where(t => t.UserId == u.Id).ToList();
                rows.Add(new AdminUserRow
                {
                    Id = u.Id,
                    Email = u.Email ?? u.UserName ?? "",
                    IsAdmin = await _users.IsInRoleAsync(u, DbSeeder.AdminRole),
                    IsLocked = u.LockoutEnd.HasValue && u.LockoutEnd.Value > DateTimeOffset.UtcNow,
                    IsSelf = u.Id == me,
                    TransactionCount = mine.Count,
                    TotalIncome = mine.Where(t => t.Type == CategoryType.Thu).Sum(t => t.Amount),
                    TotalExpense = mine.Where(t => t.Type == CategoryType.Chi).Sum(t => t.Amount),
                    LastActivity = mine.Count > 0 ? mine.Max(t => t.Date) : (DateTime?)null
                });
            }

            var vm = new AdminViewModel
            {
                TotalUsers = rows.Count,
                TotalTransactions = tx.Count,
                LockedUsers = rows.Count(r => r.IsLocked),
                Users = rows
            };
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Lock(string id)
        {
            if (id == _users.GetUserId(User))
            {
                TempData["Error"] = "Bạn không thể khóa chính tài khoản của mình.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _users.FindByIdAsync(id);
            if (user == null) return NotFound();

            await _users.SetLockoutEnabledAsync(user, true);
            await _users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            // Đổi security stamp để các phiên đang đăng nhập của người này bị vô hiệu
            await _users.UpdateSecurityStampAsync(user);
            TempData["Success"] = $"Đã khóa tài khoản {user.Email}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Unlock(string id)
        {
            var user = await _users.FindByIdAsync(id);
            if (user == null) return NotFound();

            await _users.SetLockoutEndDateAsync(user, null);
            await _users.ResetAccessFailedCountAsync(user);
            TempData["Success"] = $"Đã mở khóa tài khoản {user.Email}.";
            return RedirectToAction(nameof(Index));
        }

        // Cấp lại mật khẩu cho người dùng quên mật khẩu (không cần email).
        // Mật khẩu tạm chỉ hiển thị một lần; người dùng nên đổi lại sau khi đăng nhập.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string id)
        {
            if (id == _users.GetUserId(User))
            {
                TempData["Error"] = "Để đổi mật khẩu của chính bạn, hãy vào trang tài khoản (biểu tượng 👤 trên thanh menu).";
                return RedirectToAction(nameof(Index));
            }

            var user = await _users.FindByIdAsync(id);
            if (user == null) return NotFound();

            var tempPassword = GenerateTempPassword();
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var result = await _users.ResetPasswordAsync(user, token, tempPassword);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Không đặt lại được mật khẩu: " + string.Join(" ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index));
            }

            TempData["TempPasswordUser"] = user.Email;
            TempData["TempPassword"] = tempPassword;
            TempData["Success"] = $"Đã cấp lại mật khẩu cho {user.Email}.";
            return RedirectToAction(nameof(Index));
        }

        // Mật khẩu tạm 12 ký tự, luôn có chữ hoa, chữ thường, số và ký tự đặc biệt
        private static string GenerateTempPassword()
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";   // bỏ I, O cho dễ đọc
            const string lower = "abcdefghijkmnpqrstuvwxyz";   // bỏ l, o
            const string digits = "23456789";                   // bỏ 0, 1
            const string symbols = "@#$%&*!?";
            var all = upper + lower + digits + symbols;

            var chars = new List<char>
            {
                upper[RandomNumberGenerator.GetInt32(upper.Length)],
                lower[RandomNumberGenerator.GetInt32(lower.Length)],
                digits[RandomNumberGenerator.GetInt32(digits.Length)],
                symbols[RandomNumberGenerator.GetInt32(symbols.Length)]
            };
            while (chars.Count < 12)
                chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);

            // Xáo trộn để 4 ký tự bắt buộc không nằm cố định ở đầu
            for (int i = chars.Count - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }
            return new string(chars.ToArray());
        }
    }
}
