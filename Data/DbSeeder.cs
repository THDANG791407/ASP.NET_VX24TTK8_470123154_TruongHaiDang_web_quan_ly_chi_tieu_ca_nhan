using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace QuanLyChiTieu.Data
{
    public static class DbSeeder
    {
        public const string AdminRole = "Admin";

        // Tài khoản admin mặc định. Có thể đổi AdminEmail thành email bạn đã đăng ký
        // để biến tài khoản đó thành admin (mật khẩu giữ nguyên).
        public const string AdminEmail = "admin@quanlychitieu.local";
        public const string AdminPassword = "Admin@123";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            await db.Database.MigrateAsync();

            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            if (!await roles.RoleExistsAsync(AdminRole))
            {
                await roles.CreateAsync(new IdentityRole(AdminRole));
            }

            var users = services.GetRequiredService<UserManager<IdentityUser>>();
            var admin = await users.FindByEmailAsync(AdminEmail);
            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = AdminEmail,
                    Email = AdminEmail,
                    EmailConfirmed = true
                };
                var result = await users.CreateAsync(admin, AdminPassword);
                if (!result.Succeeded) return;
            }

            if (!await users.IsInRoleAsync(admin, AdminRole))
            {
                await users.AddToRoleAsync(admin, AdminRole);
            }
        }
    }
}
