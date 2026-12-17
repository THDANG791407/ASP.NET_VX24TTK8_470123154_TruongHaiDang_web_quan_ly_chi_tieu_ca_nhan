using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace QuanLyChiTieu.Data
{
    public static class DbSeeder
    {
        public const string AdminRole = "Admin";

        // Tài khoản admin mặc định để chạy thử đồ án.
        // Muốn đổi, thêm vào appsettings.json:  "Admin": { "Email": "...", "Password": "..." }
        // Nếu Email trùng với một tài khoản đã đăng ký, tài khoản đó sẽ được nâng lên admin
        // (mật khẩu của tài khoản đó giữ nguyên).
        public const string DefaultAdminEmail = "admin@quanlychitieu.local";
        public const string DefaultAdminPassword = "Admin@123";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var config = services.GetRequiredService<IConfiguration>();
            var env = services.GetRequiredService<IHostEnvironment>();
            var log = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

            var db = services.GetRequiredService<ApplicationDbContext>();
            await db.Database.MigrateAsync();

            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            if (!await roles.RoleExistsAsync(AdminRole))
            {
                await roles.CreateAsync(new IdentityRole(AdminRole));
            }

            var adminEmail = config["Admin:Email"] ?? DefaultAdminEmail;
            var configuredPassword = config["Admin:Password"];

            var users = services.GetRequiredService<UserManager<IdentityUser>>();
            var admin = await users.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var result = await users.CreateAsync(admin, configuredPassword ?? DefaultAdminPassword);
                if (!result.Succeeded)
                {
                    log.LogError("Không tạo được tài khoản admin: {Errors}",
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                    return;
                }

                if (configuredPassword == null && !env.IsDevelopment())
                {
                    log.LogWarning("Đang dùng mật khẩu admin mặc định. Hãy đặt Admin:Password trong cấu hình trước khi triển khai thật.");
                }
            }

            if (!await users.IsInRoleAsync(admin, AdminRole))
            {
                await users.AddToRoleAsync(admin, AdminRole);
            }
        }
    }
}
