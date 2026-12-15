using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace QuanLyChiTieu.Models
{
    public class Transaction
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số tiền")]
        [Range(1, 999999999999.0, ErrorMessage = "Số tiền phải lớn hơn 0")]
        [Precision(18, 2)]
        [Display(Name = "Số tiền")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày")]
        [DataType(DataType.Date)]
        [Display(Name = "Ngày")]
        public DateTime Date { get; set; } = DateTime.Today;

        [StringLength(250)]
        [Display(Name = "Ghi chú")]
        public string? Note { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        [Display(Name = "Danh mục")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        [ScaffoldColumn(false)]
        public string? UserId { get; set; }
    }
}
