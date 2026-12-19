using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QuanLyChiTieu.Data;

namespace QuanLyChiTieu.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class DownloadPersonalDataModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ApplicationDbContext _db;

        public DownloadPersonalDataModel(UserManager<IdentityUser> userManager, ApplicationDbContext db)
        {
            _userManager = userManager;
            _db = db;
        }

        // Mở thẳng bằng đường dẫn (GET) thì quay về trang Dữ liệu cá nhân; việc tải chỉ chạy khi bấm nút (POST)
        public IActionResult OnGet() => RedirectToPage("./PersonalData");

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var categories = await _db.Categories
                .Where(c => c.UserId == user.Id)
                .OrderBy(c => c.Id)
                .ToListAsync();
            var transactions = await _db.Transactions
                .Where(t => t.UserId == user.Id)
                .OrderBy(t => t.Date).ThenBy(t => t.Id)
                .ToListAsync();
            var names = categories.ToDictionary(c => c.Id, c => c.Name);

            var data = new
            {
                taiKhoan = new { email = user.Email, tenDangNhap = user.UserName },
                danhMuc = categories.Select(c => new
                {
                    ten = c.Name,
                    loai = c.Type == Models.CategoryType.Thu ? "Thu nhập" : "Chi tiêu",
                    hanMucThang = c.MonthlyBudget
                }),
                giaoDich = transactions.Select(t => new
                {
                    ngay = t.Date.ToString("yyyy-MM-dd"),
                    soTien = t.Amount,
                    danhMuc = names.TryGetValue(t.CategoryId, out var n) ? n : "",
                    ghiChu = t.Note
                })
            };

            // Giữ nguyên chữ có dấu trong tệp (không đổi thành \uXXXX); tệp tải về, không hiển thị như trang web
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
            };
            var bytes = JsonSerializer.SerializeToUtf8Bytes(data, options);

            Response.Headers.ContentDisposition = "attachment; filename=du-lieu-ca-nhan.json";
            return new FileContentResult(bytes, "application/json; charset=utf-8");
        }
    }
}
