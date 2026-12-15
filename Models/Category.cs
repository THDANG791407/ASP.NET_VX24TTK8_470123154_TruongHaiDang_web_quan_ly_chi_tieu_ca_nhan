using System.ComponentModel.DataAnnotations;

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

        [ScaffoldColumn(false)]
        public string? UserId { get; set; }
    }
}
