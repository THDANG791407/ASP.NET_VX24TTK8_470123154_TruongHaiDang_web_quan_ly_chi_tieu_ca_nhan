using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace QuanLyChiTieu.Models
{
    public enum CategoryType
    {
        [Display(Name = "Thu nhập")] Thu,
        [Display(Name = "Chi tiêu")] Chi
    }

    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
        [StringLength(100)]
        [Display(Name = "Tên danh mục")]
        public string Name { get; set; } = "";

        [Display(Name = "Loại")]
        public CategoryType Type { get; set; }

        // Hạn mức chi mỗi tháng (chỉ dùng cho danh mục chi tiêu); để trống = không đặt hạn mức
        [Range(0, 999999999999.0, ErrorMessage = "Hạn mức không hợp lệ")]
        [Precision(18, 2)]
        [Display(Name = "Hạn mức chi hàng tháng")]
        public decimal? MonthlyBudget { get; set; }

        [ScaffoldColumn(false)]
        public string? UserId { get; set; }
    }
}
