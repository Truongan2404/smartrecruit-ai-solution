using System.ComponentModel.DataAnnotations;

namespace SmartRecruit.Web.Models
{
    public class EditUserViewModel
    {
        public string Id { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";
    }
}