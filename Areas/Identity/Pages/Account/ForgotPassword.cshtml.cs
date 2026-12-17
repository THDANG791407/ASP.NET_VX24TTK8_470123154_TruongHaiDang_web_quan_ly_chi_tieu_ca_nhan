using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using QuanLyChiTieu.Services;

namespace QuanLyChiTieu.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IAppEmailSender _email;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ForgotPasswordModel> _logger;

        public ForgotPasswordModel(UserManager<IdentityUser> userManager, IAppEmailSender email,
            IMemoryCache cache, ILogger<ForgotPasswordModel> logger)
        {
            _userManager = userManager;
            _email = email;
            _cache = cache;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        // false: hệ thống chưa cấu hình email, trang sẽ ẩn form và hướng dẫn liên hệ quản trị viên
        public bool EmailEnabled { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập email")]
            [EmailAddress(ErrorMessage = "Email không hợp lệ")]
            [Display(Name = "Email")]
            public string Email { get; set; } = "";
        }

        public void OnGet()
        {
            EmailEnabled = _email.IsConfigured;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            EmailEnabled = _email.IsConfigured;
            if (!EmailEnabled) return Page();
            if (!ModelState.IsValid) return Page();

            var address = Input.Email.Trim();
            var user = await _userManager.FindByEmailAsync(address);

            // Luôn trả về cùng một trang xác nhận dù email có tồn tại hay không (tránh dò email)
            if (user != null && !string.IsNullOrEmpty(user.Email))
            {
                // Mỗi email chỉ được gửi lại sau 60 giây, tránh bị lợi dụng để gửi thư rác
                var key = "forgot:" + user.Id;
                if (!_cache.TryGetValue(key, out _))
                {
                    _cache.Set(key, true, TimeSpan.FromSeconds(60));
                    try
                    {
                        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                        var link = Url.Page("/Account/ResetPassword", pageHandler: null,
                            values: new { area = "Identity", userId = user.Id, code },
                            protocol: Request.Scheme)!;

                        var body =
                            "<p>Xin chào,</p>" +
                            "<p>Bạn (hoặc ai đó) vừa yêu cầu đặt lại mật khẩu cho tài khoản <b>" +
                            System.Net.WebUtility.HtmlEncode(user.Email) + "</b> trên hệ thống Quản lý chi tiêu.</p>" +
                            "<p><a href=\"" + System.Net.WebUtility.HtmlEncode(link) + "\">Bấm vào đây để đặt mật khẩu mới</a></p>" +
                            "<p>Liên kết có hiệu lực trong 1 giờ và chỉ dùng được một lần.</p>" +
                            "<p>Nếu không phải bạn yêu cầu, hãy bỏ qua email này, mật khẩu của bạn vẫn giữ nguyên.</p>";

                        await _email.SendAsync(user.Email, "Đặt lại mật khẩu - Quản lý chi tiêu", body);
                    }
                    catch (Exception ex)
                    {
                        // Không báo lỗi cho người dùng (tránh lộ thông tin), chỉ ghi log để quản trị kiểm tra
                        _logger.LogError(ex, "Không gửi được email đặt lại mật khẩu tới {Email}", user.Email);
                    }
                }
            }

            return RedirectToPage("./ForgotPasswordConfirmation");
        }
    }
}
