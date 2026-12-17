using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace QuanLyChiTieu.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ResetPasswordModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;

        public ResetPasswordModel(UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required]
            public string UserId { get; set; } = "";

            [Required]
            public string Code { get; set; } = "";

            [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
            [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có ít nhất {2} ký tự")]
            [DataType(DataType.Password)]
            [Display(Name = "Mật khẩu mới")]
            public string Password { get; set; } = "";

            [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu")]
            [DataType(DataType.Password)]
            [Display(Name = "Nhập lại mật khẩu")]
            [Compare("Password", ErrorMessage = "Mật khẩu nhập lại không khớp")]
            public string ConfirmPassword { get; set; } = "";
        }

        public IActionResult OnGet(string? userId = null, string? code = null)
        {
            // Thiếu thông tin trong liên kết: đưa người dùng về trang xin liên kết mới
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code))
                return RedirectToPage("./ForgotPassword");

            Input = new InputModel { UserId = userId, Code = code };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrEmpty(Input.UserId) || string.IsNullOrEmpty(Input.Code))
                return RedirectToPage("./ForgotPassword");

            if (!ModelState.IsValid) return Page();

            var user = await _userManager.FindByIdAsync(Input.UserId);
            if (user == null)
                return RedirectToPage("./ResetPasswordConfirmation"); // không tiết lộ tài khoản có tồn tại hay không

            string token;
            try
            {
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Input.Code));
            }
            catch (FormatException)
            {
                ModelState.AddModelError(string.Empty, "Liên kết đã hết hạn hoặc không hợp lệ.");
                return Page();
            }

            var result = await _userManager.ResetPasswordAsync(user, token, Input.Password);
            if (result.Succeeded)
            {
                // Nếu tài khoản đang bị khóa tạm thời do nhập sai nhiều lần thì mở lại
                // (không đụng tới khóa lâu dài do quản trị viên đặt)
                if (user.LockoutEnd.HasValue && user.LockoutEnd.Value < DateTimeOffset.UtcNow.AddDays(1))
                    await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);

                return RedirectToPage("./ResetPasswordConfirmation");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return Page();
        }
    }
}
