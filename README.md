# Quản lý chi tiêu cá nhân

Ứng dụng web quản lý thu chi cá nhân, làm cho đồ án môn **Chuyên đề ASP.NET** (Trường Đại học Trà Vinh).

Công nghệ: ASP.NET Core MVC (.NET 8), Entity Framework Core 8 (Code First), SQL Server, ASP.NET Core Identity, Bootstrap 5, Chart.js.

## Chức năng

**Người dùng**
- Đăng ký, đăng nhập, quên mật khẩu (qua email), đổi mật khẩu, tải và xóa dữ liệu cá nhân
- Quản lý danh mục thu / chi, đặt hạn mức chi theo tháng
- Thêm, sửa, xóa giao dịch; lọc theo tháng, loại, danh mục; phân trang; xuất CSV
- Trang Tổng quan: tổng thu, tổng chi, số dư, biểu đồ chi theo danh mục, thu chi 6 tháng, thanh ngân sách

**Quản trị viên (Admin)**
- Xem thống kê người dùng và giao dịch
- Khóa, mở khóa tài khoản
- Cấp lại mật khẩu tạm cho người dùng quên mật khẩu

Mỗi người dùng chỉ thấy dữ liệu của chính mình.

## Yêu cầu cài đặt

| Phần mềm | Ghi chú |
| --- | --- |
| [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) | bắt buộc |
| Visual Studio 2022 (workload **ASP.NET and web development**) | hoặc dùng `dotnet` CLI |
| SQL Server | bản LocalDB đi kèm Visual Studio là đủ; hoặc SQL Server Express / Developer |

## Cách chạy nhanh

### 1. Tải mã nguồn

```bash
git clone https://github.com/<ten-tai-khoan>/<ten-repo>.git
cd <ten-repo>
```

### 2. Cấu hình chuỗi kết nối

Mở `appsettings.json` và kiểm tra mục `ConnectionStrings`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=QuanLyChiTieu;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

- Dùng **LocalDB** (đi kèm Visual Studio): giữ nguyên như trên.
- Dùng **SQL Server Express**: đổi thành `Server=.\\SQLEXPRESS;Database=QuanLyChiTieu;Trusted_Connection=True;TrustServerCertificate=True`
- Dùng **SQL Server có tài khoản sa**: `Server=localhost;Database=QuanLyChiTieu;User Id=sa;Password=<mat-khau>;TrustServerCertificate=True`

### 3. Chạy ứng dụng

**Visual Studio 2022:** mở file `.sln`, bấm **F5** (hoặc Ctrl + F5).

**Dòng lệnh:**

```bash
dotnet restore
dotnet run
```

Mở địa chỉ hiển thị trong cửa sổ lệnh (ví dụ `https://localhost:7xxx`).

Lần chạy đầu tiên, ứng dụng **tự tạo database, các bảng và tài khoản Admin**. Không cần chạy `Update-Database` hay file SQL riêng.

## Tài khoản mặc định

| Vai trò | Email | Mật khẩu |
| --- | --- | --- |
| Admin | `admin@quanlychitieu.local` | `Admin@123` |

Người dùng thường tự **Đăng ký** trên trang đăng nhập; tài khoản mới có sẵn các danh mục thu chi mặc định.

> Đây là tài khoản chạy thử cho đồ án. Nếu triển khai thật, hãy đổi bằng cách thêm vào `appsettings.json`:
>
> ```json
> "Admin": { "Email": "ban@example.com", "Password": "MatKhauManh@123" }
> ```

## Dùng database có sẵn dữ liệu mẫu (không bắt buộc)

Nếu repo có file `database/QuanLyChiTieu.sql` (script gồm cấu trúc và dữ liệu mẫu):

1. Mở SQL Server Management Studio, kết nối vào server của bạn.
2. Mở file `.sql`, bấm **Execute**.
3. Chuỗi kết nối trong `appsettings.json` trỏ vào database vừa tạo.

Nếu repo có file `.bak`: chuột phải **Databases > Restore Database > Device**, chọn file `.bak`.

## Tính năng quên mật khẩu qua email (không bắt buộc)

Ứng dụng gửi liên kết đặt lại mật khẩu bằng SMTP. Nếu **chưa cấu hình**, trang Quên mật khẩu sẽ báo hệ thống chưa gửi được email, lúc đó dùng chức năng **Cấp lại mật khẩu** của Admin.

Để bật, thêm mục `Email` vào `appsettings.json` hoặc dùng User Secrets (khuyến nghị, để không đưa mật khẩu lên GitHub):

```bash
dotnet user-secrets init
dotnet user-secrets set "Email:Host" "smtp.gmail.com"
dotnet user-secrets set "Email:Port" "587"
dotnet user-secrets set "Email:EnableSsl" "true"
dotnet user-secrets set "Email:User" "ban@gmail.com"
dotnet user-secrets set "Email:Password" "<app-password-16-ky-tu>"
dotnet user-secrets set "Email:From" "ban@gmail.com"
dotnet user-secrets set "Email:FromName" "Quản lý chi tiêu"
```

Với Gmail, cần bật xác minh 2 bước và tạo **Mật khẩu ứng dụng (App Password)**; không dùng mật khẩu Gmail thường. Liên kết trong email chỉ mở được trên máy đang chạy ứng dụng (ví dụ `localhost`).

## Cấu trúc thư mục

```
Areas/Identity/Pages/Account   Đăng nhập, đăng ký, quên và đặt lại mật khẩu, trang tài khoản (Manage)
Controllers/                   Home, Categories, Transactions, Admin
Models/                        Category, Transaction
ViewModels/                    Dữ liệu cho các trang
Views/                         Giao diện Razor
Data/                          ApplicationDbContext, DbSeeder, dữ liệu mặc định
Services/                      Gửi email
Helpers/                       Thông báo lỗi Identity bằng tiếng Việt
wwwroot/                       CSS, JavaScript, hình ảnh
Migrations/                    Migration EF Core
```

## Mô hình dữ liệu

- **AspNetUsers** (Identity): tài khoản và vai trò Admin / User
- **Category**: `Id`, `Name`, `Type` (Thu / Chi), `MonthlyBudget`, `UserId`
- **Transaction**: `Id`, `Amount`, `Date`, `Note`, `CategoryId`, `UserId`

Quan hệ: một người dùng có nhiều danh mục, một danh mục có nhiều giao dịch.

## Xử lý lỗi thường gặp

| Lỗi | Cách xử lý |
| --- | --- |
| `Cannot open database ... requested by the login` hoặc không kết nối được | Kiểm tra lại `DefaultConnection`; với LocalDB chạy `sqllocaldb start MSSQLLocalDB` |
| `The certificate chain was issued by an authority that is not trusted` | Thêm `TrustServerCertificate=True` vào chuỗi kết nối |
| `A network-related or instance-specific error` | Dịch vụ SQL Server chưa chạy hoặc sai tên instance |
| Báo thiếu gói NuGet | Chạy `dotnet restore`, hoặc chuột phải solution chọn **Restore NuGet Packages** |
| Cổng đã bị chiếm | Đổi cổng trong `Properties/launchSettings.json` |

## Gói NuGet chính

`Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Tools`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.Identity.UI`, `Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore`

## Lưu ý bảo mật khi đưa lên GitHub

- Không commit mật khẩu SMTP, App Password hoặc chuỗi kết nối có mật khẩu thật. Dùng User Secrets hoặc biến môi trường.
- Thêm `.gitignore` chuẩn cho Visual Studio (`bin/`, `obj/`, `.vs/`) trước khi commit đầu tiên.

## Tác giả

- Sinh viên thực hiện: `<Họ và tên>` · MSSV `<...>` · Lớp `<...>`
- Giảng viên hướng dẫn: `<Họ và tên>`
