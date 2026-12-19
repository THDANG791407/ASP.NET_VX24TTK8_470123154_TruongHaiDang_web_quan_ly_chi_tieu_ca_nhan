using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QuanLyChiTieu.Data;

namespace QuanLyChiTieu.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class DeletePersonalDataModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly ApplicationDbContext _db;
        private readonly ILogger<DeletePersonalDataModel> _logger;

        public DeletePersonalDataModel(UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager, ApplicationDbContext db,
            ILogger<DeletePersonalDataModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _db = db;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        // Tài khoản quản trị không được tự xóa (tránh hệ thống không còn ai quản trị)
        public bool IsAdmin { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập mật khẩu để xác nhận")]
            [DataType(DataType.Password)]
            [Display(Name = "Mật khẩu")]
            public string Password { get; set; } = "";
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();
            IsAdmin = await _userManager.IsInRoleAsync(user, DbSeeder.AdminRole);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            IsAdmin = await _userManager.IsInRoleAsync(user, DbSeeder.AdminRole);
            if (IsAdmin) return Forbid();

            if (!ModelState.IsValid) return Page();

            if (!await _userManager.CheckPasswordAsync(user, Input.Password))
            {
                ModelState.AddModelError("Input.Password", "Mật khẩu không đúng.");
                return Page();
            }

            // Xóa dữ liệu của người dùng trước (giao dịch rồi tới danh mục vì giao dịch tham chiếu danh mục)
            var transactions = await _db.Transactions.Where(t => t.UserId == user.Id).ToListAsync();
            foreach (var t in transactions) _db.Transactions.Remove(t);
            await _db.SaveChangesAsync();

            var categories = await _db.Categories.Where(c => c.UserId == user.Id).ToListAsync();
            foreach (var c in categories) _db.Categories.Remove(c);
            await _db.SaveChangesAsync();

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                _logger.LogError("Không xóa được tài khoản {UserId}: {Errors}", user.Id,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                ModelState.AddModelError(string.Empty, "Không xóa được tài khoản. Vui lòng thử lại hoặc liên hệ quản trị viên.");
                return Page();
            }

            await _signInManager.SignOutAsync();
            _logger.LogInformation("Người dùng {UserId} đã tự xóa tài khoản.", user.Id);
            TempData["Success"] = "Tài khoản và toàn bộ dữ liệu của bạn đã được xóa.";
            return Redirect("~/");
        }
    }
}
