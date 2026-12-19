using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QuanLyChiTieu.Data;

namespace QuanLyChiTieu.Areas.Identity.Pages.Account.Manage
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ApplicationDbContext _db;

        public IndexModel(UserManager<IdentityUser> userManager, ApplicationDbContext db)
        {
            _userManager = userManager;
            _db = db;
        }

        public string Email { get; set; } = "";
        public bool IsAdmin { get; set; }
        public int TransactionCount { get; set; }
        public int CategoryCount { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            Email = user.Email ?? user.UserName ?? "";
            IsAdmin = await _userManager.IsInRoleAsync(user, DbSeeder.AdminRole);
            TransactionCount = await _db.Transactions.Where(t => t.UserId == user.Id).CountAsync();
            CategoryCount = await _db.Categories.Where(c => c.UserId == user.Id).CountAsync();
            return Page();
        }
    }
}
